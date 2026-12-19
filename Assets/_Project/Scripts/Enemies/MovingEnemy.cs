using UnityEngine;

public abstract class MovingEnemy : BaseEnemy
{
    private readonly EnemyFlightMotor2D motor =
        new EnemyFlightMotor2D();

    public Vector2 CurrentVelocity => motor.Velocity;
    public Vector2 CurrentAcceleration => motor.Acceleration;
    public Vector2 CurrentMomentum => motor.Momentum;

    protected void InitializeFlight(Vector2 initialVelocity)
    {
        ConfigureKinematicBody();
        motor.Initialize(initialVelocity);
    }

    protected void MoveFlightByResponseTime(
        Vector2 desiredVelocity,
        float maximumSpeed,
        float maximumThrust,
        float maximumAcceleration,
        float responseTime)
    {
        float steeringGain =
            Mathf.Max(GetMass(), 0.001f) /
            Mathf.Max(responseTime, 0.001f);

        MoveFlightByGain(
            desiredVelocity,
            maximumSpeed,
            maximumThrust,
            maximumAcceleration,
            steeringGain
        );
    }

    protected void MoveFlightByGain(
        Vector2 desiredVelocity,
        float maximumSpeed,
        float maximumThrust,
        float maximumAcceleration,
        float steeringGain,
        float dragCoefficient = 0f)
    {
        desiredVelocity = Vector2.ClampMagnitude(
            desiredVelocity,
            maximumSpeed
        );

        if (steeringGain > 0f)
        {
            float responseTime =
                Mathf.Max(GetMass(), 0.001f) /
                steeringGain;

            desiredVelocity = GetSafeDesiredVelocity(
                CurrentVelocity,
                desiredVelocity,
                maximumSpeed,
                maximumThrust,
                maximumAcceleration,
                responseTime
            );
        }
        else
        {
            ResetHazardAvoidance();
        }

        motor.Step(
            rb,
            desiredVelocity,
            ConsumeExternalForces(),
            GetMass(),
            maximumSpeed,
            maximumThrust,
            maximumAcceleration,
            steeringGain,
            dragCoefficient,
            Time.fixedDeltaTime
        );
    }

    protected void TurnFlightVisual(
        ref float facingAngle,
        float turnSpeed,
        float spriteOffset)
    {
        if (CurrentVelocity.sqrMagnitude < 0.001f)
            return;

        float desiredAngle =
            EnemyMath2D.AngleFromDirection(CurrentVelocity);

        facingAngle = Mathf.MoveTowardsAngle(
            facingAngle,
            desiredAngle,
            turnSpeed * Time.fixedDeltaTime
        );

        SetFlightVisualAngle(
            facingAngle,
            spriteOffset
        );
    }

    protected void SetFlightVisualAngle(
        float facingAngle,
        float spriteOffset)
    {
        if (visual == null)
            return;

        visual.rotation = Quaternion.Euler(
            0f,
            0f,
            facingAngle + spriteOffset
        );
    }
}