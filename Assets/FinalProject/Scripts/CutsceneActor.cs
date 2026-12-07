using System.Collections;
using UnityEngine;

// A character the cutscene can walk around and turn (uses Walk_S/E/N/W and Idle_S/E/N/W clips).
public class CutsceneActor : MonoBehaviour
{
    public SpriteAnimator animator;
    public float walkSpeed = 2.4f;
    public Vector2 facing = Vector2.down;

    void Start() => Face(facing);

    public void Face(Vector2 dir)
    {
        if (dir.sqrMagnitude > 0.0001f) facing = dir;
        if (animator != null) animator.Play("Idle_" + Facing.Name(facing));
    }

    public IEnumerator WalkTo(Vector3 goal)
    {
        goal.z = transform.position.z;
        Vector2 d = goal - transform.position;
        if (d.sqrMagnitude > 0.0001f)
        {
            facing = d;
            if (animator != null) animator.Play("Walk_" + Facing.Name(d));
        }
        while ((goal - transform.position).sqrMagnitude > 0.0004f)
        {
            transform.position = Vector3.MoveTowards(transform.position, goal, walkSpeed * Time.deltaTime);
            yield return null;
        }
        transform.position = goal;
        Face(facing);
    }
}
