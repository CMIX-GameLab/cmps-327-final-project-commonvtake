using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// A named one-shot sprite animation (explosion, heal sparkle, dust...).
[System.Serializable]
public class EffectDef
{
    public string name = "Hit";
    public Sprite[] frames;
    public float fps = 18f;
    public float scale = 1.5f;
    public Color tint = Color.white;
}

// Spawns battle effects and projectiles. Skills/items/attacks refer to effects by name.
public class BattleEffects : MonoBehaviour
{
    public static BattleEffects Instance { get; private set; }

    public List<EffectDef> effects = new List<EffectDef>();
    [Header("Projectile")]
    public Sprite arrowSprite;
    public float arrowScale = 1.4f;
    public float arrowTime = 0.25f;
    public int sortingOrder = 500;

    void Awake()
    {
        Instance = this;
    }

    public static bool Has(string effectName) => Instance != null && Instance.Find(effectName) != null;

    EffectDef Find(string effectName)
    {
        if (string.IsNullOrEmpty(effectName)) return null;
        foreach (EffectDef e in effects)
            if (e != null && e.name == effectName && e.frames != null && e.frames.Length > 0) return e;
        return null;
    }

    // Plays an effect at a world position. Returns its duration (0 if not found).
    public static float Play(string effectName, Vector3 position, float sizeMultiplier = 1f)
    {
        if (Instance == null) return 0f;
        EffectDef def = Instance.Find(effectName);
        if (def == null) return 0f;
        Instance.StartCoroutine(Instance.Run(def, position, sizeMultiplier));
        return def.frames.Length / Mathf.Max(1f, def.fps);
    }

    IEnumerator Run(EffectDef def, Vector3 position, float sizeMultiplier)
    {
        GameObject go = new GameObject("FX " + def.name);
        go.transform.position = new Vector3(position.x, position.y, -1f);
        go.transform.localScale = Vector3.one * def.scale * sizeMultiplier;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = sortingOrder;
        sr.color = def.tint;
        float frameTime = 1f / Mathf.Max(1f, def.fps);
        foreach (Sprite s in def.frames)
        {
            sr.sprite = s;
            yield return new WaitForSeconds(frameTime);
        }
        Destroy(go);
    }

    // Flies an arrow from one point to another; yields until it lands.
    public static IEnumerator Arrow(Vector3 from, Vector3 to)
    {
        if (Instance == null || Instance.arrowSprite == null) yield break;
        GameObject go = new GameObject("Arrow");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Instance.arrowSprite;
        sr.sortingOrder = Instance.sortingOrder;
        go.transform.localScale = Vector3.one * Instance.arrowScale;
        Vector3 dir = to - from;
        go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        float t = 0f;
        while (t < Instance.arrowTime)
        {
            t += Time.deltaTime;
            float k = t / Instance.arrowTime;
            go.transform.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.4f;
            yield return null;
        }
        Destroy(go);
    }
}
