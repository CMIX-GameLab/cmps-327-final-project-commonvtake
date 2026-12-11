using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SpriteFrames
{
    public string name;
    public Sprite[] frames;
}

// One hero's stats, skills and look. Edited in the Party Roster asset.
[System.Serializable]
public class HeroData
{
    public string heroName = "Hero";
    public string role = "Warrior";
    [Tooltip("Idle animation frames shown in the Party menu.")]
    public Sprite[] idleFrames;
    [Tooltip("Leader only: Party menu frames for each look on the character creation screen (same order as HeroLook).")]
    public List<SpriteFrames> lookIdleFrames = new List<SpriteFrames>();

    [Header("Stats")]
    public int maxHP = 100;
    public int maxMP = 20;
    public int attack = 15;
    public int defense = 8;
    public int magic = 10;
    public int speed = 10;

    [Header("Basic attack")]
    public string attackVfx = "Hit";
    public BattleSound attackSound = BattleSound.Slash;
    public bool attackProjectile;

    [Header("Magic / Skills")]
    public List<BattleSkill> skills = new List<BattleSkill>();
}

// The party (stats, skills) and the starting bag of items, shared by the Battle scene
// and the Overworld Party/Items menus. Edit hero stats here, not on the Battle scene units.
public class PartyRoster : ScriptableObject
{
    public List<HeroData> heroes = new List<HeroData>();
    public List<BattleItem> items = new List<BattleItem>();

    // Hero 0 is the player's character: it uses the name and look chosen on the character creation screen.
    public string NameOf(int i) => i == 0 ? GameSession.PlayerName : heroes[i].heroName;
    public Sprite[] IdleFramesOf(int i)
    {
        HeroData h = heroes[i];
        int look = GameSession.playerLook;
        if (i == 0 && look > 0 && h.lookIdleFrames != null && look < h.lookIdleFrames.Count
            && h.lookIdleFrames[look].frames != null && h.lookIdleFrames[look].frames.Length > 0)
            return h.lookIdleFrames[look].frames;
        return h.idleFrames;
    }

    // Current HP/MP for hero i, using the saved session if there is one.
    public int CurrentHP(int i) => GameSession.heroHP != null && i < GameSession.heroHP.Length ? GameSession.heroHP[i] : heroes[i].maxHP;
    public int CurrentMP(int i) => GameSession.heroMP != null && i < GameSession.heroMP.Length ? GameSession.heroMP[i] : heroes[i].maxMP;
    public int ItemCount(int i) => GameSession.itemCounts != null && i < GameSession.itemCounts.Length ? GameSession.itemCounts[i] : items[i].count;

    // Makes sure GameSession holds HP/MP/item arrays (so the field menus can change them).
    public void EnsureSession()
    {
        if (GameSession.heroHP == null || GameSession.heroHP.Length != heroes.Count)
        {
            GameSession.heroHP = new int[heroes.Count];
            GameSession.heroMP = new int[heroes.Count];
            for (int i = 0; i < heroes.Count; i++) { GameSession.heroHP[i] = heroes[i].maxHP; GameSession.heroMP[i] = heroes[i].maxMP; }
        }
        if (GameSession.itemCounts == null || GameSession.itemCounts.Length != items.Count)
        {
            GameSession.itemCounts = new int[items.Count];
            for (int i = 0; i < items.Count; i++) GameSession.itemCounts[i] = items[i].count;
        }
    }
}
