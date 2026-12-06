using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// One named animation: a list of sprite frames played at a fixed speed.
[System.Serializable]
public class SpriteClip
{
    public string name = "Idle";
    public Sprite[] frames;
    public float fps = 10f;
    public bool loop = true;
    [Tooltip("Non-looping clips normally return to the default clip when done. Tick this to freeze on the last frame instead.")]
    public bool holdLastFrame = false;
}

// Lightweight frame-by-frame animator for sprite sheets.
// Add clips in the Inspector (drag the sliced frames into "Frames").
// BattleUnit plays clips by name: Idle, Attack, Attack2, Cast, Defend, Item, Hurt, Victory.
// The overworld uses Idle and Run.
public class SpriteAnimator : MonoBehaviour
{
    public SpriteRenderer target;
    [Tooltip("Optional: animate a UI Image instead (menus).")]
    public Image uiTarget;
    public string defaultClip = "Idle";
    public float speed = 1f;
    [Tooltip("Start looping clips on a random frame so groups (trees, bushes) don't move in sync.")]
    public bool randomStartFrame = false;
    public List<SpriteClip> clips = new List<SpriteClip>();

    public bool paused;
    public string CurrentClip => current != null ? current.name : "";

    SpriteClip current;
    float timer;
    int frame;
    bool finished;

    void Awake()
    {
        if (target == null) target = GetComponent<SpriteRenderer>();
    }

    void OnEnable()
    {
        Play(defaultClip, true);
        if (randomStartFrame && current != null && current.frames != null && current.frames.Length > 0)
        {
            frame = Random.Range(0, current.frames.Length);
            Apply();
        }
    }

    public bool Has(string clipName) => Find(clipName) != null;

    // Plays a clip by name. Returns false if there is no clip with frames under that name.
    public bool Play(string clipName, bool restart = false)
    {
        SpriteClip clip = Find(clipName);
        if (clip == null) return false;
        if (clip == current && !restart) return true;
        current = clip;
        timer = 0f;
        frame = 0;
        finished = false;
        Apply();
        return true;
    }

    // Length in seconds of a clip (0 if missing).
    public float Duration(string clipName)
    {
        SpriteClip clip = Find(clipName);
        if (clip == null) return 0f;
        return clip.frames.Length / Mathf.Max(1f, clip.fps);
    }

    SpriteClip Find(string clipName)
    {
        if (string.IsNullOrEmpty(clipName)) return null;
        foreach (SpriteClip c in clips)
            if (c != null && c.name == clipName && c.frames != null && c.frames.Length > 0) return c;
        return null;
    }

    void Update()
    {
        if (paused || finished || current == null) return;
        float frameTime = 1f / Mathf.Max(1f, current.fps);
        timer += (uiTarget != null ? Time.unscaledDeltaTime : Time.deltaTime) * speed;
        bool changed = false;
        while (timer >= frameTime)
        {
            timer -= frameTime;
            frame++;
            changed = true;
            if (frame >= current.frames.Length)
            {
                if (current.loop) frame = 0;
                else if (current.holdLastFrame) { frame = current.frames.Length - 1; finished = true; break; }
                else
                {
                    if (!Play(defaultClip, true)) frame = current.frames.Length - 1;
                    return;
                }
            }
        }
        if (changed) Apply();
    }

    void Apply()
    {
        if (current == null || current.frames.Length == 0) return;
        Sprite s = current.frames[Mathf.Clamp(frame, 0, current.frames.Length - 1)];
        if (target != null) target.sprite = s;
        if (uiTarget != null) uiTarget.sprite = s;
    }
}
