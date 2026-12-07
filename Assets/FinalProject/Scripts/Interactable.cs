using System.Collections.Generic;
using UnityEngine;

// Something the player can walk up to and press Confirm on (people, coffins, doors, inscriptions).
// A button prompt with the verb ("Talk", "Search", "Enter"...) appears above it when the player is close.
public abstract class Interactable : MonoBehaviour
{
    public static readonly List<Interactable> All = new List<Interactable>();

    [Tooltip("Word shown next to the button prompt.")]
    public string verb = "Check";
    [Tooltip("How close (in tiles) the player must be.")]
    public float radius = 1.3f;
    [Tooltip("Where the prompt floats, relative to this object.")]
    public Vector2 promptOffset = new Vector2(0f, 2.2f);
    [Tooltip("Centre of the reach circle, relative to this object.")]
    public Vector2 reachOffset = Vector2.zero;

    public virtual bool CanInteract => isActiveAndEnabled;
    public Vector3 PromptPoint => transform.position + (Vector3)promptOffset;
    public Vector3 ReachPoint => transform.position + (Vector3)reachOffset;

    protected virtual void OnEnable() { if (!All.Contains(this)) All.Add(this); }
    protected virtual void OnDisable() { All.Remove(this); }

    public abstract void Interact(PlayerController player);

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.7f);
        Gizmos.DrawWireSphere(ReachPoint, radius);
        Gizmos.DrawWireCube(PromptPoint, new Vector3(0.5f, 0.5f, 0f));
    }

    // Shared helpers for flags kept in GameSession (and saved).
    protected static bool Has(string flag) => string.IsNullOrEmpty(flag) || GameSession.HasFlag(flag);
}
