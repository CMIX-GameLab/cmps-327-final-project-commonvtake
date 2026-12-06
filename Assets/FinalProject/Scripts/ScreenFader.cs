using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Full-screen fade used for scene transitions. Lives on a black Image in its own top-most Canvas.
public class ScreenFader : MonoBehaviour
{
    public static ScreenFader Instance { get; private set; }

    public Image fadeImage;
    public float fadeDuration = 0.6f;
    [Tooltip("Start black and fade in when the scene loads.")]
    public bool fadeInOnStart = true;

    [Header("Battle transition (FF-style flashes before the fade)")]
    public int flashCount = 3;
    public float flashTime = 0.06f;
    public Color flashColor = new Color(1f, 1f, 1f, 0.85f);

    public bool IsFading { get; private set; }

    void Awake()
    {
        Instance = this;
        if (fadeImage == null) fadeImage = GetComponent<Image>();
        if (fadeImage != null)
        {
            fadeImage.raycastTarget = false;
            SetColor(Color.black, fadeInOnStart ? 1f : 0f);
        }
    }

    void Start()
    {
        if (fadeInOnStart) StartCoroutine(Fade(1f, 0f, fadeDuration));
    }

    void SetColor(Color c, float alpha)
    {
        if (fadeImage == null) return;
        c.a = alpha;
        fadeImage.color = c;
    }

    public IEnumerator Fade(float from, float to, float duration)
    {
        IsFading = true;
        float t = 0f;
        Color c = fadeImage != null ? fadeImage.color : Color.black;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            SetColor(c, Mathf.Lerp(from, to, t / duration));
            yield return null;
        }
        SetColor(c, to);
        IsFading = false;
    }

    public IEnumerator FadeOut()
    {
        SetColor(Color.black, 0f);
        yield return Fade(0f, 1f, fadeDuration);
    }

    // White flashes, then fade to black.
    public IEnumerator BattleTransition()
    {
        GameSettings.Load();
        int flashes = GameSettings.flashingEffects ? flashCount : 0; // Settings > Flashing Effects
        for (int i = 0; i < flashes; i++)
        {
            SetColor(flashColor, flashColor.a);
            yield return new WaitForSecondsRealtime(flashTime);
            SetColor(flashColor, 0f);
            yield return new WaitForSecondsRealtime(flashTime);
        }
        yield return FadeOut();
    }

    public void LoadScene(string sceneName, bool battleFlash = false)
    {
        StartCoroutine(LoadRoutine(sceneName, battleFlash));
    }

    IEnumerator LoadRoutine(string sceneName, bool battleFlash)
    {
        if (battleFlash) yield return BattleTransition();
        else yield return FadeOut();
        SceneManager.LoadScene(sceneName);
    }
}
