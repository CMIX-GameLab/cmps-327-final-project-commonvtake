using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// One row of the party status window (name / HP / MP like FF7).
[System.Serializable]
public class PartyStatusRow
{
    public GameObject root;
    public Image highlight;
    public Image portrait;
    public Text nameText;
    public Text hpText;
    public RectTransform hpFill;
    public Text mpText;
    public RectTransform mpFill;
}

// All battle menus and HUD. Lives on the Canvas.
public class BattleUI : MonoBehaviour
{
    [Header("Your assets (optional - drag them in)")]
    [Tooltip("Pixel font applied to every Text in the battle UI when the game starts.")]
    public Font uiFont;
    [Tooltip("Pointing-hand cursor sprite (points RIGHT). Used for menus and targeting.")]
    public Sprite cursorSprite;
    public Vector2 cursorSpriteSize = new Vector2(56f, 40f);
    [Tooltip("Rotation (degrees) applied to the cursor sprite so it points right. -90 turns an upward-pointing hand to the right.")]
    public float cursorSpriteRotation = 0f;
    [Tooltip("Adds a dark drop shadow to every Text at runtime (FF-style).")]
    public bool addTextShadows = true;
    [Tooltip("Show enemy HP in the target list (handy while tuning; classic FF hides it).")]
    public bool showEnemyHpInTargetList = true;

    [Header("Colors")]
    public Color textColor = Color.white;
    public Color labelColor = new Color(0.36f, 0.83f, 0.9f);
    public Color disabledColor = new Color(0.55f, 0.55f, 0.6f);
    public Color activeColor = new Color(1f, 0.9f, 0.35f);
    public Color lowHpColor = new Color(1f, 0.85f, 0.3f);
    public Color koColor = new Color(1f, 0.4f, 0.4f);
    public Color damageColor = Color.white;
    public Color critColor = new Color(1f, 0.85f, 0.2f);
    public Color healColor = new Color(0.45f, 1f, 0.55f);
    public Color mpColor = new Color(0.45f, 0.75f, 1f);
    [Tooltip("Outline drawn around the unit(s) being targeted.")]
    public Color outlineColor = new Color(1f, 0.92f, 0.35f, 1f);
    [Tooltip("Flat-colour sprite shader used for the outline (Shaders/SpriteSolidColor).")]
    public Shader outlineShader;
    public Color infoColor = new Color(0.8f, 0.8f, 0.85f);

    [Header("Message bar (top)")]
    public Text messageText;

    [Header("Turn order window")]
    public Text encounterText;
    public Text turnOrderText;

    [Header("Enemy list window")]
    public Text[] enemyNameLabels;

    [Header("Party status window")]
    public PartyStatusRow[] partyRows;

    [Header("Command window")]
    public GameObject commandWindow;
    public MenuOption attackOption;
    public MenuOption magicOption;
    public MenuOption itemOption;
    public MenuOption defendOption;

    [Header("List window (Magic / Item / Target)")]
    public GameObject listWindow;
    public Text listTitle;
    public MenuOption[] listOptions;
    public MenuOption backOption;

    [Header("Cursors")]
    public RectTransform menuCursor;
    public RectTransform targetCursor;

    [Header("Result window")]
    public GameObject resultWindow;
    public Text resultTitle;
    public Text resultBody;
    public MenuOption resultButton;

    [Header("Damage popups")]
    public Text popupTemplate;
    public float popupRise = 70f;
    public float popupDuration = 0.9f;

    BattleManager manager;
    System.Action cancelAction;
    System.Action<List<BattleUnit>> onTargetsPicked;
    List<BattleUnit> targetCandidates = new List<BattleUnit>();
    List<MenuOption> targetOptionOrder = new List<MenuOption>();
    BattleUnit hoveredTarget;
    bool targeting;
    bool targetAll;
    GameObject lastSelected;

    void Awake()
    {
        manager = FindFirstObjectByType<BattleManager>();
        ApplyFontAndShadows();
        ApplyCursorSprite(menuCursor);
        ApplyCursorSprite(targetCursor);
        if (popupTemplate != null) popupTemplate.gameObject.SetActive(false);
        if (resultWindow != null) resultWindow.SetActive(false);
        CloseMenus();
    }

    void ApplyFontAndShadows()
    {
        Font font = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        foreach (Text t in GetComponentsInChildren<Text>(true))
        {
            if (uiFont != null || t.font == null) t.font = font;
            if (addTextShadows && t.GetComponent<Shadow>() == null)
            {
                Shadow s = t.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0f, 0f, 0f, 0.85f);
                s.effectDistance = new Vector2(2f, -2f);
            }
        }
    }

    void ApplyCursorSprite(RectTransform cursor)
    {
        if (cursor == null || cursorSprite == null) return;
        Image img = cursor.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = cursorSprite;
            img.color = Color.white;
            img.preserveAspect = true;
        }
        cursor.localRotation = Quaternion.Euler(0f, 0f, cursorSpriteRotation);
        cursor.sizeDelta = cursorSpriteSize;
    }

    // ================= Cursors =================

    void LateUpdate()
    {
        EventSystem es = EventSystem.current;
        GameObject sel = es != null ? es.currentSelectedGameObject : null;

        // Keep keyboard focus if the player clicks empty space while a menu is open.
        bool menuOpen = (commandWindow != null && commandWindow.activeSelf) ||
                        (listWindow != null && listWindow.activeSelf) ||
                        (resultWindow != null && resultWindow.activeSelf);
        if (menuOpen && sel == null && lastSelected != null && lastSelected.activeInHierarchy && es != null)
        {
            es.SetSelectedGameObject(lastSelected);
            sel = lastSelected;
        }
        if (sel != null) lastSelected = sel;

        if (menuCursor != null)
        {
            // While picking a target only the hand over the target shows (no second pointer on the list).
            bool show = menuOpen && !targeting && sel != null && sel.activeInHierarchy && sel.GetComponent<MenuOption>() != null;
            menuCursor.gameObject.SetActive(show);
            if (show)
            {
                menuCursor.SetAsLastSibling();
                PlaceLeftOf(menuCursor, (RectTransform)sel.transform);
            }
        }

        UpdateOutlines();

        if (targetCursor != null)
        {
            bool show = targeting && hoveredTarget != null && Camera.main != null;
            targetCursor.gameObject.SetActive(show);
            if (show)
            {
                targetCursor.SetAsLastSibling();
                Vector3 p = Camera.main.WorldToScreenPoint(hoveredTarget.CursorPoint());
                float w = targetCursor.rect.width * targetCursor.lossyScale.x;
                float bob = Mathf.Sin(Time.unscaledTime * 8f) * 6f * targetCursor.lossyScale.x;
                targetCursor.position = new Vector3(p.x - w * 0.5f - 8f * targetCursor.lossyScale.x + bob, p.y, 0f);
            }
        }
    }

    // Outlines the hovered target (or every candidate for "All Enemies" / "Whole Party").
    readonly List<BattleUnit> outlined = new List<BattleUnit>();
    void UpdateOutlines()
    {
        List<BattleUnit> want = new List<BattleUnit>();
        if (targeting && hoveredTarget != null)
        {
            if (targetAll) { foreach (BattleUnit u in targetCandidates) if (u != null && u.IsAlive) want.Add(u); }
            else want.Add(hoveredTarget);
        }
        for (int i = outlined.Count - 1; i >= 0; i--)
        {
            BattleUnit u = outlined[i];
            if (u != null && want.Contains(u)) continue;
            if (u != null && u.visual != null) SpriteOutline.Set(u.visual.GetComponent<SpriteRenderer>(), false, outlineColor, outlineShader);
            outlined.RemoveAt(i);
        }
        foreach (BattleUnit u in want)
        {
            if (outlined.Contains(u) || u.visual == null) continue;
            SpriteOutline.Set(u.visual.GetComponent<SpriteRenderer>(), true, outlineColor, outlineShader);
            outlined.Add(u);
        }
    }

    static void PlaceLeftOf(RectTransform cursor, RectTransform target)
    {
        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners); // 0 = bottom-left, 1 = top-left
        Vector3 leftMid = (corners[0] + corners[1]) * 0.5f;
        float w = cursor.rect.width * cursor.lossyScale.x;
        cursor.position = leftMid - new Vector3(w * 0.5f + 4f * cursor.lossyScale.x, 0f, 0f);
    }

    void Select(MenuOption option)
    {
        if (option == null || EventSystem.current == null) return;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(option.gameObject);
        lastSelected = option.gameObject;
    }

    // ================= HUD =================

    public void ShowMessage(string text)
    {
        if (messageText != null) messageText.text = text;
    }

    public void RefreshAll()
    {
        if (manager == null) return;
        RefreshTurnOrder();
        RefreshEnemyList();
        RefreshParty();
    }

    void RefreshTurnOrder()
    {
        if (encounterText != null)
            encounterText.text = $"Battle {manager.EncounterIndex + 1}/{manager.encounters.Count}   Round {Mathf.Max(1, manager.Round)}";

        if (turnOrderText == null) return;
        string active = ColorUtility.ToHtmlStringRGB(activeColor);
        string label = ColorUtility.ToHtmlStringRGB(labelColor);
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append($"<color=#{label}>Turn Order</color>\n");
        if (manager.ActiveUnit != null) sb.Append($"<color=#{active}>> {manager.ActiveUnit.unitName}</color>\n");
        int shown = 0;
        foreach (BattleUnit u in manager.TurnQueue)
        {
            if (u == null || !u.IsAlive) continue;
            sb.Append("   ").Append(u.unitName).Append('\n');
            if (++shown >= 6) break;
        }
        turnOrderText.text = sb.ToString();
    }

    void RefreshEnemyList()
    {
        if (enemyNameLabels == null) return;
        for (int i = 0; i < enemyNameLabels.Length; i++)
        {
            Text label = enemyNameLabels[i];
            if (label == null) continue;
            BattleUnit e = i < manager.Enemies.Count ? manager.Enemies[i] : null;
            label.text = e != null && e.IsAlive ? e.unitName : "";
            label.color = e != null && e == manager.ActiveUnit ? activeColor : textColor;
        }
    }

    void RefreshParty()
    {
        if (partyRows == null) return;
        for (int i = 0; i < partyRows.Length; i++)
        {
            PartyStatusRow row = partyRows[i];
            if (row == null || row.root == null) continue;
            BattleUnit hero = i < manager.party.Count ? manager.party[i] : null;
            row.root.SetActive(hero != null);
            if (hero == null) continue;

            float hpFrac = hero.maxHP > 0 ? (float)hero.currentHP / hero.maxHP : 0f;
            float mpFrac = hero.maxMP > 0 ? (float)hero.currentMP / hero.maxMP : 0f;

            if (row.nameText != null)
            {
                row.nameText.text = hero.unitName;
                row.nameText.color = !hero.IsAlive ? koColor : hero == manager.ActiveUnit ? activeColor : textColor;
            }
            if (row.hpText != null)
            {
                row.hpText.text = $"{hero.currentHP}/ {hero.maxHP}";
                row.hpText.color = !hero.IsAlive ? koColor : hpFrac <= 0.25f ? lowHpColor : textColor;
            }
            if (row.mpText != null) row.mpText.text = $"{hero.currentMP}/ {hero.maxMP}";
            SetFill(row.hpFill, hpFrac);
            SetFill(row.mpFill, mpFrac);
            if (row.mpFill != null)
            {
                Image mpImg = row.mpFill.GetComponent<Image>();
                if (mpImg != null) mpImg.color = GameSettings.colorblindMode ? new Color(1f, 0.6f, 0.15f) : new Color(0.4f, 0.9f, 0.55f);
            }

            if (row.highlight != null) row.highlight.enabled = hero == manager.ActiveUnit;
            if (row.portrait != null)
            {
                row.portrait.enabled = hero.portrait != null;
                row.portrait.sprite = hero.portrait;
                row.portrait.preserveAspect = true;
                row.portrait.color = hero.IsAlive ? Color.white : new Color(0.5f, 0.5f, 0.5f, 1f);
            }
        }
    }

    static void SetFill(RectTransform fill, float fraction)
    {
        if (fill == null) return;
        fill.anchorMax = new Vector2(Mathf.Clamp01(fraction), fill.anchorMax.y);
    }

    // ================= Menus =================

    public void OpenCommandMenu(BattleUnit hero)
    {
        targeting = false;
        hoveredTarget = null;
        if (listWindow != null) listWindow.SetActive(false);
        commandWindow.SetActive(true);
        ShowMessage($"{hero.unitName}'s turn");

        bool hasSkills = hero.skills.Count > 0;
        bool hasItems = manager.items.Exists(i => i.count > 0);
        int defendPct = Mathf.RoundToInt((1f - manager.defendDamageMultiplier) * 100f);

        attackOption.Setup("Attack", "", true,
            () => BeginTargeting(hero, TargetType.SingleOpponent, SkillEffect.Damage,
                t => Submit(new BattleAction { actor = hero, kind = ActionKind.Attack, targets = t }),
                () => OpenCommandMenu(hero)),
            () => ShowMessage("Strike one enemy with your weapon."));

        magicOption.Setup("Magic", "", hasSkills,
            () => OpenSkillList(hero),
            () => ShowMessage(hasSkills ? "Use a spell or skill." : $"{hero.unitName} knows no magic."));

        itemOption.Setup("Item", "", hasItems,
            () => OpenItemList(hero),
            () => ShowMessage(hasItems ? "Use an item from the bag." : "The bag is empty."));

        defendOption.Setup("Defend", "", true,
            () => Submit(new BattleAction { actor = hero, kind = ActionKind.Defend }),
            () => ShowMessage($"Take {defendPct}% less damage until your next turn."));

        cancelAction = null;
        Select(attackOption);
        RefreshAll();
    }

    void OpenSkillList(BattleUnit hero)
    {
        OpenList("Magic");
        for (int i = 0; i < listOptions.Length; i++)
        {
            if (i >= hero.skills.Count) { listOptions[i].Hide(); continue; }
            BattleSkill skill = hero.skills[i];
            bool usable = hero.currentMP >= skill.mpCost && manager.GetCandidates(hero, skill.target, skill.effect).Count > 0;
            listOptions[i].Setup(skill.skillName, skill.mpCost > 0 ? $"{skill.mpCost} MP" : "", usable,
                () => BeginTargeting(hero, skill.target, skill.effect,
                    t => Submit(new BattleAction { actor = hero, kind = ActionKind.Skill, skill = skill, targets = t }),
                    () => OpenSkillList(hero)),
                () => ShowMessage(skill.description));
        }
        SetBack(() => OpenCommandMenu(hero));
        SelectFirstListOption();
    }

    void OpenItemList(BattleUnit hero)
    {
        OpenList("Item");
        List<BattleItem> owned = manager.items.FindAll(it => it.count > 0);
        for (int i = 0; i < listOptions.Length; i++)
        {
            if (i >= owned.Count) { listOptions[i].Hide(); continue; }
            BattleItem item = owned[i];
            bool usable = manager.GetCandidates(hero, item.target, item.effect).Count > 0;
            listOptions[i].Setup(item.itemName, $"x{item.count}", usable,
                () => BeginTargeting(hero, item.target, item.effect,
                    t => Submit(new BattleAction { actor = hero, kind = ActionKind.Item, item = item, targets = t }),
                    () => OpenItemList(hero)),
                () => ShowMessage(item.description));
        }
        SetBack(() => OpenCommandMenu(hero));
        SelectFirstListOption();
    }

    void BeginTargeting(BattleUnit hero, TargetType type, SkillEffect effect,
                        System.Action<List<BattleUnit>> picked, System.Action cancel)
    {
        List<BattleUnit> candidates = manager.GetCandidates(hero, type, effect);
        if (candidates.Count == 0) { cancel(); return; }

        OpenList("Target");
        PlaceListWindow(candidates[0].team == Team.Enemy);
        targeting = true;
        targetCandidates = candidates;
        onTargetsPicked = picked;
        targetOptionOrder.Clear();
        targetAll = BattleManager.IsMultiTarget(type);

        if (targetAll || type == TargetType.Self)
        {
            string label = type == TargetType.Self ? hero.unitName
                         : type == TargetType.AllOpponents ? "All Enemies" : "Whole Party";
            listOptions[0].Setup(label, "", true, () => PickTargets(candidates),
                () => { hoveredTarget = candidates[0]; ShowMessage($"Target: {label}"); });
            for (int i = 1; i < listOptions.Length; i++) listOptions[i].Hide();
        }
        else
        {
            for (int i = 0; i < listOptions.Length; i++)
            {
                if (i >= candidates.Count) { listOptions[i].Hide(); continue; }
                BattleUnit u = candidates[i];
                bool showHp = u.team == Team.Party || showEnemyHpInTargetList;
                listOptions[i].Setup(u.unitName, showHp ? $"HP {u.currentHP}/{u.maxHP}" : "", true,
                    () => PickTargets(new List<BattleUnit> { u }),
                    () => { hoveredTarget = u; ShowMessage(TargetMessage(u)); });
                targetOptionOrder.Add(listOptions[i]);
            }
        }

        SetBack(cancel);
        // Only the targets can be picked: Cancel (B / Esc / right-click) goes back instead of a Back row.
        if (backOption != null) backOption.gameObject.SetActive(false);
        foreach (MenuOption o in listOptions) if (o != null && o.gameObject.activeSelf) o.SetExtras(cancel);
        SelectFirstListOption();
    }

    // The list window normally sits over the left (enemy) side. While picking an enemy it moves to the
    // right side, so it never covers the enemy the hand cursor is pointing at.
    Vector2 listHomeAnchorMin, listHomeAnchorMax, listHomePivot, listHomePos;
    bool listHomeSaved;

    void PlaceListWindow(bool rightSide)
    {
        RectTransform r = listWindow != null ? listWindow.transform as RectTransform : null;
        if (r == null) return;
        if (!listHomeSaved)
        {
            listHomeAnchorMin = r.anchorMin; listHomeAnchorMax = r.anchorMax; listHomePivot = r.pivot; listHomePos = r.anchoredPosition;
            listHomeSaved = true;
        }
        if (rightSide)
        {
            r.anchorMin = new Vector2(1f, listHomeAnchorMin.y);
            r.anchorMax = new Vector2(1f, listHomeAnchorMax.y);
            r.pivot = new Vector2(1f, listHomePivot.y);
            r.anchoredPosition = new Vector2(-Mathf.Abs(listHomePos.x), listHomePos.y);
        }
        else
        {
            r.anchorMin = listHomeAnchorMin; r.anchorMax = listHomeAnchorMax; r.pivot = listHomePivot; r.anchoredPosition = listHomePos;
        }
    }

    void OpenList(string title)
    {
        commandWindow.SetActive(false);
        PlaceListWindow(false);
        listWindow.SetActive(true);
        if (listTitle != null) listTitle.text = title;
        targeting = false;
        hoveredTarget = null;
    }

    void SetBack(System.Action back)
    {
        cancelAction = back;
        if (backOption != null) backOption.Setup("Back", "", true, back, () => ShowMessage("Go back."));
    }

    void SelectFirstListOption()
    {
        foreach (MenuOption o in listOptions)
        {
            if (o.gameObject.activeSelf && o.IsEnabledOption) { Select(o); return; }
        }
        foreach (MenuOption o in listOptions)
        {
            if (o.gameObject.activeSelf) { Select(o); return; }
        }
        Select(backOption);
    }

    static string TargetMessage(BattleUnit u)
    {
        string msg = $"Target: {u.unitName}";
        if (u.team == Team.Enemy && u.weakness != DamageType.None && GameSession.knownWeaknesses.Contains(u.unitName))
            msg += $"   (weak to {BattleManager.TypeName(u.weakness)})";
        return msg;
    }

    void PickTargets(List<BattleUnit> targets)
    {
        System.Action<List<BattleUnit>> callback = onTargetsPicked;
        onTargetsPicked = null;
        targeting = false;
        hoveredTarget = null;
        if (callback != null) callback(targets);
    }

    void Submit(BattleAction action)
    {
        CloseMenus();
        manager.SubmitAction(action);
    }

    // Escape / Backspace / gamepad B (the input module's Cancel) goes back a menu.
    public void Cancel()
    {
        if (cancelAction != null) cancelAction();
    }

    public void CloseMenus()
    {
        if (commandWindow != null) commandWindow.SetActive(false);
        if (listWindow != null) listWindow.SetActive(false);
        targeting = false;
        hoveredTarget = null;
        cancelAction = null;
        onTargetsPicked = null;
        lastSelected = null;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    // ================= Clicking sprites directly =================

    public void OnUnitClicked(BattleUnit unit)
    {
        if (!targeting || !targetCandidates.Contains(unit)) return;
        PickTargets(targetAll ? targetCandidates : new List<BattleUnit> { unit });
    }

    public void OnUnitHovered(BattleUnit unit)
    {
        if (!targeting || !targetCandidates.Contains(unit)) return;
        hoveredTarget = unit;
        if (!targetAll)
        {
            int index = targetCandidates.IndexOf(unit);
            if (index >= 0 && index < targetOptionOrder.Count) Select(targetOptionOrder[index]);
        }
    }

    // ================= Result window =================

    public void ShowResult(string title, string body, string buttonLabel, System.Action onContinue)
    {
        CloseMenus();
        resultWindow.SetActive(true);
        resultWindow.transform.SetAsLastSibling();
        if (resultTitle != null) resultTitle.text = title;
        if (resultBody != null) resultBody.text = body;
        resultButton.Setup(buttonLabel, "", true, () =>
        {
            resultWindow.SetActive(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            onContinue();
        }, null);
        Select(resultButton);
    }

    // ================= Damage numbers =================

    public void SpawnPopup(BattleUnit unit, string text, Color color, bool big)
    {
        if (popupTemplate == null || unit == null || Camera.main == null) return;
        if (GameSettings.colorblindMode)
        {
            // Blue / orange palette instead of green / red / yellow.
            if (color == healColor) color = new Color(0.45f, 0.75f, 1f);
            else if (color == critColor) color = new Color(1f, 0.6f, 0.1f);
            else if (color == mpColor) color = new Color(0.8f, 0.6f, 1f);
        }
        Text p = Instantiate(popupTemplate, popupTemplate.transform.parent);
        p.gameObject.SetActive(true);
        p.transform.SetAsLastSibling();
        p.text = text;
        p.color = color;
        p.horizontalOverflow = HorizontalWrapMode.Overflow; // "48  WEAK!" stays on one line
        if (big) p.fontSize = Mathf.RoundToInt(popupTemplate.fontSize * 1.35f);
        Vector3 screen = Camera.main.WorldToScreenPoint(unit.TopPoint());
        p.transform.position = new Vector3(screen.x, screen.y, 0f);
        StartCoroutine(AnimatePopup(p));
    }

    IEnumerator AnimatePopup(Text p)
    {
        RectTransform rt = p.rectTransform;
        Vector3 start = rt.position;
        float scale = rt.lossyScale.y;
        Color c = p.color;
        float t = 0f;
        while (t < popupDuration)
        {
            t += Time.deltaTime;
            float k = t / popupDuration;
            float rise = 1f - (1f - k) * (1f - k); // ease out
            rt.position = start + Vector3.up * (popupRise * scale * rise);
            p.color = new Color(c.r, c.g, c.b, k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f);
            yield return null;
        }
        Destroy(p.gameObject);
    }
}
