using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Title screen: New Game, Continue, Load Game, Settings, Quit.
public class MainMenu : MonoBehaviour
{
    [Header("Scenes")]
    public string gameSceneName = "Overworld";
    public ScreenFader fader;

    [Header("Main window")]
    public GameObject mainWindow;
    public MenuOption newGameOption;
    public MenuOption continueOption;
    public MenuOption loadOption;
    public MenuOption settingsOption;
    public MenuOption quitOption;

    [Header("Load window")]
    public GameObject loadWindow;
    [Tooltip("Slot 0 = Autosave, then Slot 1-3.")]
    public MenuOption[] loadSlots;
    public MenuOption loadBackOption;

    [Header("Settings window")]
    public GameObject settingsWindow;
    public MenuOption musicOption;
    public MenuOption sfxOption;
    public MenuOption speedOption;
    public MenuOption fullscreenOption;
    public MenuOption settingsBackOption;

    [Header("Info bar")]
    public Text infoText;

    [Header("Backdrop camera drift")]
    public Transform driftCamera;
    public float driftAmount = 0.8f;
    public float driftSpeed = 0.12f;

    Vector3 cameraHome;
    bool busy;

    void Start()
    {
        Time.timeScale = 1f;
        GameSettings.Load();
        if (fader == null) fader = FindFirstObjectByType<ScreenFader>();
        if (driftCamera != null) cameraHome = driftCamera.position;
        ShowMain();
    }

    void Update()
    {
        if (driftCamera != null)
            driftCamera.position = cameraHome + new Vector3(Mathf.Sin(Time.unscaledTime * driftSpeed * Mathf.PI * 2f) * driftAmount, 0f, 0f);
    }

    void Info(string text)
    {
        if (infoText != null) infoText.text = text;
    }

    void Select(MenuOption option)
    {
        if (option == null || EventSystem.current == null) return;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(option.gameObject);
    }

    void Show(GameObject window)
    {
        if (mainWindow != null) mainWindow.SetActive(window == mainWindow);
        if (loadWindow != null) loadWindow.SetActive(window == loadWindow);
        if (settingsWindow != null) settingsWindow.SetActive(window == settingsWindow);
    }

    // ---------- Main ----------

    void ShowMain()
    {
        Show(mainWindow);
        int recent = SaveSystem.MostRecentSlot();
        bool hasSave = recent >= 0;

        newGameOption.Setup("New Game", "", true, NewGame, () => Info("Begin a new adventure."));
        continueOption.Setup("Continue", "", hasSave, Continue,
            () => Info(hasSave ? $"Resume your latest save ({SaveSystem.SlotName(recent)}: {SaveSystem.Summary(recent)})." : "No save data yet."));
        loadOption.Setup("Load Game", "", hasSave, ShowLoad, () => Info(hasSave ? "Choose a save to load." : "No save data yet."));
        settingsOption.Setup("Settings", "", true, ShowSettings, () => Info("Volume, battle speed and display."));
        quitOption.Setup("Quit", "", true, Quit, () => Info("Close the game."));

        Select(hasSave ? continueOption : newGameOption);
    }

    void NewGame()
    {
        if (busy) return;
        busy = true;
        GameSession.ResetAll();
        GameAudio.StopMusic();
        if (fader != null) fader.LoadScene(gameSceneName);
        else UnityEngine.SceneManagement.SceneManager.LoadScene(gameSceneName);
    }

    void Continue()
    {
        int slot = SaveSystem.MostRecentSlot();
        if (slot >= 0) LoadSlot(slot);
    }

    void LoadSlot(int slot)
    {
        if (busy || !SaveSystem.Apply(slot)) return;
        busy = true;
        GameAudio.StopMusic();
        if (fader != null) fader.LoadScene(gameSceneName);
        else UnityEngine.SceneManagement.SceneManager.LoadScene(gameSceneName);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------- Load ----------

    void ShowLoad()
    {
        Show(loadWindow);
        MenuOption first = null;
        for (int i = 0; i < loadSlots.Length; i++)
        {
            int slot = i;
            bool exists = SaveSystem.Exists(slot);
            loadSlots[i].Setup(SaveSystem.SlotName(slot), SaveSystem.Summary(slot), exists, () => LoadSlot(slot),
                () => Info(exists ? $"Load {SaveSystem.SlotName(slot)}." : "This slot is empty."));
            loadSlots[i].SetExtras(ShowMain);
            if (first == null && exists) first = loadSlots[i];
        }
        loadBackOption.Setup("Back", "", true, ShowMain, () => Info("Return to the title menu."));
        loadBackOption.SetExtras(ShowMain);
        Select(first != null ? first : loadBackOption);
    }

    // ---------- Settings ----------

    void ShowSettings()
    {
        Show(settingsWindow);
        musicOption.Setup("Music Volume", Percent(GameSettings.musicVolume), true, () => AdjustMusic(1),
            () => Info("Left / Right or click to change."));
        musicOption.SetExtras(CloseSettings, AdjustMusic);
        sfxOption.Setup("Sound Effects", Percent(GameSettings.sfxVolume), true, () => AdjustSfx(1),
            () => Info("Left / Right or click to change."));
        sfxOption.SetExtras(CloseSettings, AdjustSfx);
        speedOption.Setup("Battle Speed", GameSettings.BattleSpeedName, true, () => AdjustSpeed(1),
            () => Info("Fast speeds up battle animations and turns."));
        speedOption.SetExtras(CloseSettings, AdjustSpeed);
        fullscreenOption.Setup("Fullscreen", GameSettings.fullscreen ? "On" : "Off", true, () => AdjustFullscreen(1),
            () => Info("Fullscreen applies in the built game (not in the editor)."));
        fullscreenOption.SetExtras(CloseSettings, AdjustFullscreen);
        settingsBackOption.Setup("Back", "", true, CloseSettings, () => Info("Save settings and return."));
        settingsBackOption.SetExtras(CloseSettings);
        Select(musicOption);
    }

    static string Percent(float v) => Mathf.RoundToInt(v * 100f) + "%";

    void AdjustMusic(int dir)
    {
        GameSettings.musicVolume = Step(GameSettings.musicVolume, dir);
        musicOption.SetRightText(Percent(GameSettings.musicVolume));
        GameAudio.RefreshVolume();
    }

    void AdjustSfx(int dir)
    {
        GameSettings.sfxVolume = Step(GameSettings.sfxVolume, dir);
        sfxOption.SetRightText(Percent(GameSettings.sfxVolume));
    }

    void AdjustSpeed(int dir)
    {
        GameSettings.battleSpeed = GameSettings.battleSpeed == 0 ? 1 : 0;
        speedOption.SetRightText(GameSettings.BattleSpeedName);
    }

    void AdjustFullscreen(int dir)
    {
        GameSettings.fullscreen = !GameSettings.fullscreen;
        Screen.fullScreen = GameSettings.fullscreen;
        fullscreenOption.SetRightText(GameSettings.fullscreen ? "On" : "Off");
    }

    // 10% steps. Going up past 100% wraps to 0% (so clicking cycles); going down stops at 0%.
    static float Step(float value, int dir)
    {
        int v = Mathf.RoundToInt(value * 10f) + (dir > 0 ? 1 : -1);
        if (v > 10) v = 0;
        return Mathf.Clamp(v, 0, 10) / 10f;
    }

    void CloseSettings()
    {
        GameSettings.Save();
        ShowMain();
    }
}
