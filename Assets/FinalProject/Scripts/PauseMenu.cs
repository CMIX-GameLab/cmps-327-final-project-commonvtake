using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Field pause menu (Esc / gamepad Start): Resume, Save Game (3 slots), Quit to Title.
public class PauseMenu : MonoBehaviour
{
    public string titleSceneName = "MainMenu";
    public ScreenFader fader;

    [Header("Pause window")]
    public GameObject pauseWindow;
    public MenuOption resumeOption;
    public MenuOption saveOption;
    public MenuOption quitOption;

    [Header("Save window")]
    public GameObject saveWindow;
    public Text saveTitle;
    [Tooltip("Slot 1-3 in order.")]
    public MenuOption[] saveSlots;
    public MenuOption saveBackOption;

    public bool IsOpen { get; private set; }
    int openedFrame = -1;

    void Awake()
    {
        if (fader == null) fader = FindFirstObjectByType<ScreenFader>();
        if (pauseWindow != null) pauseWindow.SetActive(false);
        if (saveWindow != null) saveWindow.SetActive(false);
    }

    void Update()
    {
        if (IsOpen || !PausePressed()) return;
        OverworldManager m = OverworldManager.Instance;
        if (m != null && m.IsTransitioning) return;
        Open();
    }

    static bool PausePressed()
    {
#if ENABLE_INPUT_SYSTEM
        var k = UnityEngine.InputSystem.Keyboard.current;
        var g = UnityEngine.InputSystem.Gamepad.current;
        return (k != null && (k.escapeKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame)) ||
               (g != null && g.startButton.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab);
#endif
    }

    void Select(MenuOption option)
    {
        if (option == null || EventSystem.current == null) return;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(option.gameObject);
    }

    public void Open()
    {
        IsOpen = true;
        openedFrame = Time.frameCount;
        Time.timeScale = 0f;
        GameAudio.Play(a => a.menuConfirm);
        ShowPause();
    }

    void ShowPause()
    {
        pauseWindow.SetActive(true);
        saveWindow.SetActive(false);
        resumeOption.Setup("Resume", "", true, Close, null);
        resumeOption.SetExtras(Close);
        saveOption.Setup("Save Game", "", true, ShowSave, null);
        saveOption.SetExtras(Close);
        quitOption.Setup("Quit to Title", "", true, QuitToTitle, null);
        quitOption.SetExtras(Close);
        Select(resumeOption);
    }

    void ShowSave()
    {
        pauseWindow.SetActive(false);
        saveWindow.SetActive(true);
        if (saveTitle != null) saveTitle.text = "Save to which slot?";
        RefreshSlots();
        saveBackOption.Setup("Back", "", true, ShowPause, null);
        saveBackOption.SetExtras(ShowPause);
        Select(saveSlots.Length > 0 ? saveSlots[0] : saveBackOption);
    }

    void RefreshSlots()
    {
        for (int i = 0; i < saveSlots.Length; i++)
        {
            int slot = i + 1;
            saveSlots[i].Setup(SaveSystem.SlotName(slot), SaveSystem.Summary(slot), true, () => SaveTo(slot), null);
            saveSlots[i].SetExtras(ShowPause);
        }
    }

    void SaveTo(int slot)
    {
        OverworldManager m = OverworldManager.Instance;
        if (m != null && m.player != null) GameSession.playerPosition = m.player.transform.position;
        SaveSystem.Write(slot);
        RefreshSlots();
        if (saveTitle != null) saveTitle.text = $"Saved to {SaveSystem.SlotName(slot)}!";
        Select(saveSlots[slot - 1]);
    }

    public void Close()
    {
        if (Time.frameCount == openedFrame) return; // same Esc press that opened it
        IsOpen = false;
        pauseWindow.SetActive(false);
        saveWindow.SetActive(false);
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
