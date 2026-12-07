using UnityEngine;

// Top-down movement for the hero (keys from Settings > Keybinds, arrow keys, gamepad stick / d-pad).
// Walks in 4 directions using the Gumdrop clips (Idle_S/E/N/W, Walk_S/E/N/W), talks to / searches
// the nearest Interactable with Confirm, and gets hurt by traps.
// Physics (Rigidbody2D + feet collider) is set up automatically when the game starts.
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 4f;
    [Tooltip("Speed multiplier while the Sprint key (default Left Shift, gamepad B / triggers) is held.")]
    public float sprintMultiplier = 1.75f;
    public bool canMove = true;

    [Header("Visuals")]
    public SpriteRenderer spriteRenderer;
    public SpriteAnimator animator;
    public string idlePrefix = "Idle";
    public string walkPrefix = "Walk";
    [Tooltip("Clip prefix used while sprinting (falls back to the walk clips if missing).")]
    public string runPrefix = "Run";

    [Header("Footsteps")]
    public float footstepInterval = 0.34f;

    [Header("Feet collider (local units)")]
    public Vector2 colliderSize = new Vector2(0.7f, 0.35f);
    public Vector2 colliderOffset = new Vector2(0f, 0.18f);

    [Header("Traps")]
    public float hurtCooldown = 0.9f;
    public float knockback = 2.5f;

    Rigidbody2D body;
    Vector2 input;
    Vector2 facing = Vector2.up;
    Vector2 push;
    float footstepTimer;
    float hurtTimer;
    Interactable focus;
    bool sprinting;

    public bool IsSprinting => sprinting;

    public Vector2 FacingDir => facing;

    // Menus / dialogue call this when they close, so the same button press doesn't also talk to someone.
    static int inputBlockedUntil = -1;
    public static void BlockInput() => inputBlockedUntil = Time.frameCount + 1;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        if (body == null) body = gameObject.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        if (GetComponent<Collider2D>() == null)
        {
            BoxCollider2D box = gameObject.AddComponent<BoxCollider2D>();
            box.size = colliderSize;
            box.offset = colliderOffset;
        }
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (animator == null) animator = GetComponentInChildren<SpriteAnimator>();
    }

    void Update()
    {
        if (Time.timeScale == 0f) return; // paused
        bool busy = DialogueBox.IsOpen || (OverworldManager.Instance != null && OverworldManager.Instance.IsBusy);
        input = canMove && !busy ? GameInput.Move() : Vector2.zero;
        if (input.sqrMagnitude > 1f) input.Normalize();

        bool moving = input.sqrMagnitude > 0.01f;
        sprinting = moving && GameInput.SprintHeld();
        if (moving) facing = Facing.Snap(input);
        if (animator != null)
        {
            string dir = "_" + Facing.Name(facing);
            if (!moving) animator.Play(idlePrefix + dir);
            else if (!sprinting || !animator.Play(runPrefix + dir)) animator.Play(walkPrefix + dir);
        }
        if (moving)
        {
            footstepTimer -= Time.deltaTime;
            if (footstepTimer <= 0f) { GameAudio.PlayFootstep(); footstepTimer = footstepInterval * (sprinting ? 0.62f : 1f); }
        }
        else footstepTimer = 0.05f;

        if (hurtTimer > 0f)
        {
            hurtTimer -= Time.deltaTime;
            if (spriteRenderer != null)
                spriteRenderer.color = hurtTimer > 0f && Mathf.Repeat(hurtTimer, 0.16f) > 0.08f ? new Color(1f, 0.45f, 0.45f, 1f) : Color.white;
        }
        push = Vector2.MoveTowards(push, Vector2.zero, 12f * Time.deltaTime);

        UpdateInteraction(busy);
    }

    void UpdateInteraction(bool busy)
    {
        Interactable best = null;
        if (canMove && !busy)
        {
            float bestScore = float.MaxValue;
            Vector2 p = transform.position;
            foreach (Interactable i in Interactable.All)
            {
                if (i == null || !i.CanInteract) continue;
                Vector2 to = (Vector2)i.ReachPoint - p;
                float d = to.magnitude;
                if (d > i.radius) continue;
                // Prefer things in front of the player.
                float score = d - Vector2.Dot(to.normalized, facing) * 0.5f;
                if (score < bestScore) { bestScore = score; best = i; }
            }
        }
        if (best != focus)
        {
            focus = best;
            InteractionPromptUI.Show(focus);
        }
        if (focus != null && Time.frameCount > inputBlockedUntil && GameInput.ConfirmPressed())
        {
            Interactable target = focus;
            focus = null;
            InteractionPromptUI.Show(null);
            target.Interact(this);
        }
    }

    void FixedUpdate()
    {
        body.linearVelocity = input * moveSpeed * (sprinting ? sprintMultiplier : 1f) + push;
    }

    public void Face(Vector2 dir)
    {
        facing = Facing.Snap(dir);
        if (animator != null) animator.Play(idlePrefix + "_" + Facing.Name(facing), true);
    }

    public void Freeze()
    {
        canMove = false;
        input = Vector2.zero;
        push = Vector2.zero;
        if (body != null) body.linearVelocity = Vector2.zero;
        InteractionPromptUI.Show(null);
        focus = null;
    }

    // Trap damage: each hero loses a share of max HP (never below 1), with a knock-back and red flash.
    public void Hurt(int percent, Vector2 away)
    {
        if (hurtTimer > 0f) return;
        hurtTimer = hurtCooldown;
        OverworldManager m = OverworldManager.Instance;
        PartyRoster roster = m != null ? m.roster : null;
        if (roster != null)
        {
            roster.EnsureSession();
            for (int i = 0; i < roster.heroes.Count; i++)
            {
                if (GameSession.heroHP[i] <= 0) continue;
                int dmg = Mathf.Max(1, roster.heroes[i].maxHP * percent / 100);
                GameSession.heroHP[i] = Mathf.Max(1, GameSession.heroHP[i] - dmg);
            }
        }
        push = (away.sqrMagnitude > 0.001f ? away.normalized : -facing) * knockback;
        GameAudio.Play(a => a.attackHit);
        if (m != null) m.ShakeCamera(0.12f);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.TransformPoint(colliderOffset), Vector3.Scale(colliderSize, transform.lossyScale));
    }
}
