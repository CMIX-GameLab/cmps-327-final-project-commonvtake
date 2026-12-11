using System.Collections.Generic;
using UnityEngine;

// One selectable appearance for the player's character (shown on the character creation screen).
[System.Serializable]
public class HeroLookVariant
{
    public string name = "Knight";
    [Tooltip("Body type B (feminine). Off = body type A (masculine).")]
    public bool typeB;
    [Tooltip("Scale multiplier (the adventurer sprites are drawn smaller than the Gumdrop ones).")]
    public float scale = 1f;
    [Tooltip("Hide the sword layers (they're drawn for the Gumdrop body).")]
    public bool hideLayers;
    [Tooltip("Same clip names as the animator's clips. Leave empty to use the animator's own clips.")]
    public List<SpriteClip> clips = new List<SpriteClip>();
}

// Lets the player's character use the look chosen on the character creation screen.
// Put it next to the body's SpriteAnimator. Every HeroLook in the game lists the looks in the
// same order, and GameSession.playerLook picks one; look 0 is the animator's own clips.
[DefaultExecutionOrder(-100)]
public class HeroLook : MonoBehaviour
{
    public SpriteAnimator animator;
    public List<HeroLookVariant> looks = new List<HeroLookVariant>();
    [Tooltip("Use the look saved in the game session (off for the character creation preview).")]
    public bool followSession = true;
    [Tooltip("Sword / smear layers hidden for looks with Hide Layers ticked.")]
    public GameObject[] layerObjects = new GameObject[0];

    List<SpriteClip> baseClips;
    Vector3 baseScale;
    bool saved;

    public int Current { get; private set; }

    void Awake()
    {
        if (animator == null) animator = GetComponent<SpriteAnimator>();
        Save();
        if (followSession) SetLook(GameSession.playerLook, false);
    }

    void Save()
    {
        if (saved || animator == null) return;
        saved = true;
        baseClips = new List<SpriteClip>(animator.clips);
        baseScale = transform.localScale;
    }

    public void SetLook(int index, bool replay = true)
    {
        if (animator == null) return;
        Save();
        if (index < 0 || index >= looks.Count) index = 0;
        Current = index;
        HeroLookVariant v = looks.Count > 0 ? looks[index] : null;
        bool own = v == null || v.clips == null || v.clips.Count == 0;
        animator.clips = own ? baseClips : v.clips;
        transform.localScale = baseScale * (v != null ? v.scale : 1f);
        bool hide = v != null && v.hideLayers;
        foreach (GameObject g in layerObjects)
            if (g != null) g.SetActive(!hide);
        if (!replay) return;
        string clip = animator.CurrentClip;
        animator.Play(string.IsNullOrEmpty(clip) ? animator.defaultClip : clip, true);
    }
}
