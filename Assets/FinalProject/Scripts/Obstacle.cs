using UnityEngine;

// Solid area the player can't walk through (tree trunks, rocks, buildings, map edges).
// Adds a BoxCollider2D when the game starts; the red box shows its size in the Scene view.
public class Obstacle : MonoBehaviour
{
    public Vector2 size = new Vector2(1f, 0.5f);
    public Vector2 offset = Vector2.zero;

    void Awake()
    {
        if (GetComponent<Collider2D>() != null) return;
        BoxCollider2D box = gameObject.AddComponent<BoxCollider2D>();
        box.size = size;
        box.offset = offset;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.7f);
        Gizmos.DrawWireCube(transform.TransformPoint(offset), Vector3.Scale(size, transform.lossyScale));
    }
}
