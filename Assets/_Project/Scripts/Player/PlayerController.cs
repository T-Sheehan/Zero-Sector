using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PlayerStats))]
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform visual;
    [SerializeField] private Transform firePoint;
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private Transform projectileParent;

    [Header("Movement Physics")]
    [SerializeField] private float mass = 1f;
    [SerializeField] private float thrustForce = 5f;
    [SerializeField] private float initialSpeed = 1.5f;
    [SerializeField] private float maxAcceleration = 8f;
    [SerializeField] private float maxSpeed = 8f;

    // Physics state
    private Vector2 velocity;
    private Vector2 acceleration;
    private Vector2 momentum;
    private Vector2 netForce;
    private Vector2 pendingExternalForce;

    // Components
    private Rigidbody2D rb;
    private PlayerStats stats;

    // Movement
    private Vector2 moveInput;
    private Vector2 moveDirection = Vector2.down;

    // Cooldowns
    private float fireCooldownTimer;
    private float dashCooldownTimer;

    public bool IsThrusting => moveInput.sqrMagnitude > 0.000001f;

    public Vector2 MovementDirection => moveDirection;

    public Vector2 AimOrigin =>
        firePoint != null
            ? (Vector2)firePoint.position
            : (Vector2)transform.position;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        stats = GetComponent<PlayerStats>();

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.useFullKinematicContacts = true;
    }

    private void Start()
    {
        velocity = moveDirection * initialSpeed;

        UpdateMomentum();
        RotateVisual(moveDirection);
    }

    private void Update()
    {
        fireCooldownTimer = Mathf.Max(
            0f, fireCooldownTimer - Time.deltaTime
        );

        dashCooldownTimer = Mathf.Max(
            0f, dashCooldownTimer - Time.deltaTime
        );
    }

    // ============================================================
    // MOVEMENT INPUT
    // ============================================================

    public void SetMovementInput(Vector2 input)
    {
        moveInput = Vector2.ClampMagnitude(input, 1f);

        if (moveInput.sqrMagnitude > 0.001f)
        {
            moveDirection = moveInput.normalized;
        }
    }

    // ============================================================
    // PHYSICS
    // ============================================================

    private void FixedUpdate()
    {
        netForce = pendingExternalForce;
        pendingExternalForce = Vector2.zero;

        CalculateThrust();
        IntegratePhysics(Time.fixedDeltaTime);
    }

    private void CalculateThrust()
    {
        if (moveInput.sqrMagnitude <= 0.000001f)
            return;

        // Scale thrust according to input strength.
        Vector2 thrust = moveInput * thrustForce;

        // Combine thrust with environmental forces.
        netForce += thrust;

        RotateVisual(moveDirection);
    }

    public void AddExternalForce(Vector2 force)
    {
        pendingExternalForce += force;
    }

    public void ApplyImpulse(Vector2 impulse)
    {
        // J = delta p
        // delta v = J / m
        float safeMass = Mathf.Max(mass, 0.001f);

        velocity += impulse / safeMass;

        velocity = Vector2.ClampMagnitude(
            velocity,
            maxSpeed
        );

        UpdateMomentum();
    }

    private void IntegratePhysics(float deltaTime)
    {
        float safeMass = Mathf.Max(mass, 0.001f);

        // Newton's second law: a = F / m
        acceleration = netForce / safeMass;

        acceleration = Vector2.ClampMagnitude(
            acceleration,
            maxAcceleration
        );

        // Velocity integration: v = v + a * dt
        velocity += acceleration * deltaTime;

        velocity = Vector2.ClampMagnitude(
            velocity,
            maxSpeed
        );

        // Environmental drag
        velocity = NebulaZone.ApplyDrag(
            rb.position,
            velocity,
            deltaTime
        );

        UpdateMomentum();

        // Position integration: x = x + v * dt
        rb.MovePosition(
            rb.position + velocity * deltaTime
        );
    }

    private void UpdateMomentum()
    {
        // p = mv
        momentum = mass * velocity;
    }

    // ============================================================
    // DASH
    // ============================================================

    public void TryDash()
    {
        if (!isActiveAndEnabled ||
            Time.timeScale == 0f ||
            dashCooldownTimer > 0f)
        {
            return;
        }

        Vector2 dashDirection = moveDirection;

        // Apply a physical impulse instead of replacing velocity.
        Vector2 dashImpulse =
            dashDirection * stats.DashSpeed * mass;

        ApplyImpulse(dashImpulse);

        AudioManager.Instance?.PlayPlayerDash();

        dashCooldownTimer = stats.DashCooldown;
    }

    // ============================================================
    // SHOOTING
    // ============================================================

    public void TryFire(Vector2 direction)
    {
        if (!isActiveAndEnabled ||
            Time.timeScale == 0f ||
            direction.sqrMagnitude < 0.000001f ||
            fireCooldownTimer > 0f ||
            bulletPrefab == null ||
            firePoint == null)
        {
            return;
        }

        GameObject projectileObject = Instantiate(
            bulletPrefab,
            firePoint.position,
            Quaternion.identity,
            projectileParent
        );

        Projectile projectile = projectileObject.GetComponent<Projectile>();

        AudioManager.Instance?.PlayPlayerShoot();

        if (projectile != null)
        {
            projectile.Initialize(direction.normalized);
        }
        else
        {
            Destroy(projectileObject);
        }

        fireCooldownTimer = stats.FireCooldown;
    }

    // ============================================================
    // VISUAL ROTATION
    // ============================================================

    private void RotateVisual(Vector2 direction)
    {
        float angle = Mathf.Atan2(
            direction.y,
            direction.x
        ) * Mathf.Rad2Deg;

        Quaternion rotation = Quaternion.Euler(
            0f,
            0f,
            angle + 90f
        );

        if (visual != null)
            visual.rotation = rotation;

        if (firePoint != null)
            firePoint.rotation = rotation;
    }

    // ============================================================
    // PUBLIC PHYSICS DATA
    // ============================================================

    public Vector2 GetVelocity() => velocity;

    public Vector2 GetAcceleration() => acceleration;

    public Vector2 GetMomentum() => momentum;

    public float GetMass() => mass;

    public float GetMaxSpeed() => maxSpeed;
}