using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// One hero row in the Party window.
[System.Serializable]
public class PartyMenuRow
{
    public MenuOption option;
    public Image sprite;
    public SpriteAnimator anim;
    public Text roleText;
    public Text hpText;
    public RectTransform hpFill;
    public Text mpText;
    public RectTransform mpFill;
    public Text statsText;
}

// Field menus opened from the pause menu: Party (status) and Items (use items on the field).
public class PartyMenu : MonoBehaviour
{
    public PartyRoster roster;

    [Header("Party window")]
    public GameObject partyWindow;
    public PartyMenuRow[] rows;
    public MenuOption partyBackOption;
    public Text partyInfo;

    [Header("Items window")]
    public GameObject itemsWindow;
    public Text itemsTitle;
    public MenuOption[] itemOptions;
    public MenuOption itemsBackOption;
    public Text itemsInfo;

    System.Action onClose;
    int chosenItem = -1;

    void Awake()
    {
        if (partyWindow != null) partyWindow.SetActive(false);
        if (itemsWindow != null) itemsWindow.SetActive(false);
    }

    static void Select(MenuOption option)
    {
        if (option == null || EventSystem.current == null) return;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(option.gameObject);
    }

    static void SetFill(RectTransform fill, float fraction)
    {
        if (fill != null) fill.anchorMax = new Vector2(Mathf.Clamp01(fraction), fill.anchorMax.y);
    }

    // ================= Party =================

    public void OpenParty(System.Action close)
    {
        onClose = close;
        partyWindow.SetActive(true);
        partyWindow.transform.SetAsLastSibling();
        GameAudio.Play(a => a.menuOpen);
        for (int i = 0; i < rows.Length; i++)
        {
            PartyMenuRow row = rows[i];
            bool has = roster != null && i < roster.heroes.Count;
            row.option.gameObject.SetActive(has);
            if (!has) continue;
            HeroData h = roster.heroes[i];
            string hn = roster.NameOf(i);
            int hp = roster.CurrentHP(i), mp = roster.CurrentMP(i);
            string skills = h.skills.Count == 0 ? "none" : string.Join(", ", h.skills.ConvertAll(s => s.skillName));
            row.option.Setup(hn, "", true, null, () => partyInfo.text = $"{hn}'s skills: {skills}");
            row.option.SetExtras(CloseParty);
            if (row.roleText != null) row.roleText.text = h.role + (hp <= 0 ? "   (KO)" : "");
            if (row.hpText != null) row.hpText.text = $"{hp}/ {h.maxHP}";
            if (row.mpText != null) row.mpText.text = $"{mp}/ {h.maxMP}";
            SetFill(row.hpFill, (float)hp / Mathf.Max(1, h.maxHP));
            SetFill(row.mpFill, (float)mp / Mathf.Max(1, h.maxMP));
            if (row.statsText != null) row.statsText.text = $"ATK {h.attack}   DEF {h.defense}   MAG {h.magic}   SPD {h.speed}";
            if (row.sprite != null) row.sprite.color = hp > 0 ? Color.white : new Color(0.5f, 0.5f, 0.55f, 1f);
            Sprite[] idle = roster.IdleFramesOf(i);
            if (row.anim != null && idle != null && idle.Length > 0)
            {
                row.anim.clips = new List<SpriteClip> { new SpriteClip { name = "Idle", frames = idle, fps = 10f, loop = true } };
                row.anim.Play("Idle", true);
            }
        }
        partyBackOption.Setup("Back", "", true, CloseParty, () => partyInfo.text = "Return to the menu.");
        partyBackOption.SetExtras(CloseParty);
        Select(rows.Length > 0 ? rows[0].option : partyBackOption);
    }

    void CloseParty()
    {
        GameAudio.Play(a => a.menuClose);
        partyWindow.SetActive(false);
        Finish();
    }

    // ================= Items =================

    public void OpenItems(System.Action close)
    {
        onClose = close;
        roster.EnsureSession();
        itemsWindow.SetActive(true);
        itemsWindow.transform.SetAsLastSibling();
        GameAudio.Play(a => a.menuOpen);
        ShowItemList(0);
    }

    void ShowItemList(int selectIndex)
    {
        chosenItem = -1;
        if (itemsTitle != null) itemsTitle.text = "Items";
        MenuOption toSelect = null;
        for (int i = 0; i < itemOptions.Length; i++)
        {
            if (i >= roster.items.Count) { itemOptions[i].Hide(); continue; }
            int index = i;
            BattleItem item = roster.items[i];
            int count = GameSession.itemCounts[i];
            bool fieldUsable = item.effect != SkillEffect.Damage && count > 0;
            itemOptions[i].Setup(item.itemName, $"x{count}", fieldUsable, () => ChooseTarget(index),
                () => itemsInfo.text = item.effect == SkillEffect.Damage ? item.description + " (battle only)" : item.description);
            itemOptions[i].SetExtras(CloseItems);
            if (i == selectIndex) toSelect = itemOptions[i];
        }
        itemsBackOption.Setup("Back", "", true, CloseItems, () => itemsInfo.text = "Return to the menu.");
        itemsBackOption.SetExtras(CloseItems);
        Select(toSelect != null ? toSelect : itemsBackOption);
    }

    void ChooseTarget(int itemIndex)
    {
        chosenItem = itemIndex;
        BattleItem item = roster.items[itemIndex];
        if (itemsTitle != null) itemsTitle.text = $"Use {item.itemName} on:";
        bool all = item.target == TargetType.AllAllies;
        for (int i = 0; i < itemOptions.Length; i++)
        {
            if (all ? i > 0 : i >= roster.heroes.Count) { itemOptions[i].Hide(); continue; }
            int hero = i;
            if (all)
            {
                itemOptions[i].Setup("Whole Party", "", true, () => UseItem(itemIndex, -1), () => itemsInfo.text = item.description);
            }
            else
            {
                HeroData h = roster.heroes[i];
            string hn = roster.NameOf(i);
                int hp = GameSession.heroHP[i], mp = GameSession.heroMP[i];
                bool ok = item.effect == SkillEffect.Revive ? hp <= 0 : hp > 0;
                itemOptions[i].Setup(hn, $"HP {hp}/{h.maxHP}  MP {mp}/{h.maxMP}", ok, () => UseItem(itemIndex, hero),
                    () => itemsInfo.text = ok ? item.description : (item.effect == SkillEffect.Revive ? $"{hn} isn't knocked out." : $"{hn} is knocked out."));
            }
            itemOptions[i].SetExtras(() => ShowItemList(itemIndex));
        }
        itemsBackOption.Setup("Back", "", true, () => ShowItemList(itemIndex), () => itemsInfo.text = "Choose another item.");
        itemsBackOption.SetExtras(() => ShowItemList(itemIndex));
        Select(itemOptions[0]);
    }

    void UseItem(int itemIndex, int hero)
    {
        BattleItem item = roster.items[itemIndex];
        if (GameSession.itemCounts[itemIndex] <= 0) return;
        GameSession.itemCounts[itemIndex]--;
        string result = "";
        for (int i = 0; i < roster.heroes.Count; i++)
        {
            if (hero >= 0 && i != hero) continue;
            HeroData h = roster.heroes[i];
            string hn = roster.NameOf(i);
            switch (item.effect)
            {
                case SkillEffect.Heal:
                    if (GameSession.heroHP[i] <= 0) break;
                    int before = GameSession.heroHP[i];
                    GameSession.heroHP[i] = Mathf.Min(h.maxHP, before + item.amount);
                    result = $"{hn} recovered {GameSession.heroHP[i] - before} HP!";
                    break;
                case SkillEffect.RestoreMP:
                    if (GameSession.heroHP[i] <= 0) break;
                    int mpBefore = GameSession.heroMP[i];
                    GameSession.heroMP[i] = Mathf.Min(h.maxMP, mpBefore + item.amount);
                    result = $"{hn} recovered {GameSession.heroMP[i] - mpBefore} MP!";
                    break;
                case SkillEffect.Revive:
                    if (GameSession.heroHP[i] > 0) break;
                    GameSession.heroHP[i] = Mathf.Max(1, Mathf.RoundToInt(h.maxHP * item.amount / 100f));
                    result = $"{hn} was revived!";
                    break;
            }
        }
        if (hero < 0) result = $"The party used {item.itemName}!";
        GameAudio.Play(a => a.heal != null ? a.heal : a.itemUse);
        if (GameSession.itemCounts[itemIndex] > 0) ChooseTarget(itemIndex);
        else ShowItemList(itemIndex);
        itemsInfo.text = result;
    }

    void CloseItems()
    {
        GameAudio.Play(a => a.menuClose);
        itemsWindow.SetActive(false);
        Finish();
    }

    // Hides both windows without returning to the pause menu (the menu is closing).
    public void ForceClose()
    {
        if (partyWindow != null) partyWindow.SetActive(false);
        if (itemsWindow != null) itemsWindow.SetActive(false);
        onClose = null;
    }

    void Finish()
    {
        System.Action cb = onClose;
        onClose = null;
        if (cb != null) cb();
    }
}
