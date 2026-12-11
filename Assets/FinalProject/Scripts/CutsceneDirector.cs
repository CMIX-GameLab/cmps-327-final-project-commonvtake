using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum CutsceneStepType
{
    Wait, FadeFromBlack, FadeToBlack, Caption, Title, Dialogue, MoveActor, FaceActor, CameraMove,
    LetterboxIn, LetterboxOut, WipeCover, WipeReveal, PlaySound, PlayMusic, LoadScene
}

// One beat of a cutscene. Edit the list on the Cutscene Director in the Inspector.
[System.Serializable]
public class CutsceneStep
{
    public string note;
    public CutsceneStepType type;
    public float duration = 1f;
    [Tooltip("Caption / title text, or the dialogue line.")]
    [TextArea(2, 5)] public string text;
    [Tooltip("Dialogue speaker, or the title's subtitle.")]
    public string speaker;
    public CutsceneActor actor;
    [Tooltip("MoveActor / CameraMove destination.")]
    public Transform target;
    [Tooltip("Added to the target position (MoveActor / CameraMove), or the direction for FaceActor.")]
    public Vector2 offset;
    public AudioClip clip;
    public string sceneName;
    [Tooltip("Untick to start this step and immediately go on (e.g. several characters walking together).")]
    public bool waitToFinish = true;
}

// Plays a scripted scene: captions, a title card, characters walking, dialogue, camera moves,
// fades, cinematic bars and wipe transitions. Hold Esc / Start to skip.
public class CutsceneDirector : MonoBehaviour
{
    public List<CutsceneStep> steps = new List<CutsceneStep>();
    [Tooltip("Scene loaded at the end (and when skipping).")]
    public string nextScene = "Catacombs";

    [Header("Scene references")]
    public Camera cam;
    public Image fadeImage;
    public CanvasGroup captionGroup;
    public Text captionText;
    public CanvasGroup titleGroup;
    public Text titleText;
    public Text subtitleText;
    public RectTransform letterboxTop;
    public RectTransform letterboxBottom;
    public float letterboxHeight = 130f;
    public RectTransform wipePanel;

    [Header("Skip")]
    public GameObject skipPrompt;
    [Tooltip("Bar that fills while the skip button is held (its anchor max X grows 0..1).")]
    public RectTransform skipFill;
    public float holdToSkip = 1.0f;

    float skipHeld;
    bool leaving;

    void Awake()
    {
        if (cam == null) cam = Camera.main;
        SetAlpha(fadeImage, 1f);
        if (captionGroup != null) captionGroup.alpha = 0f;
        if (titleGroup != null) titleGroup.alpha = 0f;
        SetBars(0f);
        if (wipePanel != null) wipePanel.gameObject.SetActive(false);
        if (skipFill != null) skipFill.anchorMax = new Vector2(0f, 1f);
    }

    IEnumerator Start()
    {
        GameSession.ResetAll(); // a fresh adventure starts here
        yield return null;
        foreach (CutsceneStep step in steps)
        {
            if (leaving) yield break;
            if (step.waitToFinish) yield return Run(step);
            else StartCoroutine(Run(step));
        }
        if (!leaving) Leave(false);
    }

    void Update()
    {
        if (leaving) return;
        if (GameInput.SkipHeld()) skipHeld += Time.unscaledDeltaTime;
        else skipHeld = Mathf.Max(0f, skipHeld - Time.unscaledDeltaTime * 2f);
        if (skipFill != null) skipFill.anchorMax = new Vector2(Mathf.Clamp01(skipHeld / holdToSkip), 1f);
        if (skipHeld >= holdToSkip) Leave(true);
    }

    void Leave(bool skipped)
    {
        if (leaving) return;
        leaving = true;
        StopAllCoroutines();
        StartCoroutine(LeaveRoutine(skipped));
    }

    IEnumerator LeaveRoutine(bool skipped)
    {
        if (skipped) GameAudio.Play(a => a.menuConfirm);
        GameAudio.StopMusic();
        float from = fadeImage != null ? fadeImage.color.a : 0f;
        yield return FadeImage(from, 1f, skipped ? 0.4f : 0.8f);
        SceneManager.LoadScene(nextScene);
    }

    IEnumerator Run(CutsceneStep s)
    {
        switch (s.type)
        {
            case CutsceneStepType.Wait:
                yield return new WaitForSeconds(s.duration);
                break;
            case CutsceneStepType.FadeFromBlack:
                yield return FadeImage(1f, 0f, s.duration);
                break;
            case CutsceneStepType.FadeToBlack:
                yield return FadeImage(fadeImage != null ? fadeImage.color.a : 0f, 1f, s.duration);
                break;
            case CutsceneStepType.Caption:
                if (captionText != null) captionText.text = GameSession.Fill(s.text);
                yield return ShowGroup(captionGroup, s.duration);
                break;
            case CutsceneStepType.Title:
                if (titleText != null) titleText.text = GameSession.Fill(s.text);
                if (subtitleText != null) subtitleText.text = GameSession.Fill(s.speaker);
                yield return ShowGroup(titleGroup, s.duration);
                break;
            case CutsceneStepType.Dialogue:
            {
                bool done = false;
                DialogueBox.Say(s.speaker, s.text, () => done = true);
                while (!done) yield return null;
                break;
            }
            case CutsceneStepType.MoveActor:
                if (s.actor != null)
                {
                    Vector3 goal = (s.target != null ? s.target.position : s.actor.transform.position) + (Vector3)s.offset;
                    yield return s.actor.WalkTo(goal);
                }
                break;
            case CutsceneStepType.FaceActor:
                if (s.actor != null) s.actor.Face(s.target != null ? (Vector2)(s.target.position - s.actor.transform.position) : s.offset);
                break;
            case CutsceneStepType.CameraMove:
                if (cam != null)
                {
                    Vector3 start = cam.transform.position;
                    Vector3 end = (s.target != null ? s.target.position : start) + (Vector3)s.offset;
                    end.z = start.z;
                    float t = 0f;
                    while (t < s.duration)
                    {
                        t += Time.deltaTime;
                        cam.transform.position = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t / s.duration));
                        yield return null;
                    }
                    cam.transform.position = end;
                }
                break;
            case CutsceneStepType.LetterboxIn:
                yield return Bars(0f, 1f, s.duration);
                break;
            case CutsceneStepType.LetterboxOut:
                yield return Bars(1f, 0f, s.duration);
                break;
            case CutsceneStepType.WipeCover:
                yield return Wipe(-1f, 0f, s.duration);
                break;
            case CutsceneStepType.WipeReveal:
                yield return Wipe(0f, 1f, s.duration);
                if (wipePanel != null) wipePanel.gameObject.SetActive(false);
                break;
            case CutsceneStepType.PlaySound:
                if (s.clip != null) GameAudio.PlayClip(s.clip);
                break;
            case CutsceneStepType.PlayMusic:
                if (s.clip != null) GameAudio.PlayMusic(s.clip, true);
                break;
            case CutsceneStepType.LoadScene:
                nextScene = string.IsNullOrEmpty(s.sceneName) ? nextScene : s.sceneName;
                Leave(false);
                break;
        }
    }

    // ---------- helpers ----------

    static void SetAlpha(Graphic g, float a)
    {
        if (g == null) return;
        Color c = g.color; c.a = a; g.color = c;
    }

    IEnumerator FadeImage(float from, float to, float duration)
    {
        if (fadeImage == null) yield break;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(fadeImage, Mathf.Lerp(from, to, t / Mathf.Max(0.01f, duration)));
            yield return null;
        }
        SetAlpha(fadeImage, to);
    }

    // Fades a caption in, holds it, and fades it out (duration = total time on screen).
    IEnumerator ShowGroup(CanvasGroup g, float duration)
    {
        if (g == null) yield break;
        float fade = Mathf.Min(0.8f, duration * 0.3f);
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            g.alpha = t < fade ? t / fade : (t > duration - fade ? (duration - t) / fade : 1f);
            yield return null;
        }
        g.alpha = 0f;
    }

    void SetBars(float k)
    {
        if (letterboxTop != null) letterboxTop.sizeDelta = new Vector2(letterboxTop.sizeDelta.x, letterboxHeight * k);
        if (letterboxBottom != null) letterboxBottom.sizeDelta = new Vector2(letterboxBottom.sizeDelta.x, letterboxHeight * k);
    }

    IEnumerator Bars(float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            SetBars(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / duration)));
            yield return null;
        }
        SetBars(to);
    }

    // Slides a black panel across the screen. Positions are in screen widths: -1 = off left, 0 = covering, 1 = off right.
    IEnumerator Wipe(float from, float to, float duration)
    {
        if (wipePanel == null) yield break;
        wipePanel.gameObject.SetActive(true);
        wipePanel.SetAsLastSibling();
        RectTransform parent = wipePanel.parent as RectTransform;
        float w = parent != null ? parent.rect.width : 1920f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / duration));
            wipePanel.anchoredPosition = new Vector2(k * w * 1.15f, 0f);
            yield return null;
        }
        wipePanel.anchoredPosition = new Vector2(to * w * 1.15f, 0f);
    }
}
