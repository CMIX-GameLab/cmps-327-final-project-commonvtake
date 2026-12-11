using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Title screen: New Game, Continue, Load Game, Settings, Quit.
public class MainMenu : MonoBehaviour
{
    [Header("Scenes")]
    [Tooltip("Scene for Continue / Load.")]
    public string gameSceneName = "Catacombs";
    [Tooltip("Scene for New Game (the intro cutscene).")]
    public string newGameSceneName = "Intro";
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

    [Header("New Game character creation (name + look)")]
    public CharacterCreator creator;

    [Header("Settings (shared panel with accessibility options)")]
    public SettingsPanel settingsPanel;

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
        settingsOption.Setup("Settings", "", true, ShowSettings, () => Info("Volume, battle speed, accessibility and controls."));
        quitOption.Setup("Quit", "", true, Quit, () => Info("Close the game."));

        Select(hasSave ? continueOption : newGameOption);
    }

    void NewGame()
    {
        if (busy) return;
        if (creator != null)
        {
            Show(null);
            creator.Open(BeginNewGame, ShowMain);
            return;
        }
        BeginNewGame(GameSession.DefaultPlayerName, false, 0);
    }

    void BeginNewGame(string heroName, bool female, int look)
    {
        if (busy) return;
        busy = true;
        GameSession.ResetAll();
        GameSession.playerName = heroName;
        GameSession.playerFemale = female;
        GameSession.playerLook = look;
        GameAudio.StopMusic();
        if (fader != null) fader.LoadScene(newGameSceneName);
        else UnityEngine.SceneManagement.SceneManager.LoadScene(newGameSceneName);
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
        if (settingsPanel == null) return;
        Show(null);
        settingsPanel.Open(ShowMain);
    }
}
