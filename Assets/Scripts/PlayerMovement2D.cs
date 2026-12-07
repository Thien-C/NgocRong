using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement2D : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 4.6f;
    [SerializeField] private float jumpForce = 9.2f;
    [SerializeField] private float flyHorizontalSpeed = 5.8f;
    [SerializeField] private float flyRiseSpeed = 4.5f;
    [SerializeField] private float flyHoverPauseDuration = 0.65f;
    [SerializeField] private float baseGravityScale = 2.6f;
    [SerializeField] private float flyKiCostPerSecond = 6f;

    private Rigidbody2D body;
    private SpriteRenderer spriteRenderer;
    private Collider2D playerCollider;
    private PlayerStats2D stats;
    private SpriteRenderer mapBoundsRenderer;

    private float moveInputX;
    private bool jumpRequested;
    private bool flyHeld;
    private bool movementLocked;
    private bool bossHitMotionActive;
    private float flyHoverGraceRemaining;

    public bool Grounded { get; private set; } = true;
    public bool IsFlying { get; private set; }
    public float FacingDirection { get; private set; } = 1f;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.freezeRotation = true;
        body.gravityScale = baseGravityScale;
        spriteRenderer = GetComponent<SpriteRenderer>();
        playerCollider = GetComponent<Collider2D>();
        stats = GetComponent<PlayerStats2D>();
    }

    private void Start()
    {
        mapBoundsRenderer = MapSceneHelper2D.FindActiveMapBoundsRenderer();
    }

    public void SetMovementLocked(bool locked)
    {
        movementLocked = locked;
    }

    public void SetInput(float horizontal, bool jumpPressed, bool isFlyHeld)
    {
        if (movementLocked)
        {
            moveInputX = 0f;
            jumpRequested = false;
            flyHeld = false;
            StopFlying();
            return;
        }

        moveInputX = horizontal;
        flyHeld = isFlyHeld;

        if (Mathf.Abs(horizontal) > 0.01f)
            ApplyFacing(Mathf.Sign(horizontal));

        if (jumpPressed && Grounded && !isFlyHeld)
            jumpRequested = true;

        UpdateFlyState();
    }

    private void ApplyFacing(float dir)
    {
        FacingDirection = dir;
        if (spriteRenderer != null)
            spriteRenderer.flipX = FacingDirection < 0f;
    }

    private void UpdateFlyState()
    {
        bool hasKi = stats == null || stats.CurrentKi > 0.2f;

        if (flyHeld && hasKi)
        {
            IsFlying = true;
            flyHoverGraceRemaining = flyHoverPauseDuration;
            Grounded = false;
            jumpRequested = false;
            body.gravityScale = 0f;

            if (stats != null)
            {
                stats.DrainKiContinuous(flyKiCostPerSecond * Time.deltaTime);
                if (stats.CurrentKi <= 0.1f)
                    StopFlying();
            }
            return;
        }

        if (IsFlying && hasKi)
        {
            bool movingHorizontally = Mathf.Abs(moveInputX) > 0.01f;
            if (movingHorizontally)
            {
                // Keep hover grace refreshed while flying sideways so changing direction mid-air won't drop.
                flyHoverGraceRemaining = flyHoverPauseDuration;
                body.gravityScale = 0f;
                if (stats != null)
                {
                    stats.DrainKiContinuous(flyKiCostPerSecond * 0.5f * Time.deltaTime);
                    if (stats.CurrentKi <= 0.1f)
                        StopFlying();
                }
                return;
            }

            if (flyHoverGraceRemaining > 0f)
            {
                flyHoverGraceRemaining = Mathf.Max(0f, flyHoverGraceRemaining - Time.deltaTime);
                body.gravityScale = 0f;
                return;
            }
        }

        StopFlying();
    }

    public void StopFlying()
    {
        IsFlying = false;
        flyHoverGraceRemaining = 0f;
        if (body != null)
            body.gravityScale = baseGravityScale;
    }

    public void BeginBossHitMotion(Vector2 velocity)
    {
        StopFlying();
        bossHitMotionActive = true;
        if (body != null)
            body.linearVelocity = velocity;
    }

    public void EndBossHitMotion()
    {
        bossHitMotionActive = false;
        if (body != null)
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
    }

    private void FixedUpdate()
    {
        RefreshGrounded();

        if (movementLocked)
        {
            if (bossHitMotionActive)
            {
                if (Grounded && body.linearVelocity.y <= 0.15f)
                    body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                return;
            }
            body.linearVelocity = IsFlying ? Vector2.zero : new Vector2(0f, body.linearVelocity.y);
            return;
        }

        if (IsFlying)
        {
            body.gravityScale = 0f;
            float rise = 0f;
            if (flyHeld)
            {
                rise = flyRiseSpeed;
                if (mapBoundsRenderer != null && transform.position.y >= mapBoundsRenderer.bounds.max.y - 1.2f)
                    rise = 0f;
            }

            body.linearVelocity = new Vector2(moveInputX * flyHorizontalSpeed, rise);
            return;
        }

        body.gravityScale = baseGravityScale;
        if (jumpRequested)
        {
            body.linearVelocity = new Vector2(body.linearVelocity.x, jumpForce);
            Grounded = false;
            jumpRequested = false;
        }

        body.linearVelocity = new Vector2(moveInputX * moveSpeed, body.linearVelocity.y);
    }

    private void RefreshGrounded()
    {
        if (playerCollider == null)
            return;

        Bounds bounds = playerCollider.bounds;
        Vector2 origin = new Vector2(bounds.center.x, bounds.min.y + 0.04f);
        Vector2 size = new Vector2(Mathf.Max(0.1f, bounds.size.x * 0.7f), 0.06f);
        RaycastHit2D[] hits = Physics2D.BoxCastAll(origin, size, 0f, Vector2.down, 0.1f);

        bool foundGround = false;
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || hit.collider == playerCollider || hit.collider.isTrigger)
                continue;
            if (hit.normal.y > 0.5f)
            {
                foundGround = true;
                break;
            }
        }
        Grounded = !IsFlying && foundGround && body.linearVelocity.y <= 0.15f;
    }
}
