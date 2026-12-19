using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class GravityWell2D : MonoBehaviour
{
    [Header("Gravity")]

    [SerializeField, Min(0f)]
    private float gravityConstant = 1f;

    [SerializeField, Min(0f)]
    private float planetMass = 25f;

    [SerializeField, Min(0f)]
    private float gravityRadius = 8f;

    [SerializeField, Min(0.001f)]
    private float minimumDistance = 1f;

    [Header("Debug")]
    [SerializeField] private bool drawGravityRadius = true;

    private readonly HashSet<PlayerController> affectedPlayers =
        new HashSet<PlayerController>();

    private readonly HashSet<Projectile> affectedProjectiles =
        new HashSet<Projectile>();

    private readonly HashSet<BaseEnemy> affectedEnemies =
        new HashSet<BaseEnemy>();

    private readonly List<Vector2> queryCenters =
        new List<Vector2>(9);

    // PUBLIC GRAVITY DATA

    public float GravityConstant => gravityConstant;
    public float SourceMass => planetMass;
    public float GravityRadius => gravityRadius;
    public float MinimumDistance => minimumDistance;

    // PHYSICS

    private void FixedUpdate()
    {
        if (gravityRadius <= 0f)
            return;

        affectedPlayers.Clear();
        affectedProjectiles.Clear();
        affectedEnemies.Clear();

        CalculateQueryCenters();

        foreach (Vector2 center in queryCenters)
        {
            ApplyGravityAt(center);
        }
    }

    private void ApplyGravityAt(Vector2 center)
    {
        Collider2D[] colliders =
            Physics2D.OverlapCircleAll(
                center,
                gravityRadius
            );

        foreach (Collider2D collider in colliders)
        {
            ApplyToPlayer(collider);
            ApplyToProjectile(collider);
            ApplyToEnemy(collider);
        }
    }

    // TOROIDAL GRAVITY QUERIES

    private void CalculateQueryCenters()
    {
        queryCenters.Clear();

        Vector2 center = transform.position;

        // Check whether the gravity region extends
        // across any of the world boundaries.
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                Vector2 sample = center + new Vector2(
                    x * gravityRadius,
                    y * gravityRadius
                );

                Vector2 wrappedSample =
                    ToroidalWorld.WrapPosition(sample);

                Vector2 wrapOffset =
                    wrappedSample - sample;

                Vector2 queryCenter =
                    center + wrapOffset;

                AddQueryCenter(queryCenter);
            }
        }
    }

    private void AddQueryCenter(Vector2 center)
    {
        foreach (Vector2 existing in queryCenters)
        {
            if ((center - existing).sqrMagnitude < 0.0001f)
                return;
        }

        queryCenters.Add(center);
    }

    // PLAYER

    private void ApplyToPlayer(Collider2D collider)
    {
        PlayerController player =
            collider.GetComponentInParent<PlayerController>();

        if (player == null ||
            !affectedPlayers.Add(player))
        {
            return;
        }

        player.AddExternalForce(
            CalculateGravityForce(
                player.transform.position,
                player.GetMass()
            )
        );
    }

    // PROJECTILES

    private void ApplyToProjectile(Collider2D collider)
    {
        Projectile projectile =
            collider.GetComponentInParent<Projectile>();

        if (projectile == null ||
            !affectedProjectiles.Add(projectile))
        {
            return;
        }

        projectile.AddExternalForce(
            CalculateGravityForce(
                projectile.transform.position,
                projectile.GetMass()
            )
        );
    }

    // ENEMIES

    private void ApplyToEnemy(Collider2D collider)
    {
        BaseEnemy enemy =
            collider.GetComponentInParent<BaseEnemy>();

        if (enemy == null ||
            !affectedEnemies.Add(enemy))
        {
            return;
        }

        enemy.AddExternalForce(
            CalculateGravityForce(
                enemy.transform.position,
                enemy.GetMass()
            )
        );
    }

    // SHARED GRAVITY CALCULATIONS

    public Vector2 CalculateGravityAcceleration(
        Vector2 objectPosition,
        Vector2 sourcePosition)
    {
        Vector2 displacement =
            ToroidalWorld.GetShortestDelta(
                objectPosition,
                sourcePosition
            );

        float distance = displacement.magnitude;

        if (distance <= 0.0001f ||
            distance > gravityRadius)
        {
            return Vector2.zero;
        }

        float safeDistance = Mathf.Max(
            distance,
            minimumDistance,
            0.001f
        );

        // Gravitational acceleration:
        //
        //       G M
        // a = -------
        //        r²

        float accelerationMagnitude =
            gravityConstant * planetMass /
            (safeDistance * safeDistance);

        return displacement.normalized *
            accelerationMagnitude;
    }

    private Vector2 CalculateGravityForce(
        Vector2 objectPosition,
        float objectMass)
    {
        Vector2 acceleration =
            CalculateGravityAcceleration(
                objectPosition,
                transform.position
            );

        // Newton's second law:
        // F = ma

        return acceleration * objectMass;
    }

    // DEBUGGING

    private void OnDrawGizmosSelected()
    {
        if (!drawGravityRadius)
            return;

        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(
            transform.position,
            gravityRadius
        );

        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            minimumDistance
        );
    }
}