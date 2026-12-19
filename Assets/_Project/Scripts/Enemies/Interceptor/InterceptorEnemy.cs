using UnityEngine;

public class InterceptorEnemy : MovingEnemy
{
    public enum InterceptorState
    {
        AcquireTarget,
        PredictIntercept,
        AttackRun,
        Disengage,
        Reposition
    }

    [Header("State Machine")]
    [SerializeField] private InterceptorState currentState;

    [Header("Flight Physics")]
    [SerializeField] private float cruiseSpeed = 2.5f;
    [SerializeField] private float attackSpeed = 4.8f;
    [SerializeField] private float maximumFlightSpeed = 6f;
    [SerializeField] private float maximumThrust = 10f;
    [SerializeField] private float maximumAcceleration = 16f;
    [SerializeField] private float velocityResponseTime = 0.35f;
    [SerializeField] private float turnSpeed = 240f;
    [SerializeField] private float spriteRotationOffset = 90f;

    [Header("Interception")]
    [SerializeField] private float maximumPredictionTime = 2f;
    [SerializeField] private float attackStartDistance = 3.5f;
    [SerializeField] private float attackAlignmentAngle = 25f;

    [Header("Attack Run")]
    [SerializeField] private float attackDuration = 1.2f;
    [SerializeField] private float weaponRange = 5f;
    [SerializeField] private float fireInterval = 0.25f;
    [SerializeField] private float firingAngle = 15f;
    [SerializeField] private int shotsPerRun = 3;

    [Header("Weapon References")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private Projectile enemyProjectilePrefab;
    [SerializeField] private Transform projectileParent;

    [Header("Disengagement")]
    [SerializeField] private float disengageDuration = 0.8f;

    [Header("Repositioning")]
    [SerializeField] private float repositionDistance = 4f;
    [SerializeField] private float repositionTolerance = 0.5f;
    [SerializeField] private float repositionTimeout = 2.5f;

    private Vector2 desiredVelocity;
    private Vector2 attackDirection;
    private Vector2 disengageDirection;
    private Vector2 predictedPosition;
    private Vector2 repositionPoint;

    private float facingAngle;
    private float stateTimer;
    private float shotTimer;
    private float flankSide = 1f;
    private int shotsFired;

    private Vector2 FacingDirection =>
        EnemyMath2D.DirectionFromAngle(facingAngle);

    protected override void Start()
    {
        base.Start();

        Vector2 direction = target != null
            ? ToroidalWorld.GetShortestDelta(
                rb.position,
                target.position
            ).normalized
            : Vector2.down;

        if (direction.sqrMagnitude < 0.001f)
            direction = Vector2.down;

        facingAngle = EnemyMath2D.AngleFromDirection(direction);

        InitializeFlight(direction * cruiseSpeed);

        desiredVelocity = CurrentVelocity;

        currentState = InterceptorState.AcquireTarget;

        SetFlightVisualAngle(facingAngle, spriteRotationOffset);
    }

    // STATE MACHINE

    protected override void HandleBehaviour()
    {
        stateTimer += Time.deltaTime;
        shotTimer -= Time.deltaTime;

        if (target == null)
        {
            ChangeState(InterceptorState.AcquireTarget);

            if (!RefreshTarget())
            {
                CommandFlight(FacingDirection, cruiseSpeed);
                return;
            }
        }

        switch (currentState)
        {
            case InterceptorState.AcquireTarget:
                ChangeState(InterceptorState.PredictIntercept);
                HandlePredictIntercept();
                break;

            case InterceptorState.PredictIntercept:
                HandlePredictIntercept();
                break;

            case InterceptorState.AttackRun:
                HandleAttackRun();
                break;

            case InterceptorState.Disengage:
                HandleDisengage();
                break;

            case InterceptorState.Reposition:
                HandleReposition();
                break;
        }
    }

    private void ChangeState(InterceptorState newState)
    {
        if (currentState == newState)
            return;

        currentState = newState;
        stateTimer = 0f;
    }

    private void HandlePredictIntercept()
    {
        predictedPosition = PredictPosition(
            rb.position,
            attackSpeed
        );

        Vector2 direction =
            ToroidalWorld.GetShortestDelta(
                rb.position,
                predictedPosition
            ).normalized;

        CommandFlight(direction, attackSpeed);

        float distance = ToroidalWorld.Distance(
            rb.position,
            target.position
        );

        if (!IsAvoidingHazard &&
            distance <= attackStartDistance &&
            EnemyWeapons2D.IsAligned(
                FacingDirection,
                direction,
                attackAlignmentAngle))
        {
            BeginAttackRun(direction);
        }
    }

    private void BeginAttackRun(Vector2 direction)
    {
        attackDirection = direction.sqrMagnitude < 0.001f
            ? FacingDirection
            : direction.normalized;

        shotsFired = 0;
        shotTimer = 0f;

        ChangeState(InterceptorState.AttackRun);
    }

    private void HandleAttackRun()
    {
        if (IsAvoidingHazard)
        {
            ChangeState(InterceptorState.PredictIntercept);
            HandlePredictIntercept();
            return;
        }

        CommandFlight(attackDirection, attackSpeed);

        if (shotsFired < shotsPerRun && shotTimer <= 0f)
            TryFire();

        if (stateTimer >= attackDuration)
            BeginDisengage();
    }

    private void BeginDisengage()
    {
        Vector2 away = -ToroidalWorld.GetShortestDelta(
            rb.position,
            target.position
        ).normalized;

        disengageDirection =
            (attackDirection + away * 0.5f).normalized;

        if (disengageDirection.sqrMagnitude < 0.001f)
            disengageDirection = FacingDirection;

        ChangeState(InterceptorState.Disengage);
    }

    private void HandleDisengage()
    {
        CommandFlight(disengageDirection, attackSpeed);

        if (stateTimer >= disengageDuration)
            BeginReposition();
    }

    private Vector2 GetPlayerForward()
    {
        Vector2 playerVelocity = GetTargetVelocity();

        return playerVelocity.sqrMagnitude < 0.001f
            ? FacingDirection
            : playerVelocity.normalized;
    }

    private void BeginReposition()
    {
        Vector2 forward = GetPlayerForward();

        Vector2 perpendicular =
            new Vector2(-forward.y, forward.x);

        Vector2 relativePosition =
            ToroidalWorld.GetShortestDelta(
                target.position,
                rb.position
            );

        flankSide =
            Vector2.Dot(relativePosition, perpendicular)
            >= 0f ? 1f : -1f;

        ChangeState(InterceptorState.Reposition);
    }

    private void HandleReposition()
    {
        Vector2 forward = GetPlayerForward();

        Vector2 perpendicular =
            new Vector2(-forward.y, forward.x);

        repositionPoint = ToroidalWorld.WrapPosition(
            (Vector2)target.position +
            perpendicular * flankSide * repositionDistance -
            forward * repositionDistance * 0.3f
        );

        Vector2 direction =
            ToroidalWorld.GetShortestDelta(
                rb.position,
                repositionPoint
            );

        CommandFlight(direction, cruiseSpeed);

        if (direction.magnitude <= repositionTolerance ||
            stateTimer >= repositionTimeout)
        {
            ChangeState(InterceptorState.PredictIntercept);
        }
    }

    private Vector2 PredictPosition(Vector2 origin, float speed)
    {
        return EnemyMath2D.PredictInterceptPosition(
            origin,
            target.position,
            GetTargetVelocity(),
            speed,
            maximumPredictionTime,
            useTravelTimeFallback: true
        );
    }

    // MOVEMENT

    private void CommandFlight(Vector2 direction, float speed)
    {
        desiredVelocity = direction.normalized * speed;
    }

    protected override void FixedUpdate()
    {
        MoveFlightByResponseTime(
            desiredVelocity,
            maximumFlightSpeed,
            maximumThrust,
            maximumAcceleration,
            velocityResponseTime
        );

        if (IsAvoidingHazard &&
            currentState == InterceptorState.AttackRun)
        {
            ChangeState(InterceptorState.PredictIntercept);
        }

        TurnFlightVisual(
            ref facingAngle,
            turnSpeed,
            spriteRotationOffset
        );
    }

    // COMBAT

    private void TryFire()
    {
        if (target == null ||
            firePoint == null ||
            enemyProjectilePrefab == null ||
            IsAvoidingHazard)
        {
            return;
        }

        if (ToroidalWorld.Distance(
                firePoint.position,
                target.position
            ) > weaponRange)
        {
            return;
        }

        Vector2 aimDirection =
            ToroidalWorld.GetShortestDelta(
                firePoint.position,
                PredictPosition(
                    firePoint.position,
                    enemyProjectilePrefab.GetLaunchSpeed()
                )
            );

        if (!EnemyWeapons2D.IsAligned(
                FacingDirection,
                aimDirection,
                firingAngle))
        {
            return;
        }

        if (EnemyWeapons2D.TryFire(
                enemyProjectilePrefab,
                firePoint,
                FacingDirection,
                Quaternion.identity,
                projectileParent))
        {
            shotsFired++;
            shotTimer = fireInterval;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(
            transform.position,
            attackStartDistance
        );

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(
            firePoint != null
                ? firePoint.position
                : transform.position,
            weaponRange
        );

        if (!Application.isPlaying)
            return;

        Gizmos.color = IsAvoidingHazard
            ? Color.red
            : Color.green;

        Gizmos.DrawRay(transform.position, CurrentVelocity);

        if (currentState == InterceptorState.PredictIntercept)
            DrawWrappedPoint(predictedPosition, Color.cyan);

        if (currentState == InterceptorState.Reposition)
            DrawWrappedPoint(repositionPoint, Color.magenta);

        if (currentState == InterceptorState.AttackRun)
        {
            Gizmos.color = Color.red;

            Gizmos.DrawRay(
                transform.position,
                attackDirection * attackStartDistance
            );
        }
    }
}