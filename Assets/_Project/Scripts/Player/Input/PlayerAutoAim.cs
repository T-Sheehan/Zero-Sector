using UnityEngine;

public class PlayerAutoAim : MonoBehaviour
{
    [Header("Targeting")]
    [SerializeField, Min(0.1f)]
    private float targetingRange = 6f;

    [SerializeField, Min(0.05f)]
    private float searchInterval = 0.15f;

    [SerializeField] private LayerMask targetLayers = ~0;

    private BaseEnemy currentTarget;
    private float nextSearchTime;

    public bool TryGetDirection(
        Vector2 origin,
        out Vector2 direction)
    {
        direction = Vector2.zero;

        if (Time.time >= nextSearchTime)
        {
            FindNearestTarget(origin);

            nextSearchTime = Time.time + searchInterval;
        }

        if (!IsValidTarget(currentTarget))
            return false;

        Vector2 displacement = ToroidalWorld.GetShortestDelta(
            origin,
            currentTarget.transform.position
        );

        if (displacement.sqrMagnitude >
            targetingRange * targetingRange)
        {
            return false;
        }

        direction = displacement.normalized;

        return direction.sqrMagnitude > 0.000001f;
    }

    private void FindNearestTarget(Vector2 origin)
    {
        currentTarget = null;

        float nearestDistanceSquared =
            targetingRange * targetingRange;

        BaseEnemy[] enemies = FindObjectsByType<BaseEnemy>(
            FindObjectsSortMode.None
        );

        foreach (BaseEnemy enemy in enemies)
        {
            if (!IsValidTarget(enemy))
                continue;

            Vector2 displacement =
                ToroidalWorld.GetShortestDelta(
                    origin,
                    enemy.transform.position
                );

            float distanceSquared =
                displacement.sqrMagnitude;

            if (distanceSquared >= nearestDistanceSquared)
                continue;

            nearestDistanceSquared = distanceSquared;
            currentTarget = enemy;
        }
    }

    private bool IsValidTarget(BaseEnemy enemy)
    {
        if (enemy == null ||
            !enemy.isActiveAndEnabled ||
            enemy.GetCurrentHealth() <= 0)
        {
            return false;
        }

        return (targetLayers.value &
                (1 << enemy.gameObject.layer)) != 0;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(
            transform.position,
            targetingRange
        );
    }
}