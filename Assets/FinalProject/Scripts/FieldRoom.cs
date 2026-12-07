using UnityEngine;

// One room of the dungeon. The camera stays inside its bounds while the player is in it,
// and its name shows briefly when you enter.
public class FieldRoom : MonoBehaviour
{
    public string roomName = "Room";
    [Tooltip("World-space rectangle of the room (camera bounds).")]
    public Vector2 boundsMin = new Vector2(-10f, -6f);
    public Vector2 boundsMax = new Vector2(10f, 6f);

    public bool Contains(Vector2 p) => p.x >= boundsMin.x && p.x <= boundsMax.x && p.y >= boundsMin.y && p.y <= boundsMax.y;

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.4f, 1f, 0.5f, 0.5f);
        Vector3 c = new Vector3((boundsMin.x + boundsMax.x) * 0.5f, (boundsMin.y + boundsMax.y) * 0.5f, 0f);
        Gizmos.DrawWireCube(c, new Vector3(boundsMax.x - boundsMin.x, boundsMax.y - boundsMin.y, 0f));
    }
}
