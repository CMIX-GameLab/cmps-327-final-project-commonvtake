using UnityEngine;

// An enemy group in the catacombs. Wanders near its spot, chases the player when close,
// and starts its battle (encounterIndex in the Battle scene's BattleManager) on contact.
public class OverworldEnemy : MonoBehaviour
{
    [Tooltip("Unique id so a defeated enemy stays gone when you come back from battle.")]
    public string enemyId = "enemy";
    [Tooltip("Which encounter in the Battle scene's BattleManager > Encounters list to fight (0 = first).")]
    public int encounterIndex;

    [Header("Movement")]
    public float wanderRadius = 1.5f;
    public float wanderSpeed = 1.2f;
    public float chaseRadius = 3.5f;
    public float chaseSpeed = 2.4f;
    public bool canMove = true;

    [Header("Visuals")]
    public SpriteRenderer spriteRenderer;
    public SpriteAnimator animator;
    [Tooltip("Only for art without direction clips: tick if the sprite faces left by default.")]
    public bool artFacesLeft = false;
    [Tooltip("Tint (e.g. pale green for undead).")]
    public Color tint = Color.white;

    [Header("Contact trigger (local units)")]
    public float triggerRadius = 0.6f;
    public Vector2 triggerOffset = new Vector2(0f, 0.4f);

    Rigidbody2D body;
    Vector3 home;
    Vector3 wanderTarget;
    float waitTimer;
    Transform player;
    Vector2 velocity;
    Vector2 facing = Vector2.down;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        if (body == null) body = gameObject.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.freezeRotation = true;

        CircleCollider2D trigger = gameObject.AddComponent<CircleCollider2D>();
        trigger.isTrigger = true;
        trigger.radius = triggerRadius;
        trigger.offset = triggerOffset;

        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (animator == null) animator = GetComponentInChildren<SpriteAnimator>();
        if (spriteRenderer != null) spriteRenderer.color = tint;
    }

    void Start()
    {
        home = transform.position;
        wanderTarget = home;
        waitTimer = Random.Range(0.5f, 2f);
        PlayerController pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) player = pc.transform;
    }

    void Update()
    {
        velocity = Vector2.zero;
        OverworldManager m = OverworldManager.Instance;
        bool frozen = !canMove || (m != null && (m.IsTransitioning || m.InGracePeriod || m.IsBusy)) || DialogueBox.IsOpen;

        if (!frozen)
        {
            if (player != null && Vector2.Distance(player.position, transform.position) < chaseRadius)
            {
                velocity = ((Vector2)(player.position - transform.position)).normalized * chaseSpeed;
            }
            else
            {
                Vector2 toTarget = wanderTarget - transform.position;
                if (toTarget.magnitude < 0.1f)
                {
                    waitTimer -= Time.deltaTime;
                    if (waitTimer <= 0f)
                    {
                        wanderTarget = home + (Vector3)(Random.insideUnitCircle * wanderRadius);
                        waitTimer = Random.Range(1f, 2.5f);
                    }
                }
                else velocity = toTarget.normalized * wanderSpeed;
            }
        }

        bool moving = velocity.sqrMagnitude > 0.01f;
        if (moving) facing = velocity;
        if (animator != null)
        {
            string dir = "_" + Facing.Name(facing);
            if (animator.Has("Idle" + dir))
                animator.Play((moving ? "Walk" : "Idle") + dir);
            else
            {
                animator.Play(moving ? "Run" : "Idle");
                if (spriteRenderer != null && Mathf.Abs(velocity.x) > 0.01f)
                    spriteRenderer.flipX = artFacesLeft ? velocity.x > 0f : velocity.x < 0f;
            }
        }
    }

    void FixedUpdate()
    {
        if (velocity.sqrMagnitude > 0f) body.MovePosition(body.position + velocity * Time.fixedDeltaTime);
    }

    void OnTriggerEnter2D(Collider2D other) => TryStartBattle(other);
    void OnTriggerStay2D(Collider2D other) => TryStartBattle(other);

    void TryStartBattle(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerController>() == null) return;
        if (DialogueBox.IsOpen) return;
        OverworldManager m = OverworldManager.Instance;
        if (m != null && !m.InGracePeriod && !m.IsBusy) m.StartBattle(this);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 c = Application.isPlaying ? home : transform.position;
        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(c, wanderRadius);
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, chaseRadius);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.TransformPoint(triggerOffset), triggerRadius);
    }
}
