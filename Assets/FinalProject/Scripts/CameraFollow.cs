using UnityEngine;

// Smoothly follows a target and stays inside the map bounds.
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 0.6f, -10f);
    public float smoothTime = 0.15f;
    [Tooltip("World-space rectangle the camera view must stay inside.")]
    public Vector2 boundsMin = new Vector2(-22f, -15f);
    public Vector2 boundsMax = new Vector2(22f, 15f);

    Camera cam;
    Vector3 velocity;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void LateUpdate()
    {
        if (target == null) return;
        Vector3 goal = Clamp(target.position + offset);
        transform.position = Vector3.SmoothDamp(transform.position, goal, ref velocity, smoothTime);
    }

    public void SetBounds(Vector2 min, Vector2 max)
    {
        boundsMin = min;
        boundsMax = max;
    }

    public void SnapToTarget()
    {
        if (target == null) return;
        if (cam == null) cam = GetComponent<Camera>();
        transform.position = Clamp(target.position + offset);
        velocity = Vector3.zero;
    }

    Vector3 Clamp(Vector3 p)
    {
        float h = cam.orthographicSize;
        float w = h * cam.aspect;
        p.x = boundsMax.x - boundsMin.x > 2f * w ? Mathf.Clamp(p.x, boundsMin.x + w, boundsMax.x - w) : (boundsMin.x + boundsMax.x) * 0.5f;
        p.y = boundsMax.y - boundsMin.y > 2f * h ? Mathf.Clamp(p.y, boundsMin.y + h, boundsMax.y - h) : (boundsMin.y + boundsMax.y) * 0.5f;
        p.z = offset.z;
        return p;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 c = new Vector3((boundsMin.x + boundsMax.x) * 0.5f, (boundsMin.y + boundsMax.y) * 0.5f, 0f);
        Gizmos.DrawWireCube(c, new Vector3(boundsMax.x - boundsMin.x, boundsMax.y - boundsMin.y, 0f));
    }
}
