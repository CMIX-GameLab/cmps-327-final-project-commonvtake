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

    [Header("Feet collider (local units)")]
    public Vector2 colliderSize = new Vector2(0.7f, 0.35f);
    public Vector2 colliderOffset = new Vector2(0f, 0.18f);

    Rigidbody2D body;
    Vector2 input;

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

    static Vector2 ReadInput()
    {
        Vector2 v = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
        var k = UnityEngine.InputSystem.Keyboard.current;
        if (k != null)
        {
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1f;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1f;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y -= 1f;
            if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y += 1f;
        }
        var g = UnityEngine.InputSystem.Gamepad.current;
        if (g != null)
        {
            Vector2 stick = g.leftStick.ReadValue();
            if (stick.sqrMagnitude > 0.04f) v = stick;
        }
#else
        v = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
        return v;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.TransformPoint(colliderOffset), Vector3.Scale(colliderSize, transform.lossyScale));
    }
}
