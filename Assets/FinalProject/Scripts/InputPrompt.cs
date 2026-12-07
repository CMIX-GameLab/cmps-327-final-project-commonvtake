using UnityEngine;
using UnityEngine.UI;

// A button icon (+ optional label) that always shows the right key or gamepad button,
// e.g. [Space] Talk, (A) Next, [Esc] Hold to skip. It blinks to the "pressed" look now and then.
public class InputPrompt : MonoBehaviour
{
    public InputIconSet icons;
    public PromptAction action = PromptAction.Confirm;
    public Image icon;
    [Tooltip("Shown instead of the icon for keys that have no picture.")]
    public Text fallbackText;
    public Text label;
    public float blinkInterval = 0.8f;
    public bool bob = false;

    RectTransform iconRect;
    Vector2 iconHome;

    void Awake()
    {
        if (icon != null) { iconRect = icon.rectTransform; iconHome = iconRect.anchoredPosition; }
    }

    public void SetLabel(string text)
    {
        if (label != null) label.text = text;
    }

    void Update()
    {
        if (icons == null || icon == null) return;
        bool pressed = blinkInterval > 0f && Mathf.Repeat(Time.unscaledTime, blinkInterval) > blinkInterval * 0.8f;
        string fallback;
        Sprite s = icons.Get(action, pressed, out fallback);
        icon.sprite = s;
        icon.enabled = s != null;
        if (fallbackText != null) fallbackText.text = s == null ? fallback : "";
        if (bob && iconRect != null)
            iconRect.anchoredPosition = iconHome + new Vector2(0f, Mathf.Sin(Time.unscaledTime * 5f) * 3f);
    }
}
