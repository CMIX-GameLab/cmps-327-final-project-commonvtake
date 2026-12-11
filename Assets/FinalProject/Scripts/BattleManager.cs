using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

// Runs the whole prototype: a series of encounters, each a classic
// Final-Fantasy-style turn-based battle (speed-ordered rounds).
public class BattleManager : MonoBehaviour
{
    public static BattleManager Instance { get; private set; }

    [Header("Scene references")]
    public BattleUI ui;
    [Tooltip("Hero stats, skills and items. Heroes in the scene get their stats from here when the battle starts.")]
    public PartyRoster roster;
    [Tooltip("Heroes, in the order they appear in the party status window.")]
    public List<BattleUnit> party = new List<BattleUnit>();
    [Tooltip("Each encounter is a parent object whose child BattleUnits are the enemies. Fought top to bottom.")]
    public List<GameObject> encounters = new List<GameObject>();

    [Header("Overworld link")]
    [Tooltip("Scene to return to after a battle started from the field.")]
    public string overworldSceneName = "Overworld";
    [Tooltip("Scene to go to after losing a battle started from the field.")]
    public string gameOverSceneName = "MainMenu";
    public ScreenFader fader;

    [Header("Music")]
    public AudioClip battleMusic;
    public AudioClip bossMusic;
    [Tooltip("Encounter index that uses the boss music (-1 = none).")]
    public int bossEncounterIndex = 2;

    [Header("Shared inventory (replaced by the Party Roster's items if a roster is set)")]
    public List<BattleItem> items = new List<BattleItem>();

    [Header("Damage tuning")]
    [Tooltip("Random +/- spread on damage and healing (0.1 = +/-10%).")]
    [Range(0f, 0.5f)] public float damageVariance = 0.1f;
    [Range(0f, 1f)] public float critChance = 0.08f;
    public float critMultiplier = 1.75f;
    [Tooltip("How much of the target's Defense is subtracted from physical damage.")]
    public float physicalDefenseWeight = 0.5f;
    [Tooltip("How much of the target's Defense is subtracted from magical damage.")]
    public float magicalDefenseWeight = 0.25f;
    [Tooltip("Damage multiplier while defending (0.5 = half damage).")]
    [Range(0f, 1f)] public float defendDamageMultiplier = 0.5f;
    [Tooltip("Random bonus added to Speed when ordering turns each round (0 = strict Speed order).")]
    public float speedRandomness = 2f;

    [Header("Between encounters")]
    [Tooltip("Fraction of max HP/MP restored after each won battle.")]
    [Range(0f, 1f)] public float recoverBetweenEncounters = 0.3f;
    public bool reviveFallenBetweenEncounters = true;

    [Header("Pacing (seconds)")]
    public float introDelay = 1.2f;
    public float pauseBetweenTurns = 0.45f;
    public float enemyThinkTime = 0.5f;
    public float cameraShakeOnCrit = 0.15f;

    public int Round { get; private set; }
    public int EncounterIndex { get; private set; }
    public BattleUnit ActiveUnit { get; private set; }
    public List<BattleUnit> Enemies { get; } = new List<BattleUnit>();
    public List<BattleUnit> TurnQueue { get; } = new List<BattleUnit>();

    BattleAction pendingAction;
    bool waitingForContinue;
    int totalTurns;
    readonly List<int> startingItemCounts = new List<int>();
    Vector3 cameraHome;

    void Awake()
    {
        Instance = this;
        if (ui == null) ui = FindFirstObjectByType<BattleUI>();

        if (roster != null)
        {
            for (int i = 0; i < party.Count && i < roster.heroes.Count; i++)
                if (party[i] != null) { party[i].ApplyHero(roster.heroes[i]); party[i].unitName = roster.NameOf(i); }
            items = new List<BattleItem>();
            foreach (BattleItem item in roster.items) items.Add(item.Clone()); // copies, so the asset isn't changed
        }
        foreach (BattleItem item in items) startingItemCounts.Add(item.count);
        if (fader == null) fader = FindFirstObjectByType<ScreenFader>();

        Camera cam = Camera.main;
        if (cam != null)
        {
            cameraHome = cam.transform.localPosition;
            // Lets the mouse click/hover on character sprites.
            if (cam.GetComponent<Physics2DRaycaster>() == null) cam.gameObject.AddComponent<Physics2DRaycaster>();
        }
    }

    void Start()
    {
        GameSettings.Load();
        Time.timeScale = GameSettings.BattleTimeScale; // Settings > Battle Speed
        StartCoroutine(RunGame());
    }

    void Update()
    {
        GameSession.playTime += Time.unscaledDeltaTime;
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    // ================= Game flow =================

    // True when the player walked into an enemy on the field (otherwise the Battle scene was played directly).
    bool FromOverworld => GameSession.pendingEncounter >= 0;

    IEnumerator RunGame()
    {
        if (FromOverworld)
        {
            yield return RunFieldEncounter(Mathf.Clamp(GameSession.pendingEncounter, 0, encounters.Count - 1));
            yield break;
        }

        totalTurns = 0;
        for (int i = 0; i < items.Count && i < startingItemCounts.Count; i++) items[i].count = startingItemCounts[i];
        foreach (BattleUnit hero in party) if (hero != null) { hero.team = Team.Party; hero.ResetForBattle(true); }

        for (int e = 0; e < encounters.Count; e++)
        {
            SetupEncounter(e);
            ui.RefreshAll();
            ui.ShowMessage(string.Join(", ", Enemies.Select(x => x.unitName)) + " appeared!");
            yield return new WaitForSeconds(introDelay);

            bool won = false;
            yield return BattleLoop(result => won = result);

            if (!won)
            {
                GameAudio.StopMusic();
                GameAudio.Play(a => a.defeat);
                ui.ShowMessage("The party has fallen...");
                yield return ShowResultAndWait("Defeat", $"The party fell in battle {e + 1} of {encounters.Count}.", "Try Again");
                StartCoroutine(RunGame());
                yield break;
            }

            foreach (BattleUnit hero in party) if (hero != null && hero.IsAlive) hero.TryTrigger(hero.victoryTrigger);
            GameAudio.StopMusic();
            GameAudio.Play(a => a.victory);
            ui.ShowMessage("Victory!");

            if (e < encounters.Count - 1)
            {
                RecoverParty();
                ui.RefreshAll();
                int pct = Mathf.RoundToInt(recoverBetweenEncounters * 100f);
                yield return ShowResultAndWait("Victory!", $"Battle {e + 1} of {encounters.Count} cleared.\nThe party recovers {pct}% HP and MP.", "Next Battle");
            }
        }

        yield return ShowResultAndWait("Prototype Cleared!", $"All {encounters.Count} battles won in {totalTurns} turns.", "Play Again");
        StartCoroutine(RunGame());
    }

    // One battle started from the overworld: restore party state, fight, save state, go back.
    IEnumerator RunFieldEncounter(int index)
    {
        totalTurns = 0;
        LoadPartyFromSession();
        SetupEncounter(index);
        ui.RefreshAll();
        ui.ShowMessage(string.Join(", ", Enemies.Select(x => x.unitName)) + " attack!");
        while (fader != null && fader.IsFading) yield return null;
        yield return new WaitForSeconds(introDelay * 0.6f);

        bool won = false;
        yield return BattleLoop(result => won = result);

        if (won)
        {
            foreach (BattleUnit hero in party) if (hero != null && hero.IsAlive) hero.TryTrigger(hero.victoryTrigger);
            GameAudio.StopMusic();
            GameAudio.Play(a => a.victory);
            ui.ShowMessage("Victory!");
            RecoverParty();
            SavePartyToSession();
            GameSession.defeatedEnemies.Add(GameSession.pendingEnemyId ?? ("encounter" + index));
            GameSession.pendingEncounter = -1;
            GameSession.autosavePending = true;
            ui.RefreshAll();
            int pct = Mathf.RoundToInt(recoverBetweenEncounters * 100f);
            yield return ShowResultAndWait("Victory!", $"Won in {totalTurns} turns.\nThe party recovers {pct}% HP and MP.", "Continue");
        }
        else
        {
            GameAudio.StopMusic();
            GameAudio.Play(a => a.defeat);
            ui.ShowMessage("The party has fallen...");
            yield return ShowResultAndWait("Game Over", "The party has fallen.\nLoad a save from the title screen to try again.", "Return to Title");
            GameSession.ResetAll();
            if (fader != null) fader.LoadScene(gameOverSceneName);
            else UnityEngine.SceneManagement.SceneManager.LoadScene(gameOverSceneName);
            yield break;
        }

        if (fader != null) fader.LoadScene(overworldSceneName);
        else UnityEngine.SceneManagement.SceneManager.LoadScene(overworldSceneName);
    }

    void LoadPartyFromSession()
    {
        for (int i = 0; i < party.Count; i++)
        {
            BattleUnit hero = party[i];
            if (hero == null) continue;
            hero.team = Team.Party;
            hero.ResetForBattle(true);
            if (GameSession.heroHP != null && i < GameSession.heroHP.Length)
            {
                hero.currentHP = Mathf.Clamp(GameSession.heroHP[i], 0, hero.maxHP);
                hero.currentMP = Mathf.Clamp(GameSession.heroMP[i], 0, hero.maxMP);
                hero.RefreshKOVisual(true);
            }
        }
        for (int i = 0; i < items.Count; i++)
        {
            items[i].count = GameSession.itemCounts != null && i < GameSession.itemCounts.Length
                ? GameSession.itemCounts[i]
                : (i < startingItemCounts.Count ? startingItemCounts[i] : items[i].count);
        }
    }

    void SavePartyToSession()
    {
        GameSession.heroHP = new int[party.Count];
        GameSession.heroMP = new int[party.Count];
        for (int i = 0; i < party.Count; i++)
        {
            if (party[i] == null) continue;
            GameSession.heroHP[i] = party[i].currentHP;
            GameSession.heroMP[i] = party[i].currentMP;
        }
        GameSession.itemCounts = new int[items.Count];
        for (int i = 0; i < items.Count; i++) GameSession.itemCounts[i] = items[i].count;
    }

    void SetupEncounter(int index)
    {
        EncounterIndex = index;
        AudioClip music = index == bossEncounterIndex && bossMusic != null ? bossMusic : battleMusic;
        if (music != null) GameAudio.PlayMusic(music, true);
        Round = 0;
        for (int i = 0; i < encounters.Count; i++)
            if (encounters[i] != null) encounters[i].SetActive(i == index);

        Enemies.Clear();
        if (encounters[index] != null)
            Enemies.AddRange(encounters[index].GetComponentsInChildren<BattleUnit>(true));

        // Random encounters pick a different group from their pool every battle.
        RandomEncounter random = encounters[index] != null ? encounters[index].GetComponent<RandomEncounter>() : null;
        if (random != null)
        {
            List<BattleUnit> chosen = random.Pick(new List<BattleUnit>(Enemies));
            Enemies.Clear();
            Enemies.AddRange(chosen);
        }

        foreach (BattleUnit enemy in Enemies)
        {
            enemy.team = Team.Enemy;
            enemy.gameObject.SetActive(true);
            enemy.ResetForBattle(true);
        }
        foreach (BattleUnit hero in party) if (hero != null) hero.ResetForBattle(false);
    }

    void RecoverParty()
    {
        foreach (BattleUnit hero in party)
        {
            if (hero == null) continue;
            if (!hero.IsAlive)
            {
                if (!reviveFallenBetweenEncounters) continue;
                hero.currentHP = 1;
            }
            hero.ApplyHeal(Mathf.RoundToInt(hero.maxHP * recoverBetweenEncounters));
            hero.ApplyMP(Mathf.RoundToInt(hero.maxMP * recoverBetweenEncounters));
            hero.RefreshKOVisual(true);
        }
    }

    IEnumerator ShowResultAndWait(string title, string body, string button)
    {
        waitingForContinue = true;
        ui.ShowResult(title, body, button, () => waitingForContinue = false);
        while (waitingForContinue) yield return null;
    }

    IEnumerator BattleLoop(System.Action<bool> done)
    {
        while (true)
        {
            Round++;
            BuildTurnQueue();

            while (TurnQueue.Count > 0)
            {
                BattleUnit unit = TurnQueue[0];
                TurnQueue.RemoveAt(0);
                if (unit == null || !unit.IsAlive) continue;

                ActiveUnit = unit;
                unit.isDefending = false; // Defend lasts until your next turn
                ui.RefreshAll();

                BattleAction action;
                if (unit.team == Team.Party)
                {
                    pendingAction = null;
                    ui.OpenCommandMenu(unit);
                    while (pendingAction == null) yield return null;
                    action = pendingAction;
                    ui.CloseMenus();
                }
                else
                {
                    ui.ShowMessage($"{unit.unitName}'s turn");
                    yield return new WaitForSeconds(enemyThinkTime);
                    action = ChooseEnemyAction(unit);
                }

                if (action != null)
                {
                    totalTurns++;
                    yield return ExecuteAction(action);
                }

                ActiveUnit = null;
                ui.RefreshAll();

                if (AllDown(Enemies)) { done(true); yield break; }
                if (AllDown(party)) { done(false); yield break; }

                yield return new WaitForSeconds(pauseBetweenTurns);
            }
        }
    }

    void BuildTurnQueue()
    {
        TurnQueue.Clear();
        var order = party.Concat(Enemies)
            .Where(u => u != null && u.IsAlive)
            .Select(u => new { unit = u, key = u.speed + Random.Range(0f, speedRandomness) })
            .OrderByDescending(x => x.key)
            .Select(x => x.unit);
        TurnQueue.AddRange(order);
    }

    static bool AllDown(List<BattleUnit> units)
    {
        foreach (BattleUnit u in units) if (u != null && u.IsAlive) return false;
        return true;
    }

    // Called by the UI when the player finishes choosing.
    public void SubmitAction(BattleAction action)
    {
        pendingAction = action;
    }

    // ================= Targeting helpers =================

    public List<BattleUnit> Opponents(BattleUnit u) => u.team == Team.Party ? Enemies : party;
    public List<BattleUnit> Allies(BattleUnit u) => u.team == Team.Party ? party : Enemies;

    public static bool IsMultiTarget(TargetType t) => t == TargetType.AllOpponents || t == TargetType.AllAllies;

    // Valid targets for an action. Revive only targets KO'd units; everything else only living ones.
    public List<BattleUnit> GetCandidates(BattleUnit actor, TargetType type, SkillEffect effect)
    {
        List<BattleUnit> pool;
        switch (type)
        {
            case TargetType.Self: pool = new List<BattleUnit> { actor }; break;
            case TargetType.SingleOpponent:
            case TargetType.AllOpponents: pool = Opponents(actor); break;
            default: pool = Allies(actor); break;
        }
        bool wantKO = effect == SkillEffect.Revive;
        return pool.Where(u => u != null && u.gameObject.activeInHierarchy && u.IsAlive != wantKO).ToList();
    }

    // ================= Enemy AI =================

    BattleAction ChooseEnemyAction(BattleUnit enemy)
    {
        var usable = enemy.skills
            .Where(s => s.mpCost <= enemy.currentMP && GetCandidates(enemy, s.target, s.effect).Count > 0)
            // only heal when an ally is actually hurt
            .Where(s => s.effect != SkillEffect.Heal ||
                        GetCandidates(enemy, s.target, s.effect).Any(a => a.currentHP < a.maxHP * 0.6f))
            .ToList();

        BattleAction action = new BattleAction { actor = enemy };
        if (usable.Count > 0 && Random.value < enemy.skillChance)
        {
            action.kind = ActionKind.Skill;
            action.skill = usable[Random.Range(0, usable.Count)];
            action.targets = PickAITargets(enemy, action.skill.target, action.skill.effect);
        }
        else
        {
            action.kind = ActionKind.Attack;
            action.targets = PickAITargets(enemy, TargetType.SingleOpponent, SkillEffect.Damage);
        }
        return action.targets.Count > 0 ? action : null;
    }

    List<BattleUnit> PickAITargets(BattleUnit enemy, TargetType type, SkillEffect effect)
    {
        List<BattleUnit> c = GetCandidates(enemy, type, effect);
        if (c.Count == 0 || IsMultiTarget(type)) return c;
        if (effect == SkillEffect.Heal)
            return new List<BattleUnit> { c.OrderBy(u => (float)u.currentHP / u.maxHP).First() };
        if (effect == SkillEffect.Damage && Random.value < enemy.targetWeakestChance)
            return new List<BattleUnit> { c.OrderBy(u => u.currentHP).First() };
        return new List<BattleUnit> { c[Random.Range(0, c.Count)] };
    }

    // ================= Executing actions =================

    IEnumerator ExecuteAction(BattleAction a)
    {
        BattleUnit actor = a.actor;
        switch (a.kind)
        {
            case ActionKind.Defend:
                actor.isDefending = true;
                actor.TryTrigger(actor.defendTrigger);
                GameAudio.Play(x => x.defend);
                ui.ShowMessage($"{actor.unitName} is defending.");
                ui.SpawnPopup(actor, "Defend", ui.infoColor, false);
                yield return actor.SmallHop();
                yield return new WaitForSeconds(0.4f);
                break;

            case ActionKind.Attack:
                ui.ShowMessage($"{actor.unitName} attacks!");
                yield return PerformEffect(actor, ValidTargets(actor, a.targets, TargetType.SingleOpponent, SkillEffect.Damage),
                    SkillEffect.Damage, 100, false, false, actor.attackTrigger,
                    actor.attackVfx, actor.attackSound, actor.attackProjectile, DamageType.Strike);
                break;

            case ActionKind.Skill:
                actor.currentMP = Mathf.Max(0, actor.currentMP - a.skill.mpCost);
                ui.ShowMessage($"{actor.unitName}: {a.skill.skillName}");
                ui.RefreshAll();
                yield return PerformEffect(actor, ValidTargets(actor, a.targets, a.skill.target, a.skill.effect),
                    a.skill.effect, a.skill.power, a.skill.magical, false, a.skill.animatorTrigger,
                    a.skill.vfx, a.skill.sound, a.skill.projectile, TypeOf(a.skill));
                break;

            case ActionKind.Item:
                a.item.count = Mathf.Max(0, a.item.count - 1);
                ui.ShowMessage($"{actor.unitName} uses {a.item.itemName}.");
                yield return PerformEffect(actor, ValidTargets(actor, a.targets, a.item.target, a.item.effect),
                    a.item.effect, a.item.amount, true, true, actor.itemTrigger,
                    a.item.vfx, a.item.sound, false, DamageType.None);
                break;
        }
    }

    // If a chosen single target is no longer valid, retarget someone valid on the same side.
    List<BattleUnit> ValidTargets(BattleUnit actor, List<BattleUnit> chosen, TargetType type, SkillEffect effect)
    {
        List<BattleUnit> valid = GetCandidates(actor, type, effect);
        if (IsMultiTarget(type)) return valid;
        List<BattleUnit> kept = chosen.Where(u => valid.Contains(u)).ToList();
        if (kept.Count == 0 && valid.Count > 0) kept.Add(valid[Random.Range(0, valid.Count)]);
        return kept;
    }

    static BattleSound ResolveSound(BattleSound sound, SkillEffect effect, bool magical, bool projectile)
    {
        if (sound != BattleSound.Auto) return sound;
        if (projectile) return BattleSound.Arrow;
        if (effect != SkillEffect.Damage) return BattleSound.Heal;
        return magical ? BattleSound.Magic : BattleSound.Slash;
    }

    // Fire / Holy skills by their effect name; other physical skills are Slash; other magic has no type.
    public static DamageType TypeOf(BattleSkill skill)
    {
        if (skill == null) return DamageType.None;
        string v = (skill.vfx ?? "").ToLowerInvariant();
        if (v.Contains("fire")) return DamageType.Fire;
        if (v.Contains("holy")) return DamageType.Holy;
        return skill.magical ? DamageType.None : DamageType.Slash;
    }

    public static string TypeName(DamageType t) =>
        t == DamageType.Strike ? "regular attacks" : t == DamageType.Slash ? "sword skills" : t == DamageType.Fire ? "fire" : t == DamageType.Holy ? "holy magic" : "";

    IEnumerator PerformEffect(BattleUnit actor, List<BattleUnit> targets, SkillEffect effect,
                              int power, bool magical, bool flatAmount, string trigger,
                              string vfx, BattleSound sound, bool projectile, DamageType damageType)
    {
        bool melee = effect == SkillEffect.Damage && !magical && !projectile && !flatAmount;
        float dir = targets.Count > 0 ? Mathf.Sign(targets[0].transform.position.x - actor.transform.position.x) : 0f;
        BattleSound resolved = ResolveSound(sound, effect, magical, projectile);

        actor.TryTrigger(trigger);
        if (resolved != BattleSound.Heal) GameAudio.PlayActionSound(resolved); // heal sound plays on impact
        if (melee) yield return actor.StepForward(dir);
        else if (projectile)
        {
            yield return new WaitForSeconds(0.25f); // draw the bow
            Coroutine last = null;
            foreach (BattleUnit t in targets)
                last = StartCoroutine(BattleEffects.Arrow(actor.BodyCenter(), t.BodyCenter()));
            if (last != null) yield return last;
        }
        else yield return actor.SmallHop();
        yield return new WaitForSeconds(0.1f);

        foreach (BattleUnit t in targets)
        {
            switch (effect)
            {
                case SkillEffect.Damage:
                {
                    bool crit;
                    int dmg = RollDamage(actor, t, power, magical, flatAmount, out crit);
                    bool weak = damageType != DamageType.None && t.weakness == damageType;
                    if (weak)
                    {
                        dmg = Mathf.Max(1, Mathf.RoundToInt(dmg * t.weaknessMultiplier));
                        GameSession.knownWeaknesses.Add(t.unitName);
                        ui.ShowMessage($"{t.unitName} is weak to {TypeName(damageType)}!");
                    }
                    t.ApplyDamage(dmg);
                    string fx = string.IsNullOrEmpty(vfx) ? "Hit" : vfx;
                    BattleEffects.Play(crit && fx == "Hit" ? "Crit" : fx, t.BodyCenter(), Mathf.Abs(t.visual.lossyScale.y) / 1.8f);
                    ui.SpawnPopup(t, weak ? dmg + "  WEAK!" : dmg.ToString(), crit || weak ? ui.critColor : ui.damageColor, crit || weak);
                    if (weak) GameAudio.Play(x => x.criticalHit != null ? x.criticalHit : x.attackHit);
                    StartCoroutine(t.HitReaction());
                    if (crit) GameAudio.Play(x => x.criticalHit != null ? x.criticalHit : x.attackHit);
                    else if (magical || flatAmount) GameAudio.Play(x => x.magicHit != null ? x.magicHit : x.attackHit);
                    else GameAudio.Play(x => x.attackHit);
                    if (crit && GameSettings.screenShake) StartCoroutine(ShakeCamera(cameraShakeOnCrit));
                    if (!t.IsAlive) KnockOut(t);
                    break;
                }
                case SkillEffect.Heal:
                {
                    int amount = flatAmount ? power : ScaledAmount(actor.magic, power);
                    int healed = t.ApplyHeal(amount);
                    BattleEffects.Play(string.IsNullOrEmpty(vfx) ? "Heal" : vfx, t.visual.position, Mathf.Abs(t.visual.lossyScale.y) / 1.8f);
                    GameAudio.Play(x => x.heal);
                    ui.SpawnPopup(t, healed.ToString(), ui.healColor, false);
                    break;
                }
                case SkillEffect.RestoreMP:
                {
                    int amount = flatAmount ? power : ScaledAmount(actor.magic, power);
                    int restored = t.ApplyMP(amount);
                    BattleEffects.Play(string.IsNullOrEmpty(vfx) ? "Mana" : vfx, t.visual.position, Mathf.Abs(t.visual.lossyScale.y) / 1.8f);
                    GameAudio.Play(x => x.heal);
                    ui.SpawnPopup(t, restored + " MP", ui.mpColor, false);
                    break;
                }
                case SkillEffect.Revive:
                    t.Revive(power);
                    BattleEffects.Play(string.IsNullOrEmpty(vfx) ? "Heal" : vfx, t.visual.position, Mathf.Abs(t.visual.lossyScale.y) / 1.8f);
                    GameAudio.Play(x => x.heal);
                    ui.SpawnPopup(t, "Revived", ui.healColor, false);
                    break;
            }
        }

        ui.RefreshAll();
        yield return new WaitForSeconds(0.35f);
        if (melee) yield return actor.StepBack();
    }

    // Death effect + sound.
    void KnockOut(BattleUnit t)
    {
        t.OnKnockedOut();
        if (t.team == Team.Enemy)
        {
            GameAudio.Play(x => x.enemyDefeated);
            BattleEffects.Play("Death", t.visual.position + Vector3.up * 0.3f, Mathf.Abs(t.visual.lossyScale.y) / 1.8f);
        }
        else
        {
            GameAudio.Play(x => x.heroDown != null ? x.heroDown : x.enemyDefeated);
            ui.SpawnPopup(t, "KO", ui.koColor, true);
        }
    }

    int ScaledAmount(int stat, int power)
    {
        float v = stat * power / 100f * Random.Range(1f - damageVariance, 1f + damageVariance);
        return Mathf.Max(1, Mathf.RoundToInt(v));
    }

    int RollDamage(BattleUnit user, BattleUnit target, int power, bool magical, bool flatAmount, out bool crit)
    {
        crit = false;
        float raw;
        if (flatAmount)
        {
            raw = power;
        }
        else
        {
            float stat = magical ? user.magic : user.attack;
            raw = stat * power / 100f * Random.Range(1f - damageVariance, 1f + damageVariance);
            raw -= target.defense * (magical ? magicalDefenseWeight : physicalDefenseWeight);
            crit = !magical && Random.value < critChance;
            if (crit) raw *= critMultiplier;
        }
        if (target.isDefending) raw *= defendDamageMultiplier;
        return Mathf.Max(1, Mathf.RoundToInt(raw));
    }

    IEnumerator ShakeCamera(float amount)
    {
        Camera cam = Camera.main;
        if (cam == null || amount <= 0f) yield break;
        float t = 0f, duration = 0.2f;
        while (t < duration)
        {
            t += Time.deltaTime;
            Vector2 offset = Random.insideUnitCircle * amount * (1f - t / duration);
            cam.transform.localPosition = cameraHome + new Vector3(offset.x, offset.y, 0f);
            yield return null;
        }
        cam.transform.localPosition = cameraHome;
    }
}
