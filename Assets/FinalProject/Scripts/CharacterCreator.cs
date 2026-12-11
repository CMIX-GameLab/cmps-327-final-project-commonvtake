using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// New Game character creation: type a name and pick body type A (male) or B (female).
// With a keyboard the name is typed into a text box; with a controller an on-screen
// keyboard opens (D-pad / stick to move, A to type, B to delete, Start to finish).
// Opened by MainMenu; calls back with the result when the player picks Begin.
public class CharacterCreator : MonoBehaviour
{
    public GameObject window;
    public MenuOption nameOption;
    public MenuOption lookOption;
    [Tooltip("Picks the model (sprite set) within the chosen body type.")]
    public MenuOption modelOption;
    public MenuOption beginOption;
    public MenuOption backOption;
    [Tooltip("Text box shown over the Name row while typing.")]
    public InputField nameField;
    [Tooltip("Animated preview of the chosen look.")]
    public HeroLook preview;
    public Text infoText;

    [Header("On-screen keyboard (controller)")]
    public GameObject keyboardWindow;
    [Tooltip("Shows the name being typed.")]
    public Text keyboardName;
    [Tooltip("Letter keys, in order: their labels are set from the letters below.")]
    public MenuOption[] letterKeys;
    public Image[] letterHighlights;
    public MenuOption shiftKey, spaceKey, deleteKey, doneKey;
    public Image[] specialHighlights;
    public string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ-'";
    [Tooltip("Hidden while the on-screen keyboard is open (the keys show their own highlight).")]
    public MenuCursor menuCursor;

    [Header("Rules")]
    public int maxLength = 12;
    public string defaultName = "Will";

    System.Action<string, bool, int> onBegin;
    System.Action onBack;
    string heroName;
    bool female;
    int look;
    bool editing;
    bool keyboardOpen;
    bool upper = true;
    string typed = "";
    int editEndFrame = -10;
    int editStartFrame = int.MaxValue - 10;

    void Awake()
    {
        if (window != null) window.SetActive(false);
        if (keyboardWindow != null) keyboardWindow.SetActive(false);
        if (nameField != null)
        {
            nameField.characterLimit = maxLength;
            nameField.lineType = InputField.LineType.SingleLine;
            nameField.onEndEdit.AddListener(EndEdit);
            nameField.gameObject.SetActive(false);
        }
    }

    public bool IsOpen => window != null && window.activeSelf;

    public void Open(System.Action<string, bool, int> begin, System.Action back)
    {
        onBegin = begin;
        onBack = back;
        heroName = string.IsNullOrEmpty(heroName) ? defaultName : heroName;
        if (IsTypeB(look) != female) look = FirstLook(female);
        window.SetActive(true);
        window.transform.SetAsLastSibling();
        GameAudio.Play(a => a.menuOpen);
        Refresh();
        Select(nameOption);
    }

    void Refresh()
    {
        nameOption.Setup("Name", heroName, true, StartEdit, () => Info("Press Confirm (or click) to enter a name."));
        nameOption.SetExtras(Back);
        lookOption.Setup("Body Type", female ? "<  Type B  >" : "<  Type A  >", true, ToggleLook,
            () => Info(female ? "Type B: feminine.  Left / Right to change." : "Type A: masculine.  Left / Right to change."));
        lookOption.SetExtras(Back, d => ToggleLook());
        if (modelOption != null)
        {
            modelOption.Setup("Model", $"<  {LookName(look)}  >", true, () => CycleModel(1),
                () => Info($"Model {ModelNumber()} of {ModelCount()} for this body type.  Left / Right to change."));
            modelOption.SetExtras(Back, CycleModel);
        }
        beginOption.Setup("Begin Adventure", "", true, Begin, () => Info($"Begin the adventure as {heroName}."));
        beginOption.SetExtras(Back);
        backOption.Setup("Back", "", true, Back, () => Info("Return to the title menu."));
        backOption.SetExtras(Back);
        if (preview != null) preview.SetLook(look);
    }

    void ToggleLook()
    {
        female = !female;
        look = FirstLook(female);
        GameAudio.Play(a => a.menuMove);
        Refresh();
    }

    // ---------- Models (from the preview's HeroLook list) ----------

    int LookCount => preview != null ? preview.looks.Count : 0;
    bool IsTypeB(int i) => preview != null && i >= 0 && i < preview.looks.Count && preview.looks[i].typeB;
    string LookName(int i) => preview != null && i >= 0 && i < preview.looks.Count ? preview.looks[i].name : "Default";

    int FirstLook(bool typeB)
    {
        for (int i = 0; i < LookCount; i++) if (IsTypeB(i) == typeB) return i;
        return 0;
    }

    int ModelCount()
    {
        int n = 0;
        for (int i = 0; i < LookCount; i++) if (IsTypeB(i) == female) n++;
        return Mathf.Max(1, n);
    }

    int ModelNumber()
    {
        int n = 0;
        for (int i = 0; i <= look && i < LookCount; i++) if (IsTypeB(i) == female) n++;
        return Mathf.Max(1, n);
    }

    void CycleModel(int dir)
    {
        int count = LookCount;
        if (count == 0) return;
        int i = look;
        for (int step = 0; step < count; step++)
        {
            i = (i + (dir < 0 ? -1 : 1) + count) % count;
            if (IsTypeB(i) == female) break;
        }
        look = i;
        Refresh();
    }

    // ---------- Name typing ----------

    void StartEdit()
    {
        if (editing || keyboardOpen || Time.frameCount <= editEndFrame + 1) return;
        if (GameInput.UsingGamepad || nameField == null) { OpenKeyboard(); return; }
        editing = true;
        EventSystem es = EventSystem.current;
        if (es != null) es.sendNavigationEvents = false; // WASD / Space type letters instead of moving the cursor
        nameField.gameObject.SetActive(true);
        nameField.text = heroName;
        nameOption.SetRightText("");
        Info("Type a name and press Enter.");
        StartCoroutine(FocusField());
    }

    IEnumerator FocusField()
    {
        yield return null; // skip the frame of the Confirm press so the text box doesn't receive it
        editStartFrame = Time.frameCount;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(nameField.gameObject);
        nameField.ActivateInputField();
        nameField.MoveTextEnd(false);
    }

    void EndEdit(string text)
    {
        if (!editing) return;
        if (Time.frameCount <= editStartFrame + 1) { nameField.ActivateInputField(); return; } // stray key from opening the box
        editing = false;
        editEndFrame = Time.frameCount;
        string clean = Clean(text);
        if (!string.IsNullOrEmpty(clean)) heroName = clean;
        nameField.gameObject.SetActive(false);
        GameAudio.Play(a => a.menuConfirm);
        StartCoroutine(RestoreNavigation());
    }

    IEnumerator RestoreNavigation()
    {
        yield return null; // let the Enter press finish so it doesn't also press the Name row
        if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = true;
        Refresh();
        Select(nameOption);
    }

    string Clean(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (char c in text.Trim())
            if (char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '\'') sb.Append(c);
        string s = sb.ToString().Trim();
        return s.Length > maxLength ? s.Substring(0, maxLength) : s;
    }

    // ---------- On-screen keyboard (controller) ----------

    void OpenKeyboard()
    {
        if (keyboardWindow == null) return;
        keyboardOpen = true;
        typed = heroName ?? "";
        upper = typed.Length == 0;
        keyboardWindow.SetActive(true);
        keyboardWindow.transform.SetAsLastSibling();
        if (menuCursor != null) { menuCursor.enabled = false; if (menuCursor.cursor != null) menuCursor.cursor.gameObject.SetActive(false); }
        SetupKeys();
        Info("A: type   B: delete   Start: done");
        StartCoroutine(SelectNextFrame(letterKeys.Length > 0 ? letterKeys[0] : doneKey));
    }

    IEnumerator SelectNextFrame(MenuOption option)
    {
        yield return null; // the A press that opened the keyboard shouldn't also type a letter
        Select(option);
    }

    void SetupKeys()
    {
        for (int i = 0; i < letterKeys.Length; i++)
        {
            if (letterKeys[i] == null) continue;
            if (i >= letters.Length) { letterKeys[i].Hide(); continue; }
            char c = upper ? char.ToUpperInvariant(letters[i]) : char.ToLowerInvariant(letters[i]);
            int k = i;
            letterKeys[i].Setup(c.ToString(), "", true, () => TypeChar(c), () => HighlightKey(k, -1));
            letterKeys[i].SetExtras(Backspace);
        }
        shiftKey.Setup(upper ? "abc" : "ABC", "", true, ToggleCase, () => HighlightKey(-1, 0));
        shiftKey.SetExtras(Backspace);
        spaceKey.Setup("Space", "", true, () => TypeChar(' '), () => HighlightKey(-1, 1));
        spaceKey.SetExtras(Backspace);
        deleteKey.Setup("Delete", "", true, Backspace, () => HighlightKey(-1, 2));
        deleteKey.SetExtras(Backspace);
        doneKey.Setup("Done", "", true, CloseKeyboard, () => HighlightKey(-1, 3));
        doneKey.SetExtras(Backspace);
        ShowTyped();
    }

    void HighlightKey(int letter, int special)
    {
        if (letterHighlights != null)
            for (int i = 0; i < letterHighlights.Length; i++)
                if (letterHighlights[i] != null) letterHighlights[i].enabled = i == letter;
        if (specialHighlights != null)
            for (int i = 0; i < specialHighlights.Length; i++)
                if (specialHighlights[i] != null) specialHighlights[i].enabled = i == special;
    }

    void TypeChar(char c)
    {
        if (typed.Length >= maxLength) { GameAudio.Play(a => a.menuError); return; }
        if (c == ' ' && (typed.Length == 0 || typed.EndsWith(" "))) return;
        typed += c;
        if (upper && char.IsLetter(c)) { upper = false; SetupKeys(); } // capital first letter, then lower case
        ShowTyped();
    }

    void ToggleCase()
    {
        upper = !upper;
        SetupKeys();
    }

    void Backspace()
    {
        if (typed.Length == 0) { CloseKeyboard(); return; }
        typed = typed.Substring(0, typed.Length - 1);
        if (typed.Length == 0 && !upper) { upper = true; SetupKeys(); }
        ShowTyped();
    }

    void ShowTyped()
    {
        if (keyboardName != null) keyboardName.text = typed + (typed.Length < maxLength ? "_" : "");
    }

    void CloseKeyboard()
    {
        if (!keyboardOpen) return;
        keyboardOpen = false;
        string clean = Clean(typed);
        if (!string.IsNullOrEmpty(clean)) heroName = clean;
        keyboardWindow.SetActive(false);
        if (menuCursor != null) menuCursor.enabled = true;
        editEndFrame = Time.frameCount;
        Refresh();
        StartCoroutine(SelectNextFrame(nameOption));
    }

    void Update()
    {
        if (!keyboardOpen) return;
        Gamepad g = Gamepad.current;
        if (g != null)
        {
            if (g.startButton.wasPressedThisFrame) { GameAudio.Play(a => a.menuConfirm); CloseKeyboard(); }
            else if (g.leftShoulder.wasPressedThisFrame || g.rightShoulder.wasPressedThisFrame) ToggleCase();
        }
    }

    // ---------- Finish ----------

    void Begin()
    {
        if (editing || keyboardOpen) return;
        GameAudio.Play(a => a.menuConfirm);
        window.SetActive(false);
        if (onBegin != null) onBegin(heroName, female, look);
    }

    void Back()
    {
        if (editing || keyboardOpen) return;
        GameAudio.Play(a => a.menuClose);
        window.SetActive(false);
        if (onBack != null) onBack();
    }

    void OnDisable()
    {
        if (editing && EventSystem.current != null) EventSystem.current.sendNavigationEvents = true;
        editing = false;
        if (keyboardOpen && menuCursor != null) menuCursor.enabled = true;
        keyboardOpen = false;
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
}
