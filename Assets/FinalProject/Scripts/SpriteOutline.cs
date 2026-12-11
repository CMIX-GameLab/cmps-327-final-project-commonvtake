using UnityEngine;

// Draws a coloured outline around a SpriteRenderer by placing four flat-colour copies of the
// sprite one pixel out on each side, behind it. Added at runtime (battle target highlight).
public class SpriteOutline : MonoBehaviour
{
    public SpriteRenderer source;
    public Color color = new Color(1f, 0.9f, 0.35f, 1f);
    [Tooltip("Outline thickness in sprite pixels.")]
    public float thickness = 1f;
    public bool pulse = true;

    SpriteRenderer[] copies;
    static Material sharedMaterial;
    static readonly Vector2[] Dirs = { Vector2.left, Vector2.right, Vector2.up, Vector2.down };

    // Turns the outline on or off for a sprite (creates it the first time).
    public static void Set(SpriteRenderer sprite, bool on, Color color, Shader shader)
    {
        if (sprite == null) return;
        SpriteOutline o = sprite.GetComponent<SpriteOutline>();
        if (o == null)
        {
            if (!on) return;
            o = sprite.gameObject.AddComponent<SpriteOutline>();
            o.source = sprite;
            o.Build(shader);
        }
        o.color = color;
        o.enabled = on;
    }

    void Build(Shader shader)
    {
        if (sharedMaterial == null)
        {
            if (shader == null) shader = Shader.Find("Stardust/Sprite Solid Color");
            if (shader != null) sharedMaterial = new Material(shader) { name = "Sprite Outline (runtime)" };
        }
        copies = new SpriteRenderer[Dirs.Length];
        for (int i = 0; i < Dirs.Length; i++)
        {
            GameObject g = new GameObject("Outline " + i);
            g.transform.SetParent(transform, false);
            SpriteRenderer r = g.AddComponent<SpriteRenderer>();
            if (sharedMaterial != null) r.sharedMaterial = sharedMaterial;
            copies[i] = r;
        }
    }

    void OnEnable() { SetCopies(true); }
    void OnDisable() { SetCopies(false); }

    void SetCopies(bool on)
    {
        if (copies == null) return;
        foreach (SpriteRenderer r in copies) if (r != null) r.enabled = on;
    }

    void LateUpdate()
    {
        if (source == null || copies == null) return;
        float px = source.sprite != null ? thickness / source.sprite.pixelsPerUnit : 0.06f;
        Color c = color;
        if (pulse) c.a *= 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 7f);
        for (int i = 0; i < copies.Length; i++)
        {
            SpriteRenderer r = copies[i];
            r.sprite = source.sprite;
            r.flipX = source.flipX;
            r.flipY = source.flipY;
            r.sortingLayerID = source.sortingLayerID;
            r.sortingOrder = source.sortingOrder - 1;
            r.color = c;
            r.enabled = source.enabled && source.sprite != null;
            r.transform.localPosition = (Vector3)(Dirs[i] * px);
        }
    }
}
