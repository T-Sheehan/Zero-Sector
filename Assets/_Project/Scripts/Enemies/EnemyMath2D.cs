using UnityEngine;

public static class EnemyMath2D
{
    private const float Epsilon = 0.0001f;

    public static float AngleFromDirection(Vector2 direction)
    {
        return Mathf.Atan2(direction.y, direction.x)
            * Mathf.Rad2Deg;
    }

    public static Vector2 DirectionFromAngle(float angle)
    {
        float radians = angle * Mathf.Deg2Rad;

        return new Vector2(
            Mathf.Cos(radians),
            Mathf.Sin(radians)
        );
    }

    public static Vector2 Rotate(
        Vector2 direction,
        float angle)
    {
        float radians = angle * Mathf.Deg2Rad;

        float sin = Mathf.Sin(radians);
        float cos = Mathf.Cos(radians);

        return new Vector2(
            direction.x * cos - direction.y * sin,
            direction.x * sin + direction.y * cos
        );
    }

    public static bool TryGetInterceptTime(
        Vector2 relativePosition,
        Vector2 targetVelocity,
        float interceptSpeed,
        out float interceptTime)
    {
        interceptTime = 0f;

        interceptSpeed = Mathf.Max(interceptSpeed, 0.001f);

        // Solve the interception equation:
        // |r + vt| = st

        float a = targetVelocity.sqrMagnitude -
            interceptSpeed * interceptSpeed;

        float b = 2f * Vector2.Dot(
            relativePosition,
            targetVelocity
        );

        float c = relativePosition.sqrMagnitude;

        if (c < Epsilon * Epsilon)
            return true;

        // Handle the linear case.
        if (Mathf.Abs(a) < Epsilon)
        {
            if (Mathf.Abs(b) < Epsilon)
                return false;

            float t = -c / b;

            if (t <= 0f)
                return false;

            interceptTime = t;
            return true;
        }

        // Solve the quadratic equation.
        float discriminant = b * b - 4f * a * c;

        if (discriminant < 0f)
            return false;

        float root = Mathf.Sqrt(discriminant);

        float t1 = (-b - root) / (2f * a);
        float t2 = (-b + root) / (2f * a);

        if (t1 > 0f && t2 > 0f)
            interceptTime = Mathf.Min(t1, t2);
        else if (t1 > 0f)
            interceptTime = t1;
        else if (t2 > 0f)
            interceptTime = t2;
        else
            return false;

        return true;
    }

    public static Vector2 PredictInterceptOffset(
        Vector2 origin,
        Vector2 targetPosition,
        Vector2 targetVelocity,
        float interceptSpeed,
        float maximumPredictionTime,
        bool useTravelTimeFallback = false)
    {
        Vector2 relativePosition =
            ToroidalWorld.GetShortestDelta(
                origin,
                targetPosition
            );

        bool hasSolution = TryGetInterceptTime(
            relativePosition,
            targetVelocity,
            interceptSpeed,
            out float time
        );

        if (!hasSolution)
        {
            time = useTravelTimeFallback
                ? relativePosition.magnitude /
                    Mathf.Max(interceptSpeed, 0.001f)
                : 0f;
        }

        time = Mathf.Clamp(
            time,
            0f,
            Mathf.Max(0f, maximumPredictionTime)
        );

        return relativePosition + targetVelocity * time;
    }

    public static Vector2 PredictInterceptPosition(
        Vector2 origin,
        Vector2 targetPosition,
        Vector2 targetVelocity,
        float interceptSpeed,
        float maximumPredictionTime,
        bool useTravelTimeFallback = false)
    {
        Vector2 offset = PredictInterceptOffset(
            origin,
            targetPosition,
            targetVelocity,
            interceptSpeed,
            maximumPredictionTime,
            useTravelTimeFallback
        );

        return ToroidalWorld.WrapPosition(origin + offset);
    }
}