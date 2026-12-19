using UnityEngine;

public static class EnemyWeapons2D
{
    public static bool IsAligned(
        Vector2 facingDirection,
        Vector2 targetDirection,
        float tolerance)
    {
        if (targetDirection.sqrMagnitude < 0.0001f)
            return false;

        return Vector2.Angle(
            facingDirection,
            targetDirection
        ) <= tolerance;
    }

    public static bool TryFire(
        Projectile prefab,
        Transform firePoint,
        Vector2 direction,
        Quaternion rotation,
        Transform parent)
    {
        if (prefab == null ||
            firePoint == null ||
            direction.sqrMagnitude < 0.0001f)
        {
            return false;
        }

        Projectile projectile = Object.Instantiate(
            prefab,
            firePoint.position,
            rotation,
            parent
        );

        projectile.Initialize(
            direction.normalized,
            Projectile.Faction.Enemy
        );

        return true;
    }
}