using System.Collections.Generic;
using System.IO;
using UnityEngine;

// What gets written to disk for one save slot.
[System.Serializable]
public class SaveData
{
    public long savedTicks;
    public float playTime;
    public List<string> defeatedEnemies = new List<string>();
    public bool hasPosition;
    public float playerX, playerY;
    public int[] heroHP;
    public int[] heroMP;
    public int[] itemCounts;
    public List<string> flags = new List<string>();
    public string room;
    public string playerName;
    public bool playerFemale;
    public int playerLook;
}

// JSON save files in Application.persistentDataPath.
// Slot 0 = Autosave (written after every won battle), slots 1-3 = manual saves from the pause menu.
public static class SaveSystem
{
    public const int ManualSlots = 3;

    static string PathFor(int slot) =>
        Path.Combine(Application.persistentDataPath, slot == 0 ? "autosave.json" : $"save{slot}.json");

    public static string SlotName(int slot) => slot == 0 ? "Autosave" : $"Slot {slot}";

    public static bool Exists(int slot) => File.Exists(PathFor(slot));

    public static SaveData Read(int slot)
    {
        try
        {
            string path = PathFor(slot);
            if (!File.Exists(path)) return null;
            return JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Could not read save {slot}: {e.Message}");
            return null;
        }
    }

    // Saves the current GameSession (set GameSession.playerPosition first).
    public static void Write(int slot)
    {
        SaveData d = new SaveData
        {
            savedTicks = System.DateTime.Now.Ticks,
            playTime = GameSession.playTime,
            defeatedEnemies = new List<string>(GameSession.defeatedEnemies),
            hasPosition = GameSession.playerPosition.HasValue,
            heroHP = GameSession.heroHP,
            heroMP = GameSession.heroMP,
            itemCounts = GameSession.itemCounts,
            flags = new List<string>(GameSession.flags),
            room = GameSession.currentRoom,
            playerName = GameSession.PlayerName,
            playerFemale = GameSession.playerFemale,
            playerLook = GameSession.playerLook,
        };
        if (d.hasPosition)
        {
            d.playerX = GameSession.playerPosition.Value.x;
            d.playerY = GameSession.playerPosition.Value.y;
        }
        try
        {
            File.WriteAllText(PathFor(slot), JsonUtility.ToJson(d, true));
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Could not write save {slot}: {e.Message}");
        }
    }

    // Loads a save into GameSession (then load the Catacombs scene).
    public static bool Apply(int slot)
    {
        SaveData d = Read(slot);
        if (d == null) return false;
        GameSession.ResetAll();
        GameSession.playTime = d.playTime;
        if (d.defeatedEnemies != null) foreach (string id in d.defeatedEnemies) GameSession.defeatedEnemies.Add(id);
        if (d.hasPosition) GameSession.playerPosition = new Vector3(d.playerX, d.playerY, 0f);
        GameSession.heroHP = d.heroHP != null && d.heroHP.Length > 0 ? d.heroHP : null;
        GameSession.heroMP = d.heroMP != null && d.heroMP.Length > 0 ? d.heroMP : null;
        GameSession.itemCounts = d.itemCounts != null && d.itemCounts.Length > 0 ? d.itemCounts : null;
        if (d.flags != null) foreach (string f in d.flags) GameSession.flags.Add(f);
        GameSession.currentRoom = d.room;
        GameSession.playerName = string.IsNullOrEmpty(d.playerName) ? GameSession.DefaultPlayerName : d.playerName;
        GameSession.playerFemale = d.playerFemale;
        GameSession.playerLook = d.playerLook;
        return true;
    }

    // Most recently written slot, or -1 if there are no saves.
    public static int MostRecentSlot()
    {
        int best = -1;
        long bestTicks = long.MinValue;
        for (int slot = 0; slot <= ManualSlots; slot++)
        {
            SaveData d = Read(slot);
            if (d != null && d.savedTicks > bestTicks) { bestTicks = d.savedTicks; best = slot; }
        }
        return best;
    }

    // Short description for menus, e.g. "Ossuary  0:12:05".
    public static string Summary(int slot)
    {
        SaveData d = Read(slot);
        if (d == null) return "Empty";
        string where = string.IsNullOrEmpty(d.room) ? "Catacombs" : d.room;
        if (d.flags != null && d.flags.Contains("quest_complete")) where = "Quest complete";
        string who = string.IsNullOrEmpty(d.playerName) ? GameSession.DefaultPlayerName : d.playerName;
        return $"{who}  -  {where}  {FormatTime(d.playTime)}";
    }

    public static string FormatTime(float seconds)
    {
        int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
        return $"{s / 3600}:{(s / 60) % 60:00}:{s % 60:00}";
    }
}
