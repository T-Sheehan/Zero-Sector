using UnityEngine;

public sealed class EnemyFlightMotor2D
{
    public Vector2 Velocity { get; private set; }
    public Vector2 Acceleration { get; private set; }
    public Vector2 Momentum { get; private set; }

    public void Initialize(Vector2 initialVelocity)
    {
        Velocity = initialVelocity;
        Acceleration = Vector2.zero;
        Momentum = Vector2.zero;
    }

    public void Step(
        Rigidbody2D body,
        Vector2 desiredVelocity,
        Vector2 externalForce,
        float mass,
        float maximumSpeed,
        float maximumThrust,
        float maximumAcceleration,
        float steeringGain,
        float dragCoefficient,
        float dt)
    {
        float safeMass = Mathf.Max(mass, 0.001f);

        // Steering force is proportional to velocity error.
        Vector2 velocityError =
            desiredVelocity - Velocity;

        Vector2 thrustForce =
            velocityError * Mathf.Max(0f, steeringGain);

        thrustForce = Vector2.ClampMagnitude(
            thrustForce,
            maximumThrust
        );

        // Linear resistance, when enabled.
        Vector2 dragForce =
            -Velocity * Mathf.Max(0f, dragCoefficient);

        Vector2 netForce =
            thrustForce + externalForce + dragForce;

        // Newton's second law: F = ma
        Acceleration = netForce / safeMass;

        Acceleration = Vector2.ClampMagnitude(
            Acceleration,
            maximumAcceleration
        );

        // Semi-implicit Euler integration.
        Velocity += Acceleration * dt;

        Velocity = Vector2.ClampMagnitude(
            Velocity,
            maximumSpeed
        );

        Momentum = Velocity * safeMass;

        body.MovePosition(
            body.position + Velocity * dt
        );
    }
}