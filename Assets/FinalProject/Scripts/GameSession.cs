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
    public static Vector3? playerPosition;
    public static Vector2 playerFacing = Vector2.up;
    public static string currentRoom;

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

    public static bool IsDefeated(string enemyId) => !string.IsNullOrEmpty(enemyId) && defeatedEnemies.Contains(enemyId);

    public static void ResetAll()
    {
        pendingEncounter = -1;
        pendingEnemyId = null;
        defeatedEnemies.Clear();
        playerPosition = null;
        playerFacing = Vector2.up;
        currentRoom = null;
        flags.Clear();
        heroHP = null;
        heroMP = null;
        itemCounts = null;
        playTime = 0f;
        autosavePending = false;
    }

    // Static data survives between Play sessions when domain reload is off; clear it on every Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearOnPlay() => ResetAll();
}
