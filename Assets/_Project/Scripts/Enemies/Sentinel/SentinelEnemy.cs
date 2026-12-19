using System;
using UnityEngine;

public class SentinelEnemy : MovingEnemy
{
    public enum SentinelState
    {
        Patrol,
        Pursuit,
        CombatManeuver,
        Evade,
        Disengage
    }

    [Serializable]
    private class GunMount
    {
        public Transform pivot;
        public Transform firePoint;
    }

    [Header("State Machine")]
    [SerializeField] private SentinelState currentState;

    [Header("Detection")]
    [SerializeField] private float detectionRadius = 10f;

    [Header("Engagement Zone")]
    [SerializeField] private float minimumDistance = 3.5f;
    [SerializeField] private float preferredDistance = 5f;
    [SerializeField] private float maximumDistance = 6.5f;
    [SerializeField] private float distanceTolerance = 0.5f;
    [SerializeField] private float radialCorrectionStrength = 2f;

    [Header("Movement")]
    [SerializeField] private float pursuitSpeed = 7f;
    [SerializeField] private float combatSpeed = 3.5f;
    [SerializeField] private float retreatSpeed = 6f;

    [Header("Combat Maneuvers")]
    [SerializeField] private float minimumManeuverDuration = 1.5f;
    [SerializeField] private float maximumManeuverDuration = 3f;
    [SerializeField] private float movementPredictionTime = 1f;
    [SerializeField] private float maneuverAngle = 35f;

    [Range(0f, 1f)]
    [SerializeField] private float targetVelocityInfluence = 0.85f;

    [Header("Flight Physics")]
    [SerializeField] private float maximumSpeed = 8f;
    [SerializeField] private float maximumThrust = 16f;
    [SerializeField] private float maximumAcceleration = 18f;
    [SerializeField] private float velocityResponseTime = 0.3f;
    [SerializeField] private float hullTurnSpeed = 180f;
    [SerializeField] private float spriteRotationOffset = 90f;

    [Header("Patrol")]
    [SerializeField] private float patrolRadius = 3f;
    [SerializeField] private float patrolSpeed = 1.5f;
    [SerializeField] private int patrolWaypointCount = 6;
    [SerializeField] private float waypointTolerance = 0.3f;
    [SerializeField] private float arrivalDistance = 2f;

    [Header("Weapons")]
    [SerializeField] private GunMount[] gunMounts = new GunMount[2];
    [SerializeField] private Projectile enemyProjectilePrefab;
    [SerializeField] private Transform projectileParent;
    [SerializeField] private float gunTurnSpeed = 300f;
    [SerializeField] private float firingInterval = 0.5f;
    [SerializeField] private float weaponRange = 8f;
    [SerializeField] private float aimTolerance = 8f;
    [SerializeField] private float maximumPredictionTime = 1.5f;
    [SerializeField] private bool fireWhileRetreating = true;

    [Header("Disengagement")]
    [Range(0.05f, 1f)]
    [SerializeField] private float disengageDamageFraction = 0.25f;

    [SerializeField] private float disengageDuration = 2.5f;
    [SerializeField] private float disengageCooldown = 5f;

    private Vector2 desiredVelocity;
    private Vector2 homePosition;
    private Vector2 patrolWaypoint;
    private Vector2 predictedPosition;

    private float hullAngle;
    private float stateTimer;
    private float fireTimer;
    private float maneuverTimer;
    private float disengageCooldownTimer;

    private float previousHealth;
    private float accumulatedDamage;
    private float currentManeuverAngle;

    private bool hasDetectedPlayer;

    private int waypointIndex;
    private int maneuverDirection;
    private int nextGunIndex;

    protected override void Start()
    {
        base.Start();

        InitializeFlight(Vector2.right * patrolSpeed);

        homePosition = rb.position;
        currentState = SentinelState.Patrol;

        desiredVelocity = CurrentVelocity;
        hullAngle = EnemyMath2D.AngleFromDirection(CurrentVelocity);

        previousHealth = currentHealth;

        UpdatePatrolWaypoint();
        ChooseManeuver();
    }

    // STATE MACHINE

    protected override void HandleBehaviour()
    {
        float dt = Time.deltaTime;

        stateTimer += dt;
        fireTimer = Mathf.Max(0f, fireTimer - dt);

        disengageCooldownTimer = Mathf.Max(
            0f,
            disengageCooldownTimer - dt
        );

        UpdateDamageTracking();

        if (target == null)
        {
            hasDetectedPlayer = false;
            RefreshTarget();
        }

        UpdateState();

        switch (currentState)
        {
            case SentinelState.Patrol:
                HandlePatrol();
                break;

            case SentinelState.Pursuit:
                HandlePursuit();
                break;

            case SentinelState.CombatManeuver:
                HandleCombatManeuver(dt);
                break;

            case SentinelState.Evade:
                HandleEscape(retreatSpeed, 30f);
                break;

            case SentinelState.Disengage:
                HandleEscape(maximumSpeed, 20f);
                break;
        }

        UpdateGuns(dt);

        bool retreating =
            currentState == SentinelState.Evade ||
            currentState == SentinelState.Disengage;

        bool canFire =
            currentState == SentinelState.Pursuit ||
            currentState == SentinelState.CombatManeuver ||
            (retreating && fireWhileRetreating);

        if (canFire && fireTimer <= 0f)
            TryFire();
    }

    private void UpdateState()
    {
        if (target == null)
        {
            hasDetectedPlayer = false;
            ChangeState(SentinelState.Patrol);
            return;
        }

        float distance = ToroidalWorld.Distance(
            rb.position,
            target.position
        );

        if (!hasDetectedPlayer)
        {
            if (distance > detectionRadius)
            {
                ChangeState(SentinelState.Patrol);
                return;
            }

            hasDetectedPlayer = true;
        }

        if (currentState == SentinelState.Disengage)
        {
            if (stateTimer < disengageDuration)
                return;

            accumulatedDamage = 0f;
            disengageCooldownTimer = disengageCooldown;

            ChangeState(SentinelState.Pursuit);
        }

        if (disengageCooldownTimer <= 0f &&
            accumulatedDamage >= maxHealth * disengageDamageFraction)
        {
            ChangeState(SentinelState.Disengage);
            return;
        }

        if (currentState == SentinelState.Evade &&
            distance < minimumDistance + distanceTolerance)
        {
            return;
        }

        if (distance < minimumDistance)
        {
            ChangeState(SentinelState.Evade);
            return;
        }

        float pursuitThreshold =
            currentState == SentinelState.CombatManeuver
                ? maximumDistance + distanceTolerance
                : maximumDistance;

        ChangeState(
            distance > pursuitThreshold
                ? SentinelState.Pursuit
                : SentinelState.CombatManeuver
        );
    }

    private void ChangeState(SentinelState newState)
    {
        if (currentState == newState)
            return;

        currentState = newState;
        stateTimer = 0f;

        if (newState == SentinelState.CombatManeuver)
            ChooseManeuver();
    }

    private void UpdateDamageTracking()
    {
        float damageTaken = Mathf.Max(
            0f,
            previousHealth - currentHealth
        );

        if (hasDetectedPlayer &&
            currentState != SentinelState.Disengage)
        {
            accumulatedDamage += damageTaken;
        }

        previousHealth = currentHealth;
    }

    // PATROL

    private void UpdatePatrolWaypoint()
    {
        float angle = waypointIndex * 360f /
            Mathf.Max(3, patrolWaypointCount);

        patrolWaypoint = ToroidalWorld.WrapPosition(
            homePosition +
            EnemyMath2D.DirectionFromAngle(angle) * patrolRadius
        );
    }

    private void HandlePatrol()
    {
        Vector2 direction = ToroidalWorld.GetShortestDelta(
            rb.position,
            patrolWaypoint
        );

        if (direction.magnitude <= waypointTolerance)
        {
            waypointIndex =
                (waypointIndex + 1) %
                Mathf.Max(3, patrolWaypointCount);

            UpdatePatrolWaypoint();

            direction = ToroidalWorld.GetShortestDelta(
                rb.position,
                patrolWaypoint
            );
        }

        float speed = patrolSpeed * Mathf.Clamp01(
            direction.magnitude /
            Mathf.Max(arrivalDistance, 0.001f)
        );

        desiredVelocity = direction.normalized * speed;
    }

    // PURSUIT

    private void HandlePursuit()
    {
        Vector2 toPlayer = ToroidalWorld.GetShortestDelta(
            rb.position,
            target.position
        );

        float distance = toPlayer.magnitude;

        float predictionTime = Mathf.Min(
            distance / Mathf.Max(pursuitSpeed, 0.001f),
            movementPredictionTime
        );

        Vector2 predictedOffset =
            toPlayer + GetTargetVelocity() * predictionTime;

        predictedPosition = ToroidalWorld.WrapPosition(
            rb.position + predictedOffset
        );

        float urgency = Mathf.Clamp01(
            Mathf.Max(0f, distance - preferredDistance) /
            Mathf.Max(arrivalDistance, 0.001f)
        );

        float speed = Mathf.Lerp(
            combatSpeed,
            pursuitSpeed,
            urgency
        );

        desiredVelocity =
            predictedOffset.normalized * speed;
    }

    // COMBAT MANEUVERS

    private void ChooseManeuver()
    {
        maneuverDirection =
            UnityEngine.Random.value > 0.5f ? 1 : -1;

        currentManeuverAngle = UnityEngine.Random.Range(
            -maneuverAngle,
            maneuverAngle
        );

        maneuverTimer = UnityEngine.Random.Range(
            minimumManeuverDuration,
            maximumManeuverDuration
        );
    }

    private void HandleCombatManeuver(float dt)
    {
        maneuverTimer -= dt;

        if (maneuverTimer <= 0f)
            ChooseManeuver();

        Vector2 toPlayer = ToroidalWorld.GetShortestDelta(
            rb.position,
            target.position
        );

        float distance = toPlayer.magnitude;
        Vector2 towardPlayer = toPlayer.normalized;

        if (towardPlayer.sqrMagnitude < 0.001f)
        {
            towardPlayer =
                EnemyMath2D.DirectionFromAngle(hullAngle);
        }

        Vector2 tangent = new Vector2(
            -towardPlayer.y,
            towardPlayer.x
        ) * maneuverDirection;

        Vector2 maneuverVelocity = EnemyMath2D.Rotate(
            tangent,
            currentManeuverAngle
        ) * combatSpeed;

        float radialCorrection = 0f;

        if (distance > maximumDistance)
        {
            radialCorrection =
                -(distance - maximumDistance) *
                radialCorrectionStrength;
        }
        else if (distance < minimumDistance)
        {
            radialCorrection =
                (minimumDistance - distance) *
                radialCorrectionStrength;
        }

        radialCorrection = Mathf.Clamp(
            radialCorrection,
            -pursuitSpeed,
            retreatSpeed
        );

        Vector2 trackingVelocity =
            GetTargetVelocity() * targetVelocityInfluence -
            towardPlayer * radialCorrection;

        trackingVelocity = Vector2.ClampMagnitude(
            trackingVelocity,
            maximumSpeed
        );

        float availableSpeed = Mathf.Max(
            0f,
            maximumSpeed - trackingVelocity.magnitude
        );

        desiredVelocity =
            trackingVelocity +
            Vector2.ClampMagnitude(
                maneuverVelocity,
                availableSpeed
            );
    }

    // EVASION AND DISENGAGEMENT

    private void HandleEscape(float speed, float angle)
    {
        Vector2 away = -ToroidalWorld.GetShortestDelta(
            rb.position,
            target.position
        ).normalized;

        if (away.sqrMagnitude < 0.001f)
            away = EnemyMath2D.DirectionFromAngle(hullAngle);

        desiredVelocity = EnemyMath2D.Rotate(
            away,
            angle * maneuverDirection
        ) * speed;
    }

    // MOVEMENT

    protected override void FixedUpdate()
    {
        MoveFlightByResponseTime(
            desiredVelocity,
            maximumSpeed,
            maximumThrust,
            maximumAcceleration,
            velocityResponseTime
        );

        if (visual != null)
        {
            TurnFlightVisual(
                ref hullAngle,
                hullTurnSpeed,
                spriteRotationOffset
            );
        }
    }

    // WEAPON TRACKING

    private Vector2 PredictAimDirection(Vector2 origin)
    {
        if (target == null)
            return EnemyMath2D.DirectionFromAngle(hullAngle);

        if (enemyProjectilePrefab == null)
        {
            return ToroidalWorld.GetShortestDelta(
                origin,
                target.position
            );
        }

        return EnemyMath2D.PredictInterceptOffset(
            origin,
            target.position,
            GetTargetVelocity(),
            enemyProjectilePrefab.GetLaunchSpeed(),
            maximumPredictionTime
        );
    }

    private bool IsValidGun(GunMount gun)
    {
        return gun != null &&
            gun.pivot != null &&
            gun.firePoint != null;
    }

    private void UpdateGuns(float dt)
    {
        if (gunMounts == null)
            return;

        foreach (GunMount gun in gunMounts)
        {
            if (!IsValidGun(gun))
                continue;

            Vector2 direction =
                target != null && hasDetectedPlayer
                    ? PredictAimDirection(gun.firePoint.position)
                    : EnemyMath2D.DirectionFromAngle(hullAngle);

            if (direction.sqrMagnitude < 0.001f)
                continue;

            float angle = Vector2.SignedAngle(
                gun.firePoint.right,
                direction
            );

            gun.pivot.Rotate(
                0f,
                0f,
                Mathf.Clamp(
                    angle,
                    -gunTurnSpeed * dt,
                    gunTurnSpeed * dt
                ),
                Space.World
            );
        }
    }

    private void TryFire()
    {
        if (target == null ||
            enemyProjectilePrefab == null ||
            gunMounts == null ||
            gunMounts.Length == 0)
        {
            return;
        }

        for (int i = 0; i < gunMounts.Length; i++)
        {
            int index =
                (nextGunIndex + i) % gunMounts.Length;

            GunMount gun = gunMounts[index];

            if (!IsValidGun(gun))
                continue;

            if (ToroidalWorld.Distance(
                    gun.firePoint.position,
                    target.position
                ) > weaponRange)
            {
                continue;
            }

            if (!EnemyWeapons2D.IsAligned(
                    gun.firePoint.right,
                    PredictAimDirection(gun.firePoint.position),
                    aimTolerance))
            {
                continue;
            }

            if (EnemyWeapons2D.TryFire(
                    enemyProjectilePrefab,
                    gun.firePoint,
                    gun.firePoint.right,
                    gun.firePoint.rotation,
                    projectileParent))
            {
                nextGunIndex =
                    (index + 1) % gunMounts.Length;

                fireTimer = firingInterval;
                return;
            }
        }
    }

    // DEBUGGING

    private void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying || !hasDetectedPlayer)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(
                transform.position,
                detectionRadius
            );
        }

        if (!Application.isPlaying)
            return;

        if (hasDetectedPlayer && target != null)
        {
            Vector2 localTarget =
                (Vector2)transform.position +
                ToroidalWorld.GetShortestDelta(
                    transform.position,
                    target.position
                );

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(localTarget, minimumDistance);

            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(localTarget, preferredDistance);

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(localTarget, maximumDistance);
        }

        Gizmos.color = IsAvoidingHazard ? Color.red : Color.blue;
        Gizmos.DrawRay(transform.position, CurrentVelocity);

        Gizmos.color = Color.magenta;
        Gizmos.DrawRay(transform.position, desiredVelocity);

        if (currentState == SentinelState.Pursuit)
            DrawWrappedPoint(predictedPosition, Color.cyan);

        if (currentState == SentinelState.Patrol)
            DrawWrappedPoint(patrolWaypoint, Color.white);
    }
}