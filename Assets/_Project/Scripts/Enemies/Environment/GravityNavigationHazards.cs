using System.Collections.Generic;
using UnityEngine;

public class GravityNavigationHazard : MonoBehaviour
{
    internal static readonly List<GravityNavigationHazard> Active =
        new List<GravityNavigationHazard>();

    [Header("References")]
    [SerializeField] private GravityWell2D gravityWell;

    [Header("Hazard Geometry")]
    [SerializeField, Min(0f)]
    private float collisionRadius = 1f;

    [SerializeField, Min(0f)]
    private float avoidanceRadius = 5f;

    [Tooltip("Avoid the entire gravity influence radius.")]
    [SerializeField]
    private bool avoidEntireGravityWell = true;

    private Vector2 previousPosition;

    private bool HasGravity =>
        gravityWell != null &&
        gravityWell.isActiveAndEnabled;

    public Vector2 Position =>
        gravityWell != null
            ? (Vector2)gravityWell.transform.position
            : (Vector2)transform.position;

    public Vector2 Velocity { get; private set; }

    public float CollisionRadius => collisionRadius;

    public float InfluenceRadius =>
        HasGravity ? gravityWell.GravityRadius : 0f;

    public float AvoidanceRadius
    {
        get
        {
            float radius = avoidanceRadius;

            if (avoidEntireGravityWell && HasGravity)
            {
                radius = gravityWell.GravityRadius;
            }

            return Mathf.Max(
                collisionRadius,
                radius
            );
        }
    }

    private void Awake()
    {
        if (gravityWell == null)
        {
            gravityWell = GetComponent<GravityWell2D>();
        }
    }

    private void OnEnable()
    {
        if (!Active.Contains(this))
        {
            Active.Add(this);
        }

        previousPosition = Position;
        Velocity = Vector2.zero;
    }

    private void OnDisable()
    {
        Active.Remove(this);
    }

    private void FixedUpdate()
    {
        Vector2 displacement =
            ToroidalWorld.GetShortestDelta(
                previousPosition,
                Position
            );

        Velocity =
            displacement / Time.fixedDeltaTime;

        previousPosition = Position;
    }

    // PREDICTED HAZARD POSITION

    public Vector2 GetPredictedPosition(float time)
    {
        return ToroidalWorld.WrapPosition(
            Position + Velocity * time
        );
    }

    // SHARED GRAVITY FORECAST

    public Vector2 EstimateGravityAcceleration(
        Vector2 entityPosition,
        Vector2 sourcePosition)
    {
        if (!HasGravity)
            return Vector2.zero;

        return gravityWell.CalculateGravityAcceleration(
            entityPosition,
            sourcePosition
        );
    }

    // DEBUGGING

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            Position,
            CollisionRadius
        );

        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            Position,
            AvoidanceRadius
        );

        if (HasGravity)
        {
            Gizmos.color = Color.cyan;

            Gizmos.DrawWireSphere(
                Position,
                InfluenceRadius
            );
        }
    }
}