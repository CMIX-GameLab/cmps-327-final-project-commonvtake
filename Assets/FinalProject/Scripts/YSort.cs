using UnityEngine;

// Draws things lower on the screen in front of things higher up (classic top-down depth).
public class YSort : MonoBehaviour
{
    public SpriteRenderer target;
    public int orderOffset = 0;
    [Tooltip("Untick for objects that never move.")]
    public bool everyFrame = true;

    void Awake()
    {
        if (target == null) target = GetComponentInChildren<SpriteRenderer>();
    }

    void Start() => Apply();

    void LateUpdate()
    {
        if (everyFrame) Apply();
    }

    void Apply()
    {
        if (target != null) target.sortingOrder = orderOffset - Mathf.RoundToInt(transform.position.y * 10f);
    }
}
