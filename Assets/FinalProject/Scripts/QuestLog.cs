using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class QuestObjective
{
    [Tooltip("This objective is done once this flag is set.")]
    public string flag;
    [TextArea] public string text;
}

// The quest tracker (top-left) and "Quest Updated" banner. Objectives are done in order:
// the tracker shows the first one whose flag isn't set yet.
// The tracker and the controls bar are hidden until the player presses the Quest Log key (default Tab,
// gamepad Select); pressing it again hides them. The tracker also pops up for a few seconds whenever the
// quest changes, and the controls bar shows for a few seconds the first time the field loads each session.
public class QuestLog : MonoBehaviour
{
    public static QuestLog Instance { get; private set; }

    public string questName = "The Stardust Vein";
    [Tooltip("The quest appears once this flag is set (when the NPC gives it).")]
    public string startFlag = "quest_accepted";
    public string completeFlag = "quest_complete";
    [TextArea] public string beforeStartText = "Explore the catacomb entrance.";
    public List<QuestObjective> objectives = new List<QuestObjective>();

    [Tooltip("Shown as the tracker title before the quest starts.")]
    public string areaTitle = "Vellmoor Catacombs";

    [Header("UI")]
    [Tooltip("The tracker box. Hidden until the Quest Log key is pressed.")]
    public GameObject trackerWindow;
    [Tooltip("How long the tracker stays up after the quest changes (0 = don't pop it up).")]
    public float showOnUpdateTime = 5f;
    [Tooltip("The controls bar at the bottom. Shown and hidden together with the tracker.")]
    public GameObject controlsWindow;
    [Tooltip("How long the controls bar shows the first time the field loads (0 = don't).")]
    public float showControlsOnStartTime = 6f;
    public Text titleText;
    public Text objectiveText;
    public GameObject bannerWindow;
    public Text bannerText;
    public float bannerTime = 2.4f;

    string lastShown;
    float bannerTimer;
    bool pinned;        // opened with the Quest Log key
    float popTimer;     // brief pop-up after a quest update
    float controlsTimer;
    PauseMenu pauseMenu;
    static bool controlsIntroShown;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => controlsIntroShown = false; // works with Reload Domain off

    public bool TrackerVisible => trackerWindow != null && trackerWindow.activeSelf;

    void Awake()
    {
        Instance = this;
        if (bannerWindow != null) bannerWindow.SetActive(false);
        if (trackerWindow != null) trackerWindow.SetActive(false);
        if (controlsWindow != null) controlsWindow.SetActive(false);
    }

    void Start()
    {
        pauseMenu = FindAnyObjectByType<PauseMenu>();
        if (!controlsIntroShown && showControlsOnStartTime > 0f)
        {
            controlsIntroShown = true;
            controlsTimer = showControlsOnStartTime;
        }
        Refresh(false);
    }

    void Update()
    {
        bool menuOpen = pauseMenu != null && pauseMenu.IsOpen;
        if (!menuOpen && !DialogueBox.IsOpen && GameInput.QuestPressed())
        {
            pinned = !TrackerVisible;
            popTimer = 0f;
            controlsTimer = 0f;
            GameAudio.Play(a => pinned ? a.menuOpen : a.menuClose);
        }
        if (popTimer > 0f) popTimer -= Time.unscaledDeltaTime;
        if (controlsTimer > 0f) controlsTimer -= Time.unscaledDeltaTime;
        bool show = !menuOpen && (pinned || popTimer > 0f);
        if (trackerWindow != null && trackerWindow.activeSelf != show) trackerWindow.SetActive(show);
        bool showControls = !menuOpen && (pinned || controlsTimer > 0f);
        if (controlsWindow != null && controlsWindow.activeSelf != showControls) controlsWindow.SetActive(showControls);

        if (bannerTimer > 0f)
        {
            bannerTimer -= Time.unscaledDeltaTime;
            if (bannerTimer <= 0f && bannerWindow != null) bannerWindow.SetActive(false);
        }
    }

    // Sets a story flag and updates the tracker (with a banner if the objective changed).
    public static void SetFlag(string flag)
    {
        if (string.IsNullOrEmpty(flag)) return;
        bool added = GameSession.SetFlag(flag);
        if (added && Instance != null) Instance.Refresh(true);
    }

    public bool Started => GameSession.HasFlag(startFlag);
    public bool Complete => GameSession.HasFlag(completeFlag);

    public string CurrentObjective
    {
        get
        {
            if (!Started) return beforeStartText;
            if (Complete) return "Quest complete!";
            foreach (QuestObjective o in objectives)
                if (!GameSession.HasFlag(o.flag)) return o.text;
            return "Quest complete!";
        }
    }

    public void Refresh(bool announce)
    {
        string current = CurrentObjective;
        if (titleText != null) titleText.text = Started ? questName : areaTitle;
        if (objectiveText != null) objectiveText.text = GameSession.Fill(current);
        if (announce && current != lastShown && bannerWindow != null)
        {
            bannerWindow.SetActive(true);
            bannerWindow.transform.SetAsLastSibling();
            if (bannerText != null)
                bannerText.text = Complete ? $"Quest Complete: {questName}" : (lastShown == beforeStartText ? $"New Quest: {questName}" : "Quest Updated");
            bannerTimer = bannerTime;
            if (showOnUpdateTime > 0f) popTimer = Mathf.Max(popTimer, showOnUpdateTime);
            GameAudio.Play(a => a.save);
        }
        lastShown = current;
    }
}
