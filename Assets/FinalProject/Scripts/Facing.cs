using UnityEngine;

// Turns a direction into the S / E / N / W suffix used by the Gumdrop animation clips (Idle_S, Walk_E...).
public static class Facing
{
    public static string Name(Vector2 d)
    {
        if (d.sqrMagnitude < 0.0001f) return "S";
        if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) return d.x > 0f ? "E" : "W";
        return d.y > 0f ? "N" : "S";
    }

    public static Vector2 Snap(Vector2 d)
    {
        if (d.sqrMagnitude < 0.0001f) return Vector2.down;
        if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) return new Vector2(Mathf.Sign(d.x), 0f);
        return new Vector2(0f, Mathf.Sign(d.y));
    }
}
