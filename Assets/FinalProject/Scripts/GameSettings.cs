using UnityEngine;

// Player settings, remembered between sessions (PlayerPrefs).
public static class GameSettings
{
    public static float musicVolume = 0.8f;
    public static float sfxVolume = 0.8f;
    public static int battleSpeed;      // 0 = Normal, 1 = Fast
    public static bool fullscreen = true;

    static bool loaded;

    public static float BattleTimeScale => battleSpeed == 1 ? 1.5f : 1f;
    public static string BattleSpeedName => battleSpeed == 1 ? "Fast" : "Normal";

    public static void Load()
    {
        if (loaded) return;
        loaded = true;
        musicVolume = PlayerPrefs.GetFloat("settings.musicVolume", 0.8f);
        sfxVolume = PlayerPrefs.GetFloat("settings.sfxVolume", 0.8f);
        battleSpeed = PlayerPrefs.GetInt("settings.battleSpeed", 0);
        fullscreen = PlayerPrefs.GetInt("settings.fullscreen", Screen.fullScreen ? 1 : 0) == 1;
    }

    public static void Save()
    {
        PlayerPrefs.SetFloat("settings.musicVolume", musicVolume);
        PlayerPrefs.SetFloat("settings.sfxVolume", sfxVolume);
        PlayerPrefs.SetInt("settings.battleSpeed", battleSpeed);
        PlayerPrefs.SetInt("settings.fullscreen", fullscreen ? 1 : 0);
        PlayerPrefs.Save();
    }
}
