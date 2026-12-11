using System.Collections.Generic;
using UnityEngine;

// Remembers progress between the Catacombs and Battle scenes
// (which enemy you touched, party HP/MP, items, defeated enemies, story flags, where you were standing).
public static class GameSession
{
    // Encounter index the Battle scene should run (-1 = none, e.g. Battle scene played directly).
    public static int pendingEncounter = -1;
    public static string pendingEnemyId;

    public static readonly HashSet<string> defeatedEnemies = new HashSet<string>();
    // Enemies whose weakness the player has found (shown when targeting them).
    public static readonly HashSet<string> knownWeaknesses = new HashSet<string>();
    public static Vector3? playerPosition;
    public static Vector2 playerFacing = Vector2.up;
    public static string currentRoom;
    public static string guideRoom; // last area the guide arrow was shown for

    // Story progress: quest_accepted, has_iron_key, taken_<chest>, ... (saved with the game).
    public static readonly HashSet<string> flags = new HashSet<string>();
    public static bool HasFlag(string flag) => !string.IsNullOrEmpty(flag) && flags.Contains(flag);
    // Returns true if the flag was new.
    public static bool SetFlag(string flag) => !string.IsNullOrEmpty(flag) && flags.Add(flag);

    // Party state carried between battles (null = start at full).
    public static int[] heroHP;
    public static int[] heroMP;
    public static int[] itemCounts;

    // Seconds played (shown on save slots) and whether the field should autosave when it loads.
    public static float playTime;
    public static bool autosavePending;

    // Chosen on the character creation screen (kept by ResetAll, saved with the game).
    public const string DefaultPlayerName = "Will";
    public static string playerName = DefaultPlayerName;
    public static bool playerFemale;   // body type B
    public static int playerLook;      // index into every HeroLook's looks list
    public static string PlayerName => string.IsNullOrEmpty(playerName) ? DefaultPlayerName : playerName;

    // Replaces {player} in dialogue, captions and menus with the chosen name.
    public static string Fill(string text) => string.IsNullOrEmpty(text) ? text : text.Replace("{player}", PlayerName);

    public static bool IsDefeated(string enemyId) => !string.IsNullOrEmpty(enemyId) && defeatedEnemies.Contains(enemyId);

    public static void ResetAll()
    {
        pendingEncounter = -1;
        pendingEnemyId = null;
        defeatedEnemies.Clear();
        knownWeaknesses.Clear();
        playerPosition = null;
        playerFacing = Vector2.up;
        currentRoom = null;
        guideRoom = null;
        flags.Clear();
        heroHP = null;
        heroMP = null;
        itemCounts = null;
        playTime = 0f;
        autosavePending = false;
    }

    // Static data survives between Play sessions when domain reload is off; clear it on every Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearOnPlay()
    {
        ResetAll();
        playerName = DefaultPlayerName;
        playerFemale = false;
        playerLook = 0;
    }
}
