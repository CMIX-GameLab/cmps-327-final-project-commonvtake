using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Put on a Canvas. Applies the High Contrast and Large Text settings to every window
// in it, and re-applies whenever Settings change.
[RequireComponent(typeof(Canvas))]
public class AccessibilityApplier : MonoBehaviour
{
    [Header("High contrast look")]
    public Color contrastTop = new Color(0f, 0f, 0f, 1f);
    public Color contrastBottom = new Color(0.04f, 0.04f, 0.08f, 1f);
    public Color contrastBorder = Color.white;
    [Tooltip("Large Text scales this canvas up by this much.")]
    public float largeTextScale = 1.15f;

    readonly List<UIGradient> gradients = new List<UIGradient>();
    readonly List<Color> gradientTop = new List<Color>();
    readonly List<Color> gradientBottom = new List<Color>();
    readonly List<Image> borders = new List<Image>();
    readonly List<Color> borderColors = new List<Color>();
    CanvasScaler scaler;
    Vector2 baseResolution;

    void Awake()
    {
        GameSettings.Load();
        scaler = GetComponent<CanvasScaler>();
        if (scaler != null) baseResolution = scaler.referenceResolution;
        foreach (UIGradient g in GetComponentsInChildren<UIGradient>(true))
        {
            gradients.Add(g);
            gradientTop.Add(g.topColor);
            gradientBottom.Add(g.bottomColor);
            // The window border is the Image on the gradient's parent.
            Image border = g.transform.parent != null ? g.transform.parent.GetComponent<Image>() : null;
            if (border != null && !borders.Contains(border))
            {
                borders.Add(border);
                borderColors.Add(border.color);
            }
        }
    }

    void OnEnable()
    {
        GameSettings.Changed += Apply;
        Apply();
    }

    void OnDisable()
    {
        GameSettings.Changed -= Apply;
    }

    public void Apply()
    {
        bool hc = GameSettings.highContrast;
        for (int i = 0; i < gradients.Count; i++)
        {
            if (gradients[i] == null) continue;
            gradients[i].topColor = hc ? contrastTop : gradientTop[i];
            gradients[i].bottomColor = hc ? contrastBottom : gradientBottom[i];
            Graphic g = gradients[i].GetComponent<Graphic>();
            if (g != null) g.SetVerticesDirty();
        }
        for (int i = 0; i < borders.Count; i++)
            if (borders[i] != null) borders[i].color = hc ? contrastBorder : borderColors[i];

        if (scaler != null && baseResolution.x > 0f)
            scaler.referenceResolution = GameSettings.largeText ? baseResolution / largeTextScale : baseResolution;
    }
}
