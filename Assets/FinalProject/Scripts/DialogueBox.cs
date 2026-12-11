using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[System.Serializable]
public class DialogueLine
{
    public string speaker;
    [TextArea(2, 4)] public string text;

    public DialogueLine() { }
    public DialogueLine(string speaker, string text) { this.speaker = speaker; this.text = text; }
}

// Final-Fantasy style text box. Letters type out; Confirm (or click) finishes the line, then goes to the next.
public class DialogueBox : MonoBehaviour
{
    public static DialogueBox Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.window != null && Instance.window.activeSelf;

    public GameObject window;
    public GameObject speakerPlate;
    public Text speakerText;
    public Text bodyText;
    [Tooltip("Button icon in the corner that shows when the line has finished typing.")]
    public GameObject nextPrompt;
    public float charsPerSecond = 45f;
    [Tooltip("Plays the cursor sound every this many letters (0 = silent).")]
    public int blipEvery = 3;

    DialogueLine[] lines;
    System.Action onDone;
    int index;
    float shown;
    int openedFrame = -1;

    void Awake()
    {
        Instance = this;
        if (window != null) window.SetActive(false);
    }

    public static void Show(DialogueLine[] lines, System.Action done = null)
    {
        if (Instance == null || lines == null || lines.Length == 0) { if (done != null) done(); return; }
        Instance.Open(lines, done);
    }

    public static void Say(string speaker, string text, System.Action done = null)
    {
        Show(new[] { new DialogueLine(speaker, text) }, done);
    }

    void Open(DialogueLine[] l, System.Action done)
    {
        // Copies the lines with {player} replaced by the chosen name (the originals stay untouched).
        lines = new DialogueLine[l.Length];
        for (int i = 0; i < l.Length; i++)
            lines[i] = new DialogueLine(GameSession.Fill(l[i].speaker), GameSession.Fill(l[i].text));
        onDone = done;
        index = 0;
        openedFrame = Time.frameCount;
        window.SetActive(true);
        window.transform.SetAsLastSibling();
        StartLine();
    }

    void StartLine()
    {
        DialogueLine line = lines[index];
        bool hasSpeaker = !string.IsNullOrEmpty(line.speaker);
        if (speakerPlate != null) speakerPlate.SetActive(hasSpeaker);
        if (speakerText != null) speakerText.text = hasSpeaker ? line.speaker : "";
        shown = 0f;
        bodyText.text = "";
        if (nextPrompt != null) nextPrompt.SetActive(false);
    }

    bool Typing => lines != null && shown < lines[index].text.Length;

    void Update()
    {
        if (!IsOpen || lines == null) return;
        string full = lines[index].text ?? "";
        if (shown < full.Length)
        {
            int before = Mathf.FloorToInt(shown);
            shown = Mathf.Min(full.Length, shown + charsPerSecond * Time.unscaledDeltaTime);
            int after = Mathf.FloorToInt(shown);
            bodyText.text = full.Substring(0, after);
            if (blipEvery > 0 && after / blipEvery != before / blipEvery && after < full.Length)
                GameAudio.Play(a => a.menuMove, 0.25f);
            if (after >= full.Length && nextPrompt != null) nextPrompt.SetActive(true);
        }

        if (Time.frameCount == openedFrame || !AdvancePressed()) return;
        if (Typing)
        {
            shown = full.Length;
            bodyText.text = full;
            if (nextPrompt != null) nextPrompt.SetActive(true);
            return;
        }
        GameAudio.Play(a => a.menuConfirm, 0.6f);
        index++;
        if (index < lines.Length) { StartLine(); return; }
        window.SetActive(false);
        lines = null;
        PlayerController.BlockInput();
        System.Action cb = onDone;
        onDone = null;
        if (cb != null) cb();
    }

    static bool AdvancePressed()
    {
        if (GameInput.ConfirmPressed()) return true;
#if ENABLE_INPUT_SYSTEM
        Mouse m = Mouse.current;
        return m != null && m.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }
}
