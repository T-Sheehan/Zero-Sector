using UnityEngine;

public class TurretEnemy : BaseEnemy
{
    public enum TurretState
    {
        Scanning,
        Aiming,
        Cooldown
    }

    [Header("State Machine")]
    [SerializeField] private TurretState currentState;

    [Header("Turret References")]
    [SerializeField] private TwoBoneIK2D armIK;
    [SerializeField] private Transform muzzlePivot;
    [SerializeField] private Transform firePoint;
    [SerializeField] private Projectile enemyProjectilePrefab;
    [SerializeField] private Transform projectileParent;

    [Header("Detection")]
    [SerializeField] private float detectionRadius = 8f;

    [Header("Arm Movement")]
    [SerializeField] private float scanSpeed = 45f;
    [SerializeField] private float armTurnSpeed = 180f;
    [SerializeField] private float barrelTurnSpeed = 240f;
    [SerializeField] private float reachChangeSpeed = 2f;

    [Range(0.1f, 0.9f)]
    [SerializeField] private float idleReach = 0.5f;

    [Range(0.1f, 0.9f)]
    [SerializeField] private float minimumAttackReach = 0.55f;

    [Range(0.1f, 0.99f)]
    [SerializeField] private float maximumAttackReach = 0.95f;

    [Header("Dynamic Arm Reach")]
    [SerializeField] private float minimumTrackingDistance = 1f;
    [SerializeField] private float maximumTrackingDistance = 6f;

    [SerializeField]
    private AnimationCurve reachCurve =
        AnimationCurve.Linear(0f, 0f, 1f, 1f);

    [Header("Combat")]
    [SerializeField] private float fireCooldown = 1.5f;
    [SerializeField] private float aimTolerance = 5f;
    [SerializeField] private float maximumPredictionTime = 1.5f;

    private float cooldownTimer;
    private float currentArmAngle;
    private float currentBarrelAngle;
    private float currentReach;

    private Vector2 predictedTargetPosition;

    protected override void Start()
    {
        base.Start();

        ConfigureKinematicBody();

        if (armIK == null ||
            !armIK.IsConfigured ||
            muzzlePivot == null ||
            firePoint == null ||
            enemyProjectilePrefab == null)
        {
            Debug.LogError(
                "Turret enemy references are incomplete.",
                this
            );

            enabled = false;
            return;
        }

        currentArmAngle = EnemyMath2D.AngleFromDirection(
            (Vector2)muzzlePivot.position - armIK.RootPosition
        );

        currentBarrelAngle = muzzlePivot.eulerAngles.z;
        currentReach = idleReach;

        currentState = TurretState.Scanning;
    }

    // STATE MACHINE

    protected override void HandleBehaviour()
    {
        float dt = Time.deltaTime;

        cooldownTimer = Mathf.Max(
            0f,
            cooldownTimer - dt
        );

        RefreshTarget();

        bool playerWithinRange =
            target != null &&
            ToroidalWorld.Distance(
                transform.position,
                target.position
            ) <= detectionRadius;

        if (!playerWithinRange)
        {
            currentState = TurretState.Scanning;
        }
        else if (currentState == TurretState.Scanning)
        {
            currentState = cooldownTimer > 0f
                ? TurretState.Cooldown
                : TurretState.Aiming;
        }

        switch (currentState)
        {
            case TurretState.Scanning:
                HandleScanning(dt);
                break;

            case TurretState.Aiming:
                TrackPlayer(dt);

                if (cooldownTimer <= 0f && TryFire())
                {
                    cooldownTimer = fireCooldown;
                    currentState = TurretState.Cooldown;
                }
                break;

            case TurretState.Cooldown:
                TrackPlayer(dt);

                if (cooldownTimer <= 0f)
                    currentState = TurretState.Aiming;
                break;
        }
    }

    private void HandleScanning(float dt)
    {
        currentArmAngle = Mathf.Repeat(
            currentArmAngle + scanSpeed * dt,
            360f
        );

        UpdateArm(currentArmAngle, idleReach, dt);
        RotateBarrel(currentArmAngle, dt);
    }

    // TARGET TRACKING

    private void TrackPlayer(float dt)
    {
        predictedTargetPosition = PredictPlayerPosition();

        Vector2 direction =
            ToroidalWorld.GetShortestDelta(
                armIK.RootPosition,
                predictedTargetPosition
            );

        float desiredAngle =
            EnemyMath2D.AngleFromDirection(direction);

        float distance = ToroidalWorld.Distance(
            armIK.RootPosition,
            target.position
        );

        float reachPercent = Mathf.InverseLerp(
            minimumTrackingDistance,
            maximumTrackingDistance,
            distance
        );

        reachPercent = Mathf.Clamp01(
            reachCurve.Evaluate(reachPercent)
        );

        float desiredReach = Mathf.Lerp(
            minimumAttackReach,
            maximumAttackReach,
            reachPercent
        );

        UpdateArm(desiredAngle, desiredReach, dt);

        predictedTargetPosition = PredictPlayerPosition();

        Vector2 aimDirection =
            ToroidalWorld.GetShortestDelta(
                muzzlePivot.position,
                predictedTargetPosition
            );

        RotateBarrel(
            EnemyMath2D.AngleFromDirection(aimDirection),
            dt
        );
    }

    private Vector2 PredictPlayerPosition()
    {
        return EnemyMath2D.PredictInterceptPosition(
            firePoint.position,
            target.position,
            GetTargetVelocity(),
            enemyProjectilePrefab.GetLaunchSpeed(),
            maximumPredictionTime
        );
    }

    // INVERSE KINEMATICS

    private void UpdateArm(
        float desiredAngle,
        float desiredReach,
        float dt)
    {
        currentArmAngle = Mathf.MoveTowardsAngle(
            currentArmAngle,
            desiredAngle,
            armTurnSpeed * dt
        );

        currentReach = Mathf.MoveTowards(
            currentReach,
            desiredReach,
            reachChangeSpeed * dt
        );

        Vector2 direction =
            EnemyMath2D.DirectionFromAngle(currentArmAngle);

        float reachDistance =
            armIK.GetReachDistance(currentReach);

        armIK.Solve(
            armIK.RootPosition + direction * reachDistance
        );
    }

    private void RotateBarrel(float desiredAngle, float dt)
    {
        currentBarrelAngle = Mathf.MoveTowardsAngle(
            currentBarrelAngle,
            desiredAngle,
            barrelTurnSpeed * dt
        );

        muzzlePivot.rotation = Quaternion.Euler(
            0f,
            0f,
            currentBarrelAngle
        );
    }

    // COMBAT

    private bool TryFire()
    {
        Vector2 targetDirection =
            ToroidalWorld.GetShortestDelta(
                firePoint.position,
                predictedTargetPosition
            );

        if (!EnemyWeapons2D.IsAligned(
                firePoint.right,
                targetDirection,
                aimTolerance))
        {
            return false;
        }

        return EnemyWeapons2D.TryFire(
            enemyProjectilePrefab,
            firePoint,
            firePoint.right,
            firePoint.rotation,
            projectileParent
        );
    }

    protected override void FixedUpdate()
    {
        // Turrets remain anchored.
        rb.linearVelocity = Vector2.zero;

        ConsumeExternalForces();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            detectionRadius
        );

        if (Application.isPlaying &&
            firePoint != null &&
            target != null)
        {
            DrawWrappedPoint(
                predictedTargetPosition,
                Color.yellow
            );
        }
    }
}