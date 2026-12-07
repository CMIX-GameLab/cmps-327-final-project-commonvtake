using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class GuidePoint
{
    [Tooltip("Quest step this applies to: the objective's flag (from Quest Log), or \"start\" before the quest is given.")]
    public string step;
    [Tooltip("Room the player is in (Field Room name). Leave empty to match any room.")]
    public string room;
    [Tooltip("Where the arrow points.")]
    public Transform target;
}

// A small arrow next to the player that points toward the next place to go, then fades away.
// It appears when the quest objective changes, when you enter a room, and when you press the
// Quest Log key (Tab), so it helps without being in the way.
public class QuestGuide : MonoBehaviour
{
    public static QuestGuide Instance { get; private set; }

    public Transform player;
    public SpriteRenderer arrow;
    public List<GuidePoint> points = new List<GuidePoint>();

    [Header("Look")]
    [Tooltip("Arrow distance from the player's centre.")]
    public float radius = 1.5f;
    public Vector2 centerOffset = new Vector2(0f, 1.1f);
    [Tooltip("The arrow sprite's own pointing direction, in degrees (0 = right, 90 = up).")]
    public float spriteAngle = 123.5f;
    public float bobAmount = 0.15f;
    public float bobSpeed = 6f;

    [Header("Timing")]
    public float showTime = 3f;
    public float fadeTime = 0.8f;
    [Tooltip("Hide the arrow when the player is this close to the target.")]
    public float arriveDistance = 2.2f;
    public float startDelay = 0.6f;

    float timer;
    float alpha;
    string lastStep;
    PauseMenu pauseMenu;
    Color baseColor = Color.white;

    void Awake()
    {
        Instance = this;
        if (arrow != null)
        {
            baseColor = arrow.color;
            SetAlpha(0f);
        }
    }

    void Start()
    {
        pauseMenu = FindAnyObjectByType<PauseMenu>();
        timer = -startDelay; // show shortly after the scene loads
    }

    // Shows the arrow again for a few seconds (room changes, quest updates, Tab).
    public static void Ping()
    {
        if (Instance != null) Instance.timer = Instance.showTime + Instance.fadeTime;
    }

    public string CurrentStep
    {
        get
        {
            QuestLog q = QuestLog.Instance;
            if (q == null) return "";
            if (!q.Started) return "start";
            if (q.Complete) return "";
            foreach (QuestObjective o in q.objectives)
                if (!GameSession.HasFlag(o.flag)) return o.flag;
            return "";
        }
    }

    Transform FindTarget()
    {
        string step = CurrentStep;
        if (string.IsNullOrEmpty(step)) return null;
        string room = OverworldManager.Instance != null && OverworldManager.Instance.CurrentRoom != null
            ? OverworldManager.Instance.CurrentRoom.roomName : GameSession.currentRoom;
        foreach (GuidePoint p in points)
        {
            if (p == null || p.target == null || p.step != step) continue;
            if (!string.IsNullOrEmpty(p.room) && p.room != room) continue;
            if (!p.target.gameObject.activeInHierarchy) continue;
            return p.target;
        }
        return null;
    }

    void LateUpdate()
    {
        if (arrow == null || player == null) return;

        string step = CurrentStep;
        if (step != lastStep)
        {
            if (lastStep != null) Ping();
            lastStep = step;
        }

        if (timer < 0f) { timer += Time.deltaTime; if (timer >= 0f) Ping(); }
        else if (timer > 0f) timer -= Time.deltaTime;

        bool blocked = DialogueBox.IsOpen || (pauseMenu != null && pauseMenu.IsOpen) ||
                       (OverworldManager.Instance != null && OverworldManager.Instance.IsBusy);
        Transform target = blocked ? null : FindTarget();
        Vector2 center = (Vector2)player.position + centerOffset;
        Vector2 to = target != null ? (Vector2)target.position - (Vector2)player.position : Vector2.zero;
        bool near = target != null && to.magnitude < arriveDistance;

        float want = target != null && !near && timer > 0f ? Mathf.Clamp01(timer / Mathf.Max(0.01f, fadeTime)) : 0f;
        alpha = Mathf.MoveTowards(alpha, want, Time.deltaTime / Mathf.Max(0.01f, fadeTime) * (want > alpha ? 4f : 1f));
        SetAlpha(alpha);
        if (alpha <= 0f || target == null) return;

        Vector2 dir = to.normalized;
        float bob = Mathf.Sin(Time.time * bobSpeed) * bobAmount;
        arrow.transform.position = new Vector3(center.x + dir.x * (radius + bob), center.y + dir.y * (radius + bob), arrow.transform.position.z);
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        arrow.transform.rotation = Quaternion.Euler(0f, 0f, angle - spriteAngle);
    }

    void SetAlpha(float a)
    {
        Color c = baseColor;
        c.a = baseColor.a * a;
        arrow.color = c;
        arrow.enabled = a > 0.001f;
    }
}
