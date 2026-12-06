using UnityEngine;

// Top-down movement for the overworld hero (WASD / arrow keys / gamepad left stick).
// Physics (Rigidbody2D + feet collider) is set up automatically when the game starts.
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 4.5f;
    public bool canMove = true;

    [Header("Visuals")]
    public SpriteRenderer spriteRenderer;
    public SpriteAnimator animator;
    public string idleClip = "Idle";
    public string runClip = "Run";

    [Header("Footsteps")]
    public float footstepInterval = 0.32f;

    [Header("Feet collider (local units)")]
    public Vector2 colliderSize = new Vector2(0.7f, 0.35f);
    public Vector2 colliderOffset = new Vector2(0f, 0.18f);

    Rigidbody2D body;
    Vector2 input;
    float footstepTimer;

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
        input = canMove ? ReadInput() : Vector2.zero;
        if (input.sqrMagnitude > 1f) input.Normalize();

        bool moving = input.sqrMagnitude > 0.01f;
        if (animator != null) animator.Play(moving ? runClip : idleClip);
        if (moving)
        {
            footstepTimer -= Time.deltaTime;
            if (footstepTimer <= 0f) { GameAudio.PlayFootstep(); footstepTimer = footstepInterval; }
        }
        else footstepTimer = 0.05f;
        if (spriteRenderer != null && Mathf.Abs(input.x) > 0.01f) spriteRenderer.flipX = input.x < 0f;
    }

    void FixedUpdate()
    {
        body.linearVelocity = input * moveSpeed;
    }

    public void Freeze()
    {
        canMove = false;
        input = Vector2.zero;
        if (body != null) body.linearVelocity = Vector2.zero;
    }

    // Keys come from Settings > Keybinds (arrow keys and the gamepad always work too).
    static Vector2 ReadInput()
    {
        return GameInput.Move();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.TransformPoint(colliderOffset), Vector3.Scale(colliderSize, transform.lossyScale));
    }
}
