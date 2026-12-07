using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

// Settings window shared by the title screen and the field menu, split into tabs:
//   General       - music, sound effects, battle speed, fullscreen
//   Accessibility - screen shake, flashing, colorblind, high contrast, large text
//   Keybinds      - rebind the keyboard keys
//   Controls      - every button for keyboard / mouse and gamepad
// Switch tabs with Q / E (gamepad LB / RB), or highlight a tab at the top.
public class SettingsPanel : MonoBehaviour
{
    public GameObject settingsWindow;

    [Header("Tabs (same order as the pages)")]
    public MenuOption[] tabs;
    [Tooltip("Highlight image behind each tab, shown on the active one.")]
    public Image[] tabHighlights;
    public GameObject[] pages;
    public Color activeTabColor = new Color(0.36f, 0.83f, 0.9f, 0.3f);

    [Header("General")]
    public MenuOption musicOption;
    public MenuOption sfxOption;
    public MenuOption speedOption;
    public MenuOption fullscreenOption;

    [Header("Accessibility")]
    public MenuOption shakeOption;
    public MenuOption flashingOption;
    public MenuOption colorblindOption;
    public MenuOption contrastOption;
    public MenuOption largeTextOption;

    [Header("Keybinds (one option per GameAction, in order)")]
    public MenuOption[] bindOptions;
    public MenuOption resetBindsOption;

    [Header("Controls (keyboard column texts, filled in from the keybinds)")]
    public Text[] controlsKeyboardTexts;

    [Header("Shared")]
    public MenuOption backOption;
    [Tooltip("Text that describes the highlighted setting.")]
    public Text infoText;

    static readonly string[] TabNames = { "General", "Accessibility", "Keybinds", "Controls" };

    System.Action onClose;
    int currentTab;
    int listening = -1;   // GameAction being rebound, or -1
    int listenPhase;      // 0 = wait for keys up, 1 = wait for a key, 2 = wait for release

    public bool IsOpen => settingsWindow != null && settingsWindow.activeSelf;
    public bool IsListening => listening >= 0;

    void Awake()
    {
        GameSettings.Load();
        if (settingsWindow != null) settingsWindow.SetActive(false);
    }

    void Info(string text)
    {
        if (infoText != null) infoText.text = text;
    }

    static void Select(MenuOption option)
    {
        if (option == null || EventSystem.current == null) return;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(option.gameObject);
    }

    static string OnOff(bool v) => v ? "On" : "Off";
    static string Percent(float v) => Mathf.RoundToInt(v * 100f) + "%";

    // ================= Open / close =================

    public void Open(System.Action closeAction)
    {
        onClose = closeAction;
        settingsWindow.SetActive(true);
        settingsWindow.transform.SetAsLastSibling();
        GameAudio.Play(a => a.menuOpen);

        for (int i = 0; i < tabs.Length; i++)
        {
            int tab = i;
            tabs[i].Setup(TabNames[Mathf.Min(i, TabNames.Length - 1)], "", true, () => EnterTab(tab),
                () => { ShowTab(tab); Info("Q / E (or LB / RB) switch tabs. Press Enter or Down to choose a setting."); });
            tabs[i].SetExtras(Close);
        }

        SetupGeneral();
        SetupAccessibility();
        SetupKeybinds();
        RefreshControls();

        backOption.Setup("Back", "", true, Close, () => Info("Save settings and go back."));
        backOption.SetExtras(Close);

        ShowTab(0);
        Select(musicOption);
    }

    public void Close()
    {
        if (!IsOpen) return;
        StopListening();
        GameSettings.Save();
        GameSettings.NotifyChanged();
        GameAudio.Play(a => a.menuClose);
        settingsWindow.SetActive(false);
        System.Action cb = onClose;
        onClose = null;
        if (cb != null) cb();
    }

    // Hides the window without calling back (the whole menu is closing).
    public void ForceClose()
    {
        if (!IsOpen) return;
        StopListening();
        GameSettings.Save();
        GameSettings.NotifyChanged();
        settingsWindow.SetActive(false);
        onClose = null;
    }

    // ================= Tabs =================

    void ShowTab(int tab)
    {
        currentTab = tab;
        for (int i = 0; i < pages.Length; i++)
            if (pages[i] != null) pages[i].SetActive(i == tab);
        for (int i = 0; i < tabHighlights.Length; i++)
            if (tabHighlights[i] != null) tabHighlights[i].color = i == tab ? activeTabColor : new Color(1f, 1f, 1f, 0f);
        if (tab == 3) RefreshControls();
    }

    // Moves the cursor from a tab into its page.
    void EnterTab(int tab)
    {
        ShowTab(tab);
        switch (tab)
        {
            case 0: Select(musicOption); break;
            case 1: Select(shakeOption); break;
            case 2: Select(bindOptions.Length > 0 ? bindOptions[0] : backOption); break;
            default: Select(backOption); Info("Controls for keyboard / mouse and gamepad."); break;
        }
    }

    void Update()
    {
        if (listening >= 0) { UpdateListening(); return; }
        if (!IsOpen) return;

        int dir = 0;
#if ENABLE_INPUT_SYSTEM
        Keyboard k = Keyboard.current;
        Gamepad g = Gamepad.current;
        if (k != null && k.qKey.wasPressedThisFrame) dir = -1;
        if (k != null && k.eKey.wasPressedThisFrame) dir = 1;
        if (g != null && g.leftShoulder.wasPressedThisFrame) dir = -1;
        if (g != null && g.rightShoulder.wasPressedThisFrame) dir = 1;
#else
        if (Input.GetKeyDown(KeyCode.Q)) dir = -1;
        if (Input.GetKeyDown(KeyCode.E)) dir = 1;
#endif
        if (dir != 0 && tabs.Length > 0)
        {
            int t = (currentTab + dir + tabs.Length) % tabs.Length;
            ShowTab(t);
            Select(tabs[t]);
        }
    }

    // ================= General / Accessibility =================

    void Row(MenuOption option, string label, string value, System.Action<int> adjust, string info)
    {
        option.Setup(label, value, true, () => adjust(1), () => Info(info));
        option.SetExtras(Close, adjust);
    }

    // 10% steps; going up past 100% wraps to 0% so clicking cycles.
    static float Step(float value, int dir)
    {
        int v = Mathf.RoundToInt(value * 10f) + (dir > 0 ? 1 : -1);
        if (v > 10) v = 0;
        return Mathf.Clamp(v, 0, 10) / 10f;
    }

    void SetupGeneral()
    {
        Row(musicOption, "Music Volume", Percent(GameSettings.musicVolume), d => { GameSettings.musicVolume = Step(GameSettings.musicVolume, d); GameAudio.RefreshVolume(); musicOption.SetRightText(Percent(GameSettings.musicVolume)); },
            "Left / Right or click to change the music volume.");
        Row(sfxOption, "Sound Effects", Percent(GameSettings.sfxVolume), d => { GameSettings.sfxVolume = Step(GameSettings.sfxVolume, d); sfxOption.SetRightText(Percent(GameSettings.sfxVolume)); },
            "Left / Right or click to change the sound effect volume.");
        Row(speedOption, "Battle Speed", GameSettings.BattleSpeedName, d => { GameSettings.battleSpeed = 1 - GameSettings.battleSpeed; speedOption.SetRightText(GameSettings.BattleSpeedName); },
            "Fast speeds up battle animations and turns.");
        Row(fullscreenOption, "Fullscreen", OnOff(GameSettings.fullscreen), d => { GameSettings.fullscreen = !GameSettings.fullscreen; Screen.fullScreen = GameSettings.fullscreen; fullscreenOption.SetRightText(OnOff(GameSettings.fullscreen)); },
            "Fullscreen applies in the built game (not in the editor).");
    }

    void SetupAccessibility()
    {
        Row(shakeOption, "Screen Shake", OnOff(GameSettings.screenShake), d => { GameSettings.screenShake = !GameSettings.screenShake; shakeOption.SetRightText(OnOff(GameSettings.screenShake)); },
            "Turn off camera shake on critical hits.");
        Row(flashingOption, "Flashing Effects", OnOff(GameSettings.flashingEffects), d => { GameSettings.flashingEffects = !GameSettings.flashingEffects; flashingOption.SetRightText(OnOff(GameSettings.flashingEffects)); },
            "Turn off the white screen flashes when a battle starts.");
        Row(colorblindOption, "Colorblind Mode", OnOff(GameSettings.colorblindMode), d => { GameSettings.colorblindMode = !GameSettings.colorblindMode; colorblindOption.SetRightText(OnOff(GameSettings.colorblindMode)); GameSettings.NotifyChanged(); },
            "Blue / orange for healing, damage and MP instead of green / red.");
        Row(contrastOption, "High Contrast", OnOff(GameSettings.highContrast), d => { GameSettings.highContrast = !GameSettings.highContrast; contrastOption.SetRightText(OnOff(GameSettings.highContrast)); GameSettings.NotifyChanged(); },
            "Black windows with bright borders for easier reading.");
        Row(largeTextOption, "Large Text", OnOff(GameSettings.largeText), d => { GameSettings.largeText = !GameSettings.largeText; largeTextOption.SetRightText(OnOff(GameSettings.largeText)); GameSettings.NotifyChanged(); },
            "Makes all menus and text bigger.");
    }

    // ================= Keybinds =================

    void SetupKeybinds()
    {
        for (int i = 0; i < bindOptions.Length; i++)
        {
            if (i >= GameInput.Count) { bindOptions[i].Hide(); continue; }
            int index = i;
            string label = GameInput.ActionNames[i];
            bindOptions[i].Setup(label, GameInput.KeyName((GameAction)i), true, () => StartListening(index),
                () => Info($"Enter / click, then press a new key for {label}. Arrow keys, Enter and Esc always work too."));
            bindOptions[i].SetExtras(Close);
        }
        resetBindsOption.Setup("Reset to Defaults", "", true, () =>
        {
            GameInput.ResetDefaults();
            RefreshBinds();
            RefreshControls();
            Info("Keybinds reset: W A S D move, Space confirm, Backspace cancel, M menu, Tab quest log, Left Shift sprint.");
        }, () => Info("Put every key back to the default."));
        resetBindsOption.SetExtras(Close);
    }

    void RefreshBinds()
    {
        for (int i = 0; i < bindOptions.Length && i < GameInput.Count; i++)
            bindOptions[i].SetRightText(GameInput.KeyName((GameAction)i));
    }

    void StartListening(int index)
    {
#if ENABLE_INPUT_SYSTEM
        RefreshBinds();
        listening = index;
        listenPhase = 0;
        bindOptions[index].SetRightText("Press a key...");
        Info($"Press a key for {GameInput.ActionNames[index]}  (Esc = keep the current key)");
        // Stop the menu from reacting to the key being bound.
        if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = false;
#else
        Info("Rebinding needs the Input System package.");
#endif
    }

    void StopListening()
    {
        if (listening < 0) return;
        listening = -1;
        if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = true;
        RefreshBinds();
        RefreshControls();
    }

    void UpdateListening()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard k = Keyboard.current;
        if (k == null) { StopListening(); return; }
        if (listenPhase == 0)
        {
            if (!k.anyKey.isPressed) listenPhase = 1; // the Enter / click that started this is released
            return;
        }
        if (listenPhase == 1)
        {
            foreach (KeyControl key in k.allKeys)
            {
                if (key == null || !key.wasPressedThisFrame) continue;
                int index = listening;
                if (key.keyCode == Key.Escape)
                {
                    Info("Kept the current key.");
                    GameAudio.Play(a => a.menuCancel);
                }
                else
                {
                    GameInput.SetKey((GameAction)index, key.keyCode);
                    Info($"{GameInput.ActionNames[index]} is now {GameInput.KeyName((GameAction)index)}.");
                    GameAudio.Play(a => a.menuConfirm);
                }
                listenPhase = 2;
                break;
            }
            return;
        }
        if (!k.anyKey.isPressed) StopListening(); // wait for release so the key doesn't also press a menu option
#else
        StopListening();
#endif
    }

    // ================= Controls =================

    void RefreshControls()
    {
        if (controlsKeyboardTexts == null) return;
        string move = GameInput.MoveKeysName();
        string confirm = GameInput.KeyName(GameAction.Confirm);
        string cancel = GameInput.KeyName(GameAction.Cancel);
        string menu = GameInput.KeyName(GameAction.Menu);
        string quest = GameInput.KeyName(GameAction.Quest);
        string sprint = GameInput.KeyName(GameAction.Sprint);
        string left = GameInput.KeyName(GameAction.MoveLeft);
        string right = GameInput.KeyName(GameAction.MoveRight);
        string[] rows =
        {
            $"{move} / Arrows",
            $"{confirm} / Enter / Click",
            $"{cancel} / Esc",
            $"{menu} / Esc",
            quest,
            $"Hold {sprint}",
            $"{left} / {right} / Arrows",
            "Q / E",
            $"Move + {confirm} / Click",
        };
        for (int i = 0; i < controlsKeyboardTexts.Length && i < rows.Length; i++)
            if (controlsKeyboardTexts[i] != null) controlsKeyboardTexts[i].text = rows[i];
    }
}
