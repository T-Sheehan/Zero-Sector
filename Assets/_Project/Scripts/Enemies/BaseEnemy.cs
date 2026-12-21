using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public abstract class BaseEnemy : MonoBehaviour
{
    [Header("Enemy Stats")]
    [SerializeField] protected int maxHealth = 3;
    [SerializeField] protected int contactDamage = 1;
    [SerializeField] protected float damageCooldown = 0.5f;
    [SerializeField] protected int scoreValue = 100;

    [Header("Enemy Physics")]
    [SerializeField] protected float physicsMass = 2f;

    [Header("Hazard Navigation")]
    [SerializeField] protected bool avoidGravityHazards = true;
    [SerializeField] private float navigationPredictionTime = 2f;
    [SerializeField] private int navigationPredictionSteps = 10;
    [SerializeField] private float navigationClearance = 0.25f;

    [Header("References")]
    [SerializeField] protected Transform visual;
    [SerializeField] protected Transform target;
    [SerializeField] protected GameObject explosionPrefab;

    [Header("Hit Flash")]
    [SerializeField] private float hitFlashDuration = 0.08f;
    [SerializeField] private Color hitFlashColor = Color.white;

    protected Rigidbody2D rb;
    protected int currentHealth;
    protected float damageTimer;

    private SpriteRenderer spriteRenderer;
    private Color normalColor;
    private float hitFlashTimer;
    private bool isDead;

    private float targetSearchTimer;
    private Transform cachedTarget;
    private PlayerController playerController;

    private Vector2 pendingExternalForce;

    private readonly GravityNavigation2D navigation =
        new GravityNavigation2D();

    protected bool IsAvoidingHazard { get; private set; }

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        currentHealth = maxHealth;

        if (visual != null)
            spriteRenderer = visual.GetComponent<SpriteRenderer>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (spriteRenderer != null)
            normalColor = spriteRenderer.color;
    }

    protected virtual void Start()
    {
        FindTarget();
    }

    protected virtual void Update()
    {
        if (isDead)
            return;

        damageTimer = Mathf.Max(
            0f,
            damageTimer - Time.deltaTime
        );

        UpdateHitFlash();
        HandleBehaviour();
    }

    protected abstract void HandleBehaviour();

    protected virtual void FixedUpdate() { }

    protected void ConfigureKinematicBody()
    {
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.useFullKinematicContacts = true;
    }

    // TARGET ACQUISITION

    protected virtual void FindTarget()
    {
        if (target != null)
            return;

        PlayerController player =
            FindAnyObjectByType<PlayerController>();

        if (player != null)
            target = player.transform;
    }

    protected bool RefreshTarget()
    {
        if (target != null)
            return true;

        targetSearchTimer -= Time.deltaTime;

        if (targetSearchTimer <= 0f)
        {
            targetSearchTimer = 0.5f;
            FindTarget();
        }

        return target != null;
    }

    protected Vector2 GetTargetVelocity()
    {
        if (target == null)
            return Vector2.zero;

        if (cachedTarget != target ||
            playerController == null)
        {
            cachedTarget = target;

            playerController =
                target.GetComponentInParent<PlayerController>();
        }

        return playerController != null
            ? playerController.GetVelocity()
            : Vector2.zero;
    }

    // HEALTH AND DAMAGE

    public virtual void TakeDamage(int damage)
    {
        if (isDead || damage <= 0)
            return;

        currentHealth -= damage;

        FlashHit();

        if (currentHealth <= 0)
            Die();
    }

    protected virtual void Die()
    {
        if (isDead)
            return;

        isDead = true;
        currentHealth = 0;

        if (explosionPrefab != null)
        {
            Instantiate(
                explosionPrefab,
                transform.position,
                Quaternion.identity
            );
        }

        AudioManager.Instance?.PlayEnemyExplosion();


        if (ScoreManager.Instance != null)
            ScoreManager.Instance.AddScore(scoreValue);

        Destroy(gameObject);
    }

    private void FlashHit()
    {
        if (spriteRenderer == null)
            return;

        spriteRenderer.color = hitFlashColor;
        hitFlashTimer = hitFlashDuration;
    }

    private void UpdateHitFlash()
    {
        if (spriteRenderer == null || hitFlashTimer <= 0f)
            return;

        hitFlashTimer -= Time.deltaTime;

        if (hitFlashTimer <= 0f)
            spriteRenderer.color = normalColor;
    }

    // EXTERNAL FORCES

    public void AddExternalForce(Vector2 force)
    {
        pendingExternalForce += force;
    }

    protected Vector2 ConsumeExternalForces()
    {
        Vector2 force = pendingExternalForce;
        pendingExternalForce = Vector2.zero;

        return force;
    }

    // Retained for compatibility with any older effectors.
    public void ApplyInverseSquareGravity(
        Vector2 gravitySourcePosition,
        float gravitySourceMass,
        float gravityConstant,
        float minimumDistance)
    {
        Vector2 displacement =
            ToroidalWorld.GetShortestDelta(
                rb.position,
                gravitySourcePosition
            );

        float distance = displacement.magnitude;

        if (distance <= 0.0001f)
            return;

        float safeDistance = Mathf.Max(
            distance,
            minimumDistance,
            0.001f
        );

        float force =
            gravityConstant * gravitySourceMass * physicsMass /
            (safeDistance * safeDistance);

        AddExternalForce(displacement.normalized * force);
    }

    // NAVIGATION

    protected Vector2 GetSafeDesiredVelocity(
        Vector2 currentVelocity,
        Vector2 desiredVelocity,
        float maximumSpeed,
        float maximumThrust,
        float maximumAcceleration,
        float responseTime)
    {
        if (!avoidGravityHazards)
        {
            IsAvoidingHazard = false;
            return desiredVelocity;
        }

        Vector2 safeVelocity =
            navigation.CalculateSafeVelocity(
                rb.position,
                currentVelocity,
                desiredVelocity,
                maximumSpeed,
                maximumThrust,
                maximumAcceleration,
                physicsMass,
                responseTime,
                navigationPredictionTime,
                navigationPredictionSteps,
                navigationClearance,
                out bool avoiding
            );

        IsAvoidingHazard = avoiding;

        return safeVelocity;
    }

    protected void ResetHazardAvoidance()
    {
        IsAvoidingHazard = false;
    }

    // CONTACT DAMAGE

    protected virtual void OnCollisionEnter2D(
        Collision2D collision)
    {
        if (isDead || damageTimer > 0f)
            return;

        PlayerHealth playerHealth =
            collision.gameObject
            .GetComponentInParent<PlayerHealth>();

        if (playerHealth == null)
            return;

        playerHealth.TakeDamage(contactDamage);
        damageTimer = damageCooldown;
    }

    // SHARED DEBUGGING

    protected void DrawWrappedPoint(
        Vector2 point,
        Color color)
    {
        Vector2 localPoint =
            (Vector2)transform.position +
            ToroidalWorld.GetShortestDelta(
                transform.position,
                point
            );

        Gizmos.color = color;
        Gizmos.DrawLine(transform.position, localPoint);
        Gizmos.DrawWireSphere(localPoint, 0.15f);
    }

    // PUBLIC DATA

    public float GetMass() => physicsMass;
    public int GetCurrentHealth() => currentHealth;
    public int GetMaxHealth() => maxHealth;
    public int GetScoreValue() => scoreValue;
}