using System.Collections.Generic;
using UnityEngine;

public sealed class GravityNavigation2D
{
    // Alternative headings relative to the desired direction.
    private static readonly float[] CandidateAngles =
    {
        25f, -25f,
        50f, -50f,
        75f, -75f,
        100f, -100f,
        135f, -135f,
        180f
    };

    private readonly List<GravityNavigationHazard> nearbyHazards =
        new List<GravityNavigationHazard>();

    private Vector2 previousAvoidanceDirection;

    public Vector2 CalculateSafeVelocity(
        Vector2 position,
        Vector2 currentVelocity,
        Vector2 desiredVelocity,
        float maximumSpeed,
        float maximumThrust,
        float maximumAcceleration,
        float mass,
        float responseTime,
        float predictionTime,
        int predictionSteps,
        float clearance,
        out bool isAvoiding)
    {
        isAvoiding = false;

        maximumSpeed = Mathf.Max(0f, maximumSpeed);
        predictionTime = Mathf.Max(0.1f, predictionTime);
        predictionSteps = Mathf.Max(1, predictionSteps);

        desiredVelocity = Vector2.ClampMagnitude(
            desiredVelocity,
            maximumSpeed
        );

        float thrustAcceleration =
            maximumThrust / Mathf.Max(mass, 0.001f);

        CollectNearbyHazards(
            position,
            maximumSpeed,
            predictionTime,
            clearance
        );

        // No relevant hazards.
        if (nearbyHazards.Count == 0)
        {
            previousAvoidanceDirection = Vector2.zero;
            return desiredVelocity;
        }

        // Evaluate the original movement command first.
        float directRisk = EvaluateTrajectory(
            position,
            currentVelocity,
            desiredVelocity,
            maximumSpeed,
            thrustAcceleration,
            maximumAcceleration,
            responseTime,
            predictionTime,
            predictionSteps,
            clearance
        );

        // Do not interfere with the enemy's AI if
        // its intended trajectory is already safe.
        if (directRisk <= 0.0001f)
        {
            previousAvoidanceDirection = Vector2.zero;
            return desiredVelocity;
        }

        isAvoiding = true;

        Vector2 preferredDirection =
            desiredVelocity.normalized;

        if (preferredDirection.sqrMagnitude < 0.001f)
        {
            preferredDirection =
                currentVelocity.normalized;
        }

        if (preferredDirection.sqrMagnitude < 0.001f)
        {
            preferredDirection = Vector2.right;
        }

        Vector2 bestVelocity = desiredVelocity;

        float bestScore =
            directRisk +
            CalculateDirectionPenalty(
                preferredDirection,
                preferredDirection
            );

        // Allow the enemy to accelerate when escaping
        // dangerous gravitational regions.
        float avoidanceSpeed = Mathf.Max(
            desiredVelocity.magnitude,
            maximumSpeed * 0.75f
        );

        foreach (float angle in CandidateAngles)
        {
            Vector2 candidateDirection = EnemyMath2D.Rotate(preferredDirection, angle);

            Vector2 candidateVelocity =
                candidateDirection * avoidanceSpeed;

            float risk = EvaluateTrajectory(
                position,
                currentVelocity,
                candidateVelocity,
                maximumSpeed,
                thrustAcceleration,
                maximumAcceleration,
                responseTime,
                predictionTime,
                predictionSteps,
                clearance
            );

            float score =
                risk +
                CalculateDirectionPenalty(
                    candidateDirection,
                    preferredDirection
                );

            if (score < bestScore)
            {
                bestScore = score;
                bestVelocity = candidateVelocity;
            }
        }

        // Braking may be safer than turning,
        // especially when an enemy has high momentum.
        float brakingScore = EvaluateTrajectory(
            position,
            currentVelocity,
            Vector2.zero,
            maximumSpeed,
            thrustAcceleration,
            maximumAcceleration,
            responseTime,
            predictionTime,
            predictionSteps,
            clearance
        ) + 0.8f;

        if (brakingScore < bestScore)
        {
            bestVelocity = Vector2.zero;
        }

        previousAvoidanceDirection =
            bestVelocity.normalized;

        return bestVelocity;
    }

    private void CollectNearbyHazards(
        Vector2 position,
        float maximumSpeed,
        float predictionTime,
        float clearance)
    {
        nearbyHazards.Clear();

        foreach (GravityNavigationHazard hazard
                 in GravityNavigationHazard.Active)
        {
            if (hazard == null)
                continue;

            float radius = Mathf.Max(
                hazard.AvoidanceRadius,
                hazard.InfluenceRadius
            );

            float relativeSpeed =
                maximumSpeed + hazard.Velocity.magnitude;

            float searchDistance =
                radius +
                clearance +
                relativeSpeed * predictionTime;

            float distance = ToroidalWorld.Distance(
                position,
                hazard.Position
            );

            if (distance <= searchDistance)
            {
                nearbyHazards.Add(hazard);
            }
        }
    }

    private float EvaluateTrajectory(
        Vector2 position,
        Vector2 velocity,
        Vector2 desiredVelocity,
        float maximumSpeed,
        float thrustAcceleration,
        float maximumAcceleration,
        float responseTime,
        float predictionTime,
        int steps,
        float clearance)
    {
        float dt = predictionTime / steps;

        float accumulatedRisk = 0f;
        float finalRisk = 0f;

        for (int i = 0; i < steps; i++)
        {
            float time = i * dt;

            Vector2 gravityAcceleration =
                Vector2.zero;

            // Predict gravity at the simulated position.
            foreach (GravityNavigationHazard hazard
                     in nearbyHazards)
            {
                Vector2 sourcePosition =
                    hazard.GetPredictedPosition(time);

                gravityAcceleration +=
                    hazard.EstimateGravityAcceleration(
                        position,
                        sourcePosition
                    );
            }

            // Estimate steering acceleration using the
            // same velocity-error principle as the enemies.
            Vector2 steeringAcceleration =
                (desiredVelocity - velocity) /
                Mathf.Max(responseTime, 0.001f);

            steeringAcceleration =
                Vector2.ClampMagnitude(
                    steeringAcceleration,
                    thrustAcceleration
                );

            Vector2 acceleration =
                steeringAcceleration +
                gravityAcceleration;

            acceleration = Vector2.ClampMagnitude(
                acceleration,
                maximumAcceleration
            );

            // Simulate velocity integration.
            velocity += acceleration * dt;

            velocity = Vector2.ClampMagnitude(
                velocity,
                maximumSpeed
            );

            Vector2 displacement = velocity * dt;

            // Evaluate clearance along this movement segment.
            foreach (GravityNavigationHazard hazard
                     in nearbyHazards)
            {
                Vector2 sourcePosition =
                    hazard.GetPredictedPosition(time);

                Vector2 relativePosition =
                    ToroidalWorld.GetShortestDelta(
                        sourcePosition,
                        position
                    );

                Vector2 relativeDisplacement =
                    displacement - hazard.Velocity * dt;

                float closestDistance =
                    GetClosestDistance(
                        relativePosition,
                        relativeDisplacement
                    );

                accumulatedRisk += CalculateHazardRisk(
                    hazard,
                    closestDistance,
                    clearance
                );
            }

            // Simulate position integration.
            position = ToroidalWorld.WrapPosition(
                position + displacement
            );
        }

        // Also evaluate the final simulated position.
        // This encourages escaping a hazard if the
        // enemy is already inside its influence.
        foreach (GravityNavigationHazard hazard
                 in nearbyHazards)
        {
            Vector2 finalHazardPosition =
                hazard.GetPredictedPosition(
                    predictionTime
                );

            float distance = ToroidalWorld.Distance(
                position,
                finalHazardPosition
            );

            finalRisk += CalculateHazardRisk(
                hazard,
                distance,
                clearance
            );
        }

        return accumulatedRisk / steps + finalRisk;
    }

    private float CalculateHazardRisk(
        GravityNavigationHazard hazard,
        float distance,
        float clearance)
    {
        float dangerRadius =
            hazard.CollisionRadius + clearance;

        float safeRadius =
            hazard.AvoidanceRadius + clearance;

        float risk = 0f;

        // Penalize entering gravitational influence.
        if (distance < safeRadius)
        {
            float penetration =
                1f - distance /
                Mathf.Max(safeRadius, 0.001f);

            risk += 0.5f + penetration * 4f;
        }

        // Physical collisions are much more dangerous
        // than entering the outer gravity region.
        if (distance < dangerRadius)
        {
            float penetration =
                1f - distance /
                Mathf.Max(dangerRadius, 0.001f);

            risk += 25f + penetration * 25f;
        }

        return risk;
    }

    private float CalculateDirectionPenalty(
        Vector2 candidate,
        Vector2 preferred)
    {
        // Prefer headings that still make progress
        // towards the original destination.
        float alignmentPenalty =
            (1f - Vector2.Dot(candidate, preferred))
            * 0.35f;

        float continuityPenalty = 0f;

        if (previousAvoidanceDirection.sqrMagnitude > 0.001f)
        {
            // Discourage sudden changes between left
            // and right avoidance routes.
            continuityPenalty =
                (1f - Vector2.Dot(
                    candidate,
                    previousAvoidanceDirection
                )) * 0.15f;
        }

        return alignmentPenalty + continuityPenalty;
    }

    private float GetClosestDistance(
        Vector2 relativePosition,
        Vector2 relativeDisplacement)
    {
        float lengthSquared =
            relativeDisplacement.sqrMagnitude;

        if (lengthSquared < 0.0001f)
        {
            return relativePosition.magnitude;
        }

        float t = Mathf.Clamp01(
            -Vector2.Dot(
                relativePosition,
                relativeDisplacement
            ) / lengthSquared
        );

        return (
            relativePosition +
            relativeDisplacement * t
        ).magnitude;
    }

    private Vector2 Rotate(Vector2 vector, float angle)
    {
        float radians = angle * Mathf.Deg2Rad;

        float sin = Mathf.Sin(radians);
        float cos = Mathf.Cos(radians);

        return new Vector2(
            vector.x * cos - vector.y * sin,
            vector.x * sin + vector.y * cos
        );
    }
}