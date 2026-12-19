using UnityEngine;

public class ChaserEnemy : MovingEnemy
{
    [Header("Chaser Physics")]
    [SerializeField] private float maxThrustForce = 4f;
    [SerializeField] private float maxSpeed = 3f;
    [SerializeField] private float maxAcceleration = 8f;
    [SerializeField] private float linearDrag = 0.05f;

    [Header("Seek Behaviour")]
    [SerializeField] private float seekStrength = 2.5f;
    [SerializeField] private float maxAngleOffset = 8f;
    [SerializeField] private float directionUpdateInterval = 0.5f;

    [Header("Formation Behaviour")]
    [SerializeField] private float formationStrength = 6f;
    [SerializeField] private float formationPositionGain = 2f;
    [SerializeField] private float formationCatchupSpeedMultiplier = 1.5f;
    [SerializeField] private float formationDeadZone = 0.1f;
    [SerializeField] private float scatterDuration = 2f;

    [Header("Rotation")]
    [SerializeField] private float turnSpeed = 240f;

    private float currentAngleOffset;
    private float directionTimer;

    private ChaserLeaderEnemy formationLeader;
    private Vector2 formationOffset;

    private bool isScattering;
    private float scatterTimer;
    private Vector2 scatterDirection;

    public bool IsInFormation => formationLeader != null;

    protected override void Start()
    {
        base.Start();

        InitializeFlight(Vector2.zero);

        directionTimer = directionUpdateInterval;
    }

    protected override void HandleBehaviour()
    {
        RefreshTarget();

        if (isScattering)
        {
            scatterTimer -= Time.deltaTime;

            if (scatterTimer <= 0f)
                isScattering = false;

            return;
        }

        if (formationLeader != null)
            return;

        directionTimer -= Time.deltaTime;

        if (directionTimer <= 0f)
        {
            currentAngleOffset = Random.Range(
                -maxAngleOffset,
                maxAngleOffset
            );

            directionTimer = directionUpdateInterval;
        }
    }

    protected override void FixedUpdate()
    {
        Vector2 desiredVelocity = CurrentVelocity;

        float speedLimit = maxSpeed;
        float steeringGain = 0f;

        if (isScattering)
        {
            desiredVelocity = scatterDirection * maxSpeed;
            steeringGain = seekStrength;
        }
        else if (formationLeader != null)
        {
            speedLimit =
                maxSpeed * formationCatchupSpeedMultiplier;

            desiredVelocity = GetFormationVelocity(speedLimit);
            steeringGain = formationStrength;
        }
        else if (target != null)
        {
            Vector2 toPlayer =
                ToroidalWorld.GetShortestDelta(
                    rb.position,
                    target.position
                );

            if (toPlayer.sqrMagnitude > 0.0001f)
            {
                desiredVelocity = EnemyMath2D.Rotate(
                    toPlayer.normalized,
                    currentAngleOffset
                ) * maxSpeed;

                steeringGain = seekStrength;
            }
        }

        MoveFlightByGain(
            desiredVelocity,
            speedLimit,
            maxThrustForce,
            maxAcceleration,
            steeringGain,
            linearDrag
        );

        RotateTowardVelocity();
    }

    // FORMATION MOVEMENT

    private Vector2 GetFormationVelocity(float speedLimit)
    {
        Vector2 positionError =
            ToroidalWorld.GetShortestDelta(
                rb.position,
                GetFormationPosition()
            );

        Vector2 leaderVelocity =
            formationLeader.GetVelocity();

        if (positionError.magnitude <= formationDeadZone)
            return leaderVelocity;

        Vector2 correctionVelocity =
            Vector2.ClampMagnitude(
                positionError * formationPositionGain,
                speedLimit
            );

        return Vector2.ClampMagnitude(
            leaderVelocity + correctionVelocity,
            speedLimit
        );
    }

    private Vector2 GetFormationPosition()
    {
        Vector2 offset =
            formationLeader.transform.TransformDirection(
                formationOffset
            );

        return ToroidalWorld.WrapPosition(
            (Vector2)formationLeader.transform.position + offset
        );
    }

    // FORMATION API

    public void JoinFormation(
        ChaserLeaderEnemy leader,
        Vector2 localOffset)
    {
        if (leader == null)
            return;

        formationLeader = leader;
        formationOffset = localOffset;

        isScattering = false;
        currentAngleOffset = 0f;
    }

    public void LeaveFormation()
    {
        formationLeader = null;
        formationOffset = Vector2.zero;
    }

    public void OnFormationLeaderDestroyed(
        Vector2 leaderPosition)
    {
        LeaveFormation();

        Vector2 away = ToroidalWorld.GetShortestDelta(
            leaderPosition,
            rb.position
        );

        if (away.sqrMagnitude <= 0.001f)
            away = Random.insideUnitCircle.normalized;
        else
            away.Normalize();

        scatterDirection = EnemyMath2D.Rotate(
            away,
            Random.Range(-60f, 60f)
        ).normalized;

        scatterTimer = scatterDuration;
        isScattering = true;
    }

    private void RotateTowardVelocity()
    {
        if (CurrentVelocity.sqrMagnitude < 0.001f)
            return;

        float targetAngle =
            EnemyMath2D.AngleFromDirection(CurrentVelocity) - 90f;

        rb.MoveRotation(
            Mathf.MoveTowardsAngle(
                rb.rotation,
                targetAngle,
                turnSpeed * Time.fixedDeltaTime
            )
        );
    }

    // Compatibility with existing derived Chasers.
    protected Vector2 RotateVector(Vector2 vector, float angle)
    {
        return EnemyMath2D.Rotate(vector, angle);
    }

    protected override void OnCollisionEnter2D(
        Collision2D collision)
    {
        PlayerHealth playerHealth =
            collision.gameObject
            .GetComponentInParent<PlayerHealth>();

        if (playerHealth == null || currentHealth <= 0)
            return;

        playerHealth.TakeDamage(contactDamage);
        Die();
    }

    // Existing formation and physics API.

    public Vector2 GetVelocity() => CurrentVelocity;
    public Vector2 GetAcceleration() => CurrentAcceleration;
    public Vector2 GetMomentum() => CurrentMomentum;
}