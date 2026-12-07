using UnityEngine;

// Floor spikes that pop up and down. Touching them while they're up hurts the party (never below 1 HP).
public class SpikeTrap : MonoBehaviour
{
    public SpriteRenderer spriteRenderer;
    [Tooltip("Frames from fully down to fully up.")]
    public Sprite[] frames;
    public float downTime = 1.6f;
    public float upTime = 1.0f;
    public float moveTime = 0.15f;
    [Tooltip("Start later in the cycle so rows of spikes ripple.")]
    public float timeOffset;
    public Vector2 hurtSize = new Vector2(0.8f, 0.6f);
    public Vector2 hurtOffset = new Vector2(0f, 0.3f);
    [Range(1, 50)] public int damagePercent = 8;

    float Cycle => downTime + upTime + moveTime * 2f;
    public bool IsUp { get; private set; }

    void Update()
    {
        if (frames == null || frames.Length == 0) return;
        float t = Mathf.Repeat(Time.time + timeOffset, Cycle);
        float k; // 0 = down, 1 = up
        if (t < downTime) k = 0f;
        else if (t < downTime + moveTime) k = (t - downTime) / moveTime;
        else if (t < downTime + moveTime + upTime) k = 1f;
        else k = 1f - (t - downTime - moveTime - upTime) / moveTime;
        int f = Mathf.Clamp(Mathf.RoundToInt(k * (frames.Length - 1)), 0, frames.Length - 1);
        if (spriteRenderer != null) spriteRenderer.sprite = frames[f];
        IsUp = k > 0.6f;

        if (!IsUp) return;
        OverworldManager m = OverworldManager.Instance;
        if (m == null || m.player == null || m.IsTransitioning) return;
        Vector2 p = m.player.transform.position;
        Vector2 c = (Vector2)transform.position + hurtOffset;
        if (Mathf.Abs(p.x - c.x) < hurtSize.x * 0.5f && Mathf.Abs(p.y - c.y) < hurtSize.y * 0.5f)
            m.player.Hurt(damagePercent, p - c);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.8f);
        Gizmos.DrawWireCube(transform.position + (Vector3)hurtOffset, hurtSize);
    }
}
