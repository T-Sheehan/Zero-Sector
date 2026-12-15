using System.Collections.Generic;
using UnityEngine;

public class NebulaZone : MonoBehaviour
{
    [Header("Nebula Settings")]
    [SerializeField, Min(0.01f)]
    private float radius = 5f;

    [SerializeField, Min(0f)]
    private float dragCoefficient = 1.2f;

    [SerializeField]
    private bool smoothFalloff = true;

    private static readonly List<NebulaZone> activeZones =
        new List<NebulaZone>();

    private void OnEnable()
    {
        if (!activeZones.Contains(this))
        {
            activeZones.Add(this);
        }
    }

    private void OnDisable()
    {
        activeZones.Remove(this);
    }

    public float GetLocalDrag(Vector2 position)
    {
        float distance = ToroidalWorld.Distance(
            transform.position,
            position
        );

        if (distance >= radius)
            return 0f;

        if (!smoothFalloff)
            return dragCoefficient;

        float normalizedDistance = distance / radius;

        float density =
            1f - normalizedDistance * normalizedDistance;

        return dragCoefficient * density;
    }

    public static float GetTotalDrag(Vector2 position)
    {
        float totalDrag = 0f;

        foreach (NebulaZone zone in activeZones)
        {
            if (zone == null)
                continue;

            totalDrag += zone.GetLocalDrag(position);
        }

        return totalDrag;
    }

    public static Vector2 ApplyDrag(
        Vector2 position,
        Vector2 velocity,
        float deltaTime)
    {
        float drag = GetTotalDrag(position);

        float damping = Mathf.Exp(-drag * deltaTime);

        return velocity * damping;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(
            0.65f, 0.25f, 1f, 0.8f
        );

        Gizmos.DrawWireSphere(
            transform.position,
            radius
        );
    }
}