using UnityEngine;

// Player settings, remembered between sessions (PlayerPrefs).
public static class GameSettings
{
    // Audio / gameplay
    public static float musicVolume = 0.8f;
    public static float sfxVolume = 0.8f;
    public static int battleSpeed;      // 0 = Normal, 1 = Fast
    public static bool fullscreen = true;

    // Accessibility
    public static bool screenShake = true;
    public static bool flashingEffects = true;
    public static bool colorblindMode;
    public static bool highContrast;
    public static bool largeText;

    // Raised whenever a setting changes (UI re-applies contrast / text size).
    public static event System.Action Changed;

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
        screenShake = PlayerPrefs.GetInt("settings.screenShake", 1) == 1;
        flashingEffects = PlayerPrefs.GetInt("settings.flashing", 1) == 1;
        colorblindMode = PlayerPrefs.GetInt("settings.colorblind", 0) == 1;
        highContrast = PlayerPrefs.GetInt("settings.highContrast", 0) == 1;
        largeText = PlayerPrefs.GetInt("settings.largeText", 0) == 1;
    }

    public static void Save()
    {
        PlayerPrefs.SetFloat("settings.musicVolume", musicVolume);
        PlayerPrefs.SetFloat("settings.sfxVolume", sfxVolume);
        PlayerPrefs.SetInt("settings.battleSpeed", battleSpeed);
        PlayerPrefs.SetInt("settings.fullscreen", fullscreen ? 1 : 0);
        PlayerPrefs.SetInt("settings.screenShake", screenShake ? 1 : 0);
        PlayerPrefs.SetInt("settings.flashing", flashingEffects ? 1 : 0);
        PlayerPrefs.SetInt("settings.colorblind", colorblindMode ? 1 : 0);
        PlayerPrefs.SetInt("settings.highContrast", highContrast ? 1 : 0);
        PlayerPrefs.SetInt("settings.largeText", largeText ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void NotifyChanged()
    {
        if (Changed != null) Changed();
    }
}
