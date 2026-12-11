using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

// One fighter (hero or enemy). Put it on the unit's root object.
// The art lives on the child called "Visual" (SpriteRenderer + optional Animator).
// Scale the Visual child to resize the character; move the root to reposition it.
public class BattleUnit : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler
{
    [Header("Identity")]
    public string unitName = "Hero";
    public Team team = Team.Party;
    [Tooltip("Face picture shown in the party status window (heroes only). Optional.")]
    public Sprite portrait;

    [Header("Stats")]
    public int maxHP = 100;
    public int maxMP = 20;
    public int attack = 15;
    public int defense = 8;
    public int magic = 10;
    public int speed = 10;

    [Header("Basic attack presentation")]
    [Tooltip("Effect played on the target (see Battle Effects).")]
    public string attackVfx = "Hit";
    public BattleSound attackSound = BattleSound.Slash;
    [Tooltip("Ranged: fire an arrow instead of stepping forward.")]
    public bool attackProjectile;

    [Header("Magic / Skills (heroes get theirs from the Party Roster)")]
    public List<BattleSkill> skills = new List<BattleSkill>();

    [Header("Weakness")]
    [Tooltip("Damage of this type hurts this unit much more (Strike = regular attacks, Slash = sword skills).")]
    public DamageType weakness = DamageType.None;
    public float weaknessMultiplier = 2f;

    [Header("Enemy AI (ignored for heroes)")]
    [Tooltip("Chance to use a skill instead of a basic attack (when it has the MP).")]
    [Range(0f, 1f)] public float skillChance = 0.35f;
    [Tooltip("Chance to go after the hero with the lowest HP instead of a random one.")]
    [Range(0f, 1f)] public float targetWeakestChance = 0.4f;

    [Header("Visuals")]
    [Tooltip("Child holding the SpriteRenderer (and Animator if you add one). Found automatically if it is named 'Visual'.")]
    public Transform visual;
    [Tooltip("Size of the character's body in the Visual's local units (feet at the pivot). Used for clicking, the target hand and damage numbers.")]
    public Vector2 bodySize = new Vector2(1.2f, 1.4f);
    public float lungeDistance = 0.8f;
    public float lungeTime = 0.12f;
    public Color hurtFlashColor = new Color(1f, 0.35f, 0.35f, 1f);
    [Tooltip("Tint applied to a knocked-out hero.")]
    public Color koTint = new Color(0.45f, 0.45f, 0.5f, 0.6f);

    [Header("Animator trigger names (only fired if the Animator has them)")]
    public string attackTrigger = "Attack";
    public string hurtTrigger = "Hurt";
    public string defendTrigger = "Defend";
    public string itemTrigger = "Item";
    public string dieTrigger = "Die";
    public string reviveTrigger = "Revive";
    public string victoryTrigger = "Victory";

    [Header("Runtime (read only)")]
    public int currentHP;
    public int currentMP;
    public bool isDefending;

    public bool IsAlive => currentHP > 0;
    public SpriteRenderer SpriteRend { get; private set; }
    public Animator Anim { get; private set; }
    public SpriteAnimator SpriteAnim { get; private set; }

    Vector3 visualHome;
    Color baseColor = Color.white;
    Collider2D clickCollider;
    bool cached;
    bool statsInitialized;
    Coroutine fadeRoutine;

    void Awake()
    {
        CacheVisuals();
    }

    void CacheVisuals()
    {
        if (cached) return;
        cached = true;

        if (visual == null)
        {
            Transform t = transform.Find("Visual");
            visual = t != null ? t : transform;
        }
        visualHome = visual.localPosition;

        SpriteRend = visual.GetComponentInChildren<SpriteRenderer>(true);
        Anim = visual.GetComponentInChildren<Animator>(true);
        SpriteAnim = visual.GetComponentInChildren<SpriteAnimator>(true);
        if (SpriteRend != null) baseColor = SpriteRend.color;

        // Collider so the unit can be clicked/hovered when targeting.
        GameObject host = SpriteRend != null ? SpriteRend.gameObject : visual.gameObject;
        clickCollider = host.GetComponent<Collider2D>();
        if (clickCollider == null)
        {
            BoxCollider2D box = host.AddComponent<BoxCollider2D>();
            if (bodySize.x > 0f && bodySize.y > 0f)
            {
                box.size = bodySize;
                box.offset = new Vector2(0f, bodySize.y * 0.5f);
            }
            else if (SpriteRend != null && SpriteRend.sprite != null)
            {
                Bounds b = SpriteRend.sprite.bounds; // local space of the sprite
                box.size = b.size;
                box.offset = b.center;
            }
            clickCollider = box;
        }
    }

    // Called by the BattleManager at the start of each encounter.
    public void ResetForBattle(bool fullRestore)
    {
        CacheVisuals();
        if (fullRestore || !statsInitialized)
        {
            currentHP = maxHP;
            currentMP = maxMP;
            statsInitialized = true;
        }
        isDefending = false;
        visual.localPosition = visualHome;
        RefreshKOVisual(true);
    }

    // ---------- Stat changes ----------

    public int ApplyDamage(int amount)
    {
        currentHP = Mathf.Max(0, currentHP - amount);
        return amount;
    }

    public int ApplyHeal(int amount)
    {
        int before = currentHP;
        currentHP = Mathf.Min(maxHP, currentHP + amount);
        return currentHP - before;
    }

    public int ApplyMP(int amount)
    {
        int before = currentMP;
        currentMP = Mathf.Min(maxMP, currentMP + amount);
        return currentMP - before;
    }

    public void Revive(int percentOfMaxHP)
    {
        currentHP = Mathf.Clamp(Mathf.RoundToInt(maxHP * percentOfMaxHP / 100f), 1, maxHP);
        TryTrigger(reviveTrigger);
        RefreshKOVisual(false);
    }

    public void OnKnockedOut()
    {
        TryTrigger(dieTrigger);
        RefreshKOVisual(false);
    }

    // ---------- Animation helpers ----------

    // Plays an animation by name: a SpriteAnimator clip with that name if there is one,
    // otherwise an Animator trigger parameter with that name. Missing ones are simply skipped.
    public bool TryTrigger(string triggerName)
    {
        if (SpriteAnim != null && !string.IsNullOrEmpty(triggerName) && SpriteAnim.Play(triggerName, true))
            return true;
        if (Anim == null || Anim.runtimeAnimatorController == null || string.IsNullOrEmpty(triggerName))
            return false;
        foreach (AnimatorControllerParameter p in Anim.parameters)
        {
            if (p.type == AnimatorControllerParameterType.Trigger && p.name == triggerName)
            {
                Anim.SetTrigger(triggerName);
                return true;
            }
        }
        return false;
    }

    public IEnumerator StepForward(float directionX)
    {
        Vector3 end = visualHome + new Vector3(directionX * lungeDistance, 0f, 0f);
        yield return MoveVisual(visual.localPosition, end, lungeTime);
    }

    public IEnumerator StepBack()
    {
        yield return MoveVisual(visual.localPosition, visualHome, lungeTime * 1.5f);
    }

    public IEnumerator SmallHop()
    {
        Vector3 up = visualHome + new Vector3(0f, 0.25f, 0f);
        yield return MoveVisual(visualHome, up, 0.08f);
        yield return MoveVisual(up, visualHome, 0.1f);
    }

    IEnumerator MoveVisual(Vector3 from, Vector3 to, float time)
    {
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            visual.localPosition = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / time));
            yield return null;
        }
        visual.localPosition = to;
    }

    public IEnumerator HitReaction()
    {
        TryTrigger(hurtTrigger);
        float duration = 0.25f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = t / duration;
            float shake = (1f - k) * 0.12f;
            visual.localPosition = visualHome + new Vector3(Random.Range(-shake, shake), 0f, 0f);
            if (SpriteRend != null) SpriteRend.color = Color.Lerp(hurtFlashColor, RestColor(), k);
            yield return null;
        }
        visual.localPosition = visualHome;
        RefreshKOVisual(false);
    }

    Color RestColor()
    {
        if (IsAlive) return baseColor;
        if (team == Team.Party) return baseColor * koTint;
        return new Color(baseColor.r, baseColor.g, baseColor.b, 0f);
    }

    // Updates tint/collider for alive vs knocked out. Dead enemies fade away; dead heroes go gray.
    public void RefreshKOVisual(bool instant)
    {
        if (SpriteAnim != null) SpriteAnim.paused = !IsAlive;
        if (SpriteRend == null) return;
        if (fadeRoutine != null) { StopCoroutine(fadeRoutine); fadeRoutine = null; }

        if (IsAlive || team == Team.Party)
        {
            SpriteRend.color = RestColor();
            if (clickCollider != null) clickCollider.enabled = true;
            return;
        }

        if (clickCollider != null) clickCollider.enabled = false;
        if (instant || !gameObject.activeInHierarchy) SpriteRend.color = RestColor();
        else fadeRoutine = StartCoroutine(FadeOut());
    }

    IEnumerator FadeOut()
    {
        Color start = SpriteRend.color;
        Color end = RestColor();
        float t = 0f;
        while (t < 0.5f)
        {
            t += Time.deltaTime;
            SpriteRend.color = Color.Lerp(start, end, t / 0.5f);
            yield return null;
        }
        SpriteRend.color = end;
        fadeRoutine = null;
    }

    // ---------- Positions used by the UI ----------

    // Top-center of the sprite in world space (damage numbers spawn here).
    public Vector3 TopPoint()
    {
        if (bodySize.y > 0f)
            return visual.position + Vector3.up * (bodySize.y * Mathf.Abs(visual.lossyScale.y) + 0.15f);
        if (SpriteRend != null && SpriteRend.sprite != null)
        {
            Bounds b = SpriteRend.bounds;
            return new Vector3(b.center.x, b.max.y, 0f);
        }
        return visual.position + Vector3.up;
    }

    // Middle of the body in world space (effects and arrows aim here).
    public Vector3 BodyCenter()
    {
        CacheVisuals();
        return visual.position + Vector3.up * (bodySize.y * 0.5f * Mathf.Abs(visual.lossyScale.y));
    }

    // Copies a hero's stats/skills from the Party Roster.
    public void ApplyHero(HeroData h)
    {
        if (h == null) return;
        unitName = h.heroName;
        maxHP = h.maxHP; maxMP = h.maxMP;
        attack = h.attack; defense = h.defense; magic = h.magic; speed = h.speed;
        attackVfx = h.attackVfx; attackSound = h.attackSound; attackProjectile = h.attackProjectile;
        skills = new List<BattleSkill>(h.skills);
    }

    // Left-middle of the sprite in world space (the targeting hand points here).
    public Vector3 CursorPoint()
    {
        if (bodySize.x > 0f && bodySize.y > 0f)
            return visual.position + new Vector3(-bodySize.x * 0.5f * Mathf.Abs(visual.lossyScale.x),
                                                 bodySize.y * 0.5f * Mathf.Abs(visual.lossyScale.y), 0f);
        if (SpriteRend != null && SpriteRend.sprite != null)
        {
            Bounds b = SpriteRend.bounds;
            return new Vector3(b.min.x, b.center.y, 0f);
        }
        return visual.position + Vector3.left * 0.5f;
    }

    // ---------- Mouse targeting ----------

    public void OnPointerClick(PointerEventData eventData)
    {
        BattleManager m = BattleManager.Instance;
        if (m != null && m.ui != null) m.ui.OnUnitClicked(this);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        BattleManager m = BattleManager.Instance;
        if (m != null && m.ui != null) m.ui.OnUnitHovered(this);
    }
}
