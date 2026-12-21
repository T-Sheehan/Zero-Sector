using UnityEngine;
using UnityEngine.InputSystem;

public class TiltMovementInput : MonoBehaviour
{
    [Header("Tilt Settings")]
    [SerializeField, Range(10f, 90f)]
    private float maximumTiltAngle = 45f;

    [SerializeField, Range(0f, 15f)]
    private float deadZoneAngle = 3f;

    [SerializeField, Min(0.1f)]
    private float smoothing = 10f;

    [Header("Axis Correction")]
    [SerializeField] private bool swapAxes;
    [SerializeField] private bool invertX;
    [SerializeField] private bool invertY;

    private Sensor activeSensor;
    private Vector3 filteredGravity;

    private bool enabledByThisComponent;

    public static bool IsSupported =>
        GravitySensor.current != null ||
        Accelerometer.current != null;

    public bool SetReadingEnabled(bool enabled)
    {
        if (!enabled)
        {
            ReleaseSensor();
            return false;
        }

        if (activeSensor != null &&
            activeSensor.added &&
            activeSensor.enabled)
        {
            return true;
        }

        ReleaseSensor();

        activeSensor = GravitySensor.current;

        if (activeSensor == null)
            activeSensor = Accelerometer.current;

        if (activeSensor == null)
            return false;

        if (!activeSensor.enabled)
        {
            InputSystem.EnableDevice(activeSensor);

            enabledByThisComponent = true;
        }

        filteredGravity = Vector3.zero;

        return true;
    }

    public bool TryReadMovement(out Vector2 movement)
    {
        movement = Vector2.zero;

        if (activeSensor == null ||
            !activeSensor.added ||
            !activeSensor.enabled)
        {
            return false;
        }

        Vector3 gravity;

        if (activeSensor is GravitySensor gravitySensor)
        {
            gravity = gravitySensor.gravity.ReadValue();
        }
        else if (activeSensor is Accelerometer accelerometer)
        {
            gravity = accelerometer.acceleration.ReadValue();
        }
        else
        {
            return false;
        }

        if (gravity.sqrMagnitude < 0.0001f)
            return true;

        // Smooth sensor noise.
        float blend = 1f - Mathf.Exp(
            -smoothing * Time.unscaledDeltaTime
        );

        if (filteredGravity.sqrMagnitude < 0.0001f)
        {
            filteredGravity = gravity;
        }
        else
        {
            filteredGravity = Vector3.Lerp(
                filteredGravity,
                gravity,
                blend
            );
        }

        Vector2 planarGravity = new Vector2(
            filteredGravity.x,
            filteredGravity.y
        );

        // Calculate actual tilt angle using trigonometry.
        float tiltAngle = Mathf.Atan2(
            planarGravity.magnitude,
            Mathf.Abs(filteredGravity.z)
        ) * Mathf.Rad2Deg;

        if (tiltAngle <= deadZoneAngle)
            return true;

        // Convert the tilt angle into an analog input strength.
        float strength = Mathf.InverseLerp(
            deadZoneAngle,
            maximumTiltAngle,
            tiltAngle
        );

        Vector2 direction = planarGravity.normalized;

        if (swapAxes)
        {
            direction = new Vector2(
                direction.y,
                direction.x
            );
        }

        if (invertX)
            direction.x = -direction.x;

        if (invertY)
            direction.y = -direction.y;

        movement = direction * strength;

        return true;
    }

    private void ReleaseSensor()
    {
        if (activeSensor != null &&
            activeSensor.added &&
            enabledByThisComponent)
        {
            InputSystem.DisableDevice(activeSensor);
        }

        activeSensor = null;
        enabledByThisComponent = false;
        filteredGravity = Vector3.zero;
    }

    private void OnDisable()
    {
        ReleaseSensor();
    }
}