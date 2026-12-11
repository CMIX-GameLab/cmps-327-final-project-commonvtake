using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Field menu: Resume, Party, Items, Save Game, Settings, Quit to Title.
// Opens with the Field Menu key (Settings > Keybinds, default M), Esc or gamepad Start.
// Esc / Cancel goes back one step; the Field Menu key or Start closes the whole menu.
public class PauseMenu : MonoBehaviour
{
    public string titleSceneName = "MainMenu";
    public ScreenFader fader;
    public PartyMenu partyMenu;
    public SettingsPanel settingsPanel;

    [Header("Pause window")]
    public GameObject pauseWindow;
    public MenuOption resumeOption;
    public MenuOption partyOption;
    public MenuOption itemsOption;
    public MenuOption saveOption;
    public MenuOption settingsOption;
    public MenuOption quitOption;
    public Text pauseInfo;
    [Tooltip("Help bar shown while any field menu is open.")]
    public GameObject infoWindow;

    [Header("Save window")]
    public GameObject saveWindow;
    public Text saveTitle;
    [Tooltip("Slot 1-3 in order.")]
    public MenuOption[] saveSlots;
    public MenuOption saveBackOption;

    [Header("Field controls bar (updated when keybinds change)")]
    public Text controlsHint;

    public bool IsOpen { get; private set; }
    int lastToggleFrame = -10; // one key press can never both open and close the menu

    void Awake()
    {
        if (fader == null) fader = FindFirstObjectByType<ScreenFader>();
        if (pauseWindow != null) pauseWindow.SetActive(false);
        if (saveWindow != null) saveWindow.SetActive(false);
        if (infoWindow != null) infoWindow.SetActive(false);
    }

    void OnEnable()
    {
        GameInput.Changed += RefreshHint;
        RefreshHint();
    }

    void OnDisable()
    {
        GameInput.Changed -= RefreshHint;
    }

    void RefreshHint()
    {
        if (controlsHint != null) controlsHint.text = GameInput.FieldHint();
    }

    bool hintGamepad;

    void Update()
    {
        // The controls bar shows controller buttons or keyboard keys, whichever was used last.
        if (GameInput.UsingGamepad != hintGamepad) { hintGamepad = GameInput.UsingGamepad; RefreshHint(); }

        if (Time.frameCount == lastToggleFrame) return;
        if (!IsOpen)
        {
            bool party = GameInput.PartyShortcutPressed(), items = GameInput.ItemsShortcutPressed();
            if (!GameInput.OpenMenuPressed() && !party && !items) return;
            if (DialogueBox.IsOpen) return;
            OverworldManager m = OverworldManager.Instance;
            if (m != null && (m.IsTransitioning || m.IsBusy)) return;
            if (party || items) OpenShortcut(items);
            else Open();
        }
        else if (GameInput.CloseMenuPressed())
        {
            if (settingsPanel != null && settingsPanel.IsListening) return; // picking a new key
            CloseAll();
        }
    }

    void Select(MenuOption option)
    {
        if (option == null || EventSystem.current == null) return;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(option.gameObject);
    }

    void Info(string text)
    {
        if (pauseInfo != null) pauseInfo.text = text;
    }

    public void Open()
    {
        IsOpen = true;
        lastToggleFrame = Time.frameCount;
        Time.timeScale = 0f;
        if (infoWindow != null) infoWindow.SetActive(true);
        GameAudio.Play(a => a.menuOpen);
        ShowPause(resumeOption);
    }

    // Controller Y / X: jump straight to the Party or Items screen; closing it returns to the field.
    void OpenShortcut(bool items)
    {
        if (partyMenu == null) { Open(); return; }
        IsOpen = true;
        lastToggleFrame = Time.frameCount;
        Time.timeScale = 0f;
        GameAudio.Play(a => a.menuOpen);
        if (pauseWindow != null) pauseWindow.SetActive(false);
        if (items) partyMenu.OpenItems(Close);
        else partyMenu.OpenParty(Close);
    }

    void ShowPause(MenuOption select)
    {
        pauseWindow.SetActive(true);
        saveWindow.SetActive(false);
        Setup(resumeOption, "Resume", Close, "Back to the field.");
        Setup(partyOption, "Party", OpenParty, "View your heroes' HP, MP, stats and skills.");
        Setup(itemsOption, "Items", OpenItems, "Use healing items outside of battle.");
        Setup(saveOption, "Save Game", ShowSave, "Save to one of three slots.");
        Setup(settingsOption, "Settings", OpenSettings, "Volume, battle speed, accessibility and controls.");
        Setup(quitOption, "Quit to Title", QuitToTitle, "Return to the title screen (unsaved progress is lost).");
        Select(select);
    }

    void Setup(MenuOption option, string label, System.Action click, string info)
    {
        if (option == null) return;
        option.Setup(label, "", true, click, () => Info(info));
        option.SetExtras(Close);
    }

    void OpenParty()
    {
        if (partyMenu == null) return;
        pauseWindow.SetActive(false);
        partyMenu.OpenParty(() => ShowPause(partyOption));
    }

    void OpenItems()
    {
        if (partyMenu == null) return;
        pauseWindow.SetActive(false);
        partyMenu.OpenItems(() => ShowPause(itemsOption));
    }

    void OpenSettings()
    {
        if (settingsPanel == null) return;
        pauseWindow.SetActive(false);
        settingsPanel.Open(() => ShowPause(settingsOption));
    }

    void ShowSave()
    {
        pauseWindow.SetActive(false);
        saveWindow.SetActive(true);
        if (saveTitle != null) saveTitle.text = "Save to which slot?";
        RefreshSlots();
        saveBackOption.Setup("Back", "", true, () => ShowPause(saveOption), null);
        saveBackOption.SetExtras(() => ShowPause(saveOption));
        Select(saveSlots.Length > 0 ? saveSlots[0] : saveBackOption);
    }

    void RefreshSlots()
    {
        for (int i = 0; i < saveSlots.Length; i++)
        {
            int slot = i + 1;
            saveSlots[i].Setup(SaveSystem.SlotName(slot), SaveSystem.Summary(slot), true, () => SaveTo(slot), null);
            saveSlots[i].SetExtras(() => ShowPause(saveOption));
        }
    }

    void SaveTo(int slot)
    {
        OverworldManager m = OverworldManager.Instance;
        if (m != null) m.RememberPlayer();
        SaveSystem.Write(slot);
        GameAudio.Play(a => a.save);
        RefreshSlots();
        if (saveTitle != null) saveTitle.text = $"Saved to {SaveSystem.SlotName(slot)}!";
        Select(saveSlots[slot - 1]);
    }

    // Closes Party / Items / Settings too.
    public void CloseAll()
    {
        if (partyMenu != null) partyMenu.ForceClose();
        if (settingsPanel != null) settingsPanel.ForceClose();
        Close();
    }

    public void Close()
    {
        if (!IsOpen || Time.frameCount == lastToggleFrame) return; // same key press that opened it
        lastToggleFrame = Time.frameCount;
        IsOpen = false;
        PlayerController.BlockInput();
        GameAudio.Play(a => a.menuClose);
        pauseWindow.SetActive(false);
        saveWindow.SetActive(false);
        if (infoWindow != null) infoWindow.SetActive(false);
        Time.timeScale = 1f;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    void QuitToTitle()
    {
        Time.timeScale = 1f;
        IsOpen = false;
        GameAudio.StopMusic();
        if (fader != null) fader.LoadScene(titleSceneName);
        else UnityEngine.SceneManagement.SceneManager.LoadScene(titleSceneName);
    }
}
