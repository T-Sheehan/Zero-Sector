using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

[RequireComponent(typeof(PlayerController))]
public class PlayerInputHandler : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerController player;
    [SerializeField] private PlayerAutoAim autoAim;
    [SerializeField] private TiltMovementInput tiltMovement;

    [Header("Mobile UI")]
    [SerializeField] private GameObject leftJoystick;

    [Header("Input Settings")]
    [SerializeField, Range(0f, 1f)]
    private float aimDeadZone = 0.05f;

    [SerializeField]
    private bool testMobileControlsInEditor;

    // Input state
    private Vector2 movementInput;
    private Vector2 manualAimInput;

    private bool desktopFireRequested;
    private bool touchControlsActive;

    // Settings state
    private bool tiltActive;
    private bool autoAimEnabled;
    private bool settingsApplied;

    private bool IsMobile =>
        Application.isMobilePlatform ||
        touchControlsActive ||
        testMobileControlsInEditor;

    private bool CanProcessInput =>
        isActiveAndEnabled &&
        player != null &&
        Time.timeScale > 0f;

    public bool IsTiltActive => tiltActive;

    // =========================================================
    // INITIALIZATION
    // =========================================================

    private void Awake()
    {
        if (player == null)
            player = GetComponent<PlayerController>();

        if (autoAim == null)
            autoAim = GetComponent<PlayerAutoAim>();

        if (tiltMovement == null)
            tiltMovement = GetComponent<TiltMovementInput>();
    }

    private void OnEnable()
    {
        GameSettings.OnSettingsChanged += ApplySettings;

        ApplySettings();
    }

    private void Update()
    {
        if (!CanProcessInput)
        {
            ClearGameplayInput();
            return;
        }

        UpdateMovement();
        UpdateFiring();
    }

    // =========================================================
    // MOBILE CONTROLS
    // =========================================================

    public void SetTouchControlsActive(bool active)
    {
        if (touchControlsActive == active)
            return;

        touchControlsActive = active;

        ClearGameplayInput();

        if (isActiveAndEnabled)
            ApplySettings();
    }

    private void UpdateJoystickVisibility()
    {
        if (leftJoystick != null)
        {
            leftJoystick.SetActive(
                IsMobile && !tiltActive
            );
        }
    }

    // =========================================================
    // SETTINGS
    // =========================================================

    private void ApplySettings()
    {
        autoAimEnabled = GameSettings.AutoAim;

        bool requestedTilt =
            IsMobile &&
            GameSettings.TiltControls &&
            tiltMovement != null &&
            TiltMovementInput.IsSupported;

        if (!settingsApplied || requestedTilt != tiltActive)
        {
            movementInput = Vector2.zero;

            if (player != null)
                player.SetMovementInput(Vector2.zero);

            tiltActive = false;

            if (tiltMovement != null)
            {
                bool sensorReady =
                    tiltMovement.SetReadingEnabled(requestedTilt);

                tiltActive = requestedTilt && sensorReady;
            }

            settingsApplied = true;
        }

        UpdateJoystickVisibility();
    }

    public void SetAutoAim(bool enabled)
    {
        GameSettings.SetAutoAim(enabled);
    }

    public void SetTiltMovement(bool enabled)
    {
        GameSettings.SetTiltControls(enabled);
    }

    // =========================================================
    // MOVEMENT INPUT
    // =========================================================

    public void OnMove(InputAction.CallbackContext context)
    {
        if (!CanProcessInput ||
            tiltActive ||
            context.canceled)
        {
            movementInput = Vector2.zero;
            return;
        }

        movementInput = context.ReadValue<Vector2>();
    }

    private void UpdateMovement()
    {
        Vector2 selectedInput = movementInput;

        // Tilt replaces joystick movement when enabled.
        if (tiltActive)
        {
            if (!tiltMovement.TryReadMovement(out selectedInput))
            {
                RestoreJoystickControls();

                selectedInput = Vector2.zero;
            }
        }

        // Preserve analog input strength for variable thrust.
        player.SetMovementInput(
            Vector2.ClampMagnitude(selectedInput, 1f)
        );
    }

    private void RestoreJoystickControls()
    {
        tiltActive = false;
        movementInput = Vector2.zero;

        if (tiltMovement != null)
            tiltMovement.SetReadingEnabled(false);

        UpdateJoystickVisibility();

        Debug.LogWarning(
            "Tilt sensor unavailable. Restored joystick controls."
        );
    }

    // =========================================================
    // MANUAL AIMING
    // =========================================================

    public void OnLook(InputAction.CallbackContext context)
    {
        if (!CanProcessInput || context.canceled)
        {
            manualAimInput = Vector2.zero;
            return;
        }

        manualAimInput = context.ReadValue<Vector2>();
    }

    // =========================================================
    // FIRING PRIORITY
    // =========================================================

    private void UpdateFiring()
    {
        float deadZoneSquared = aimDeadZone * aimDeadZone;

        // Priority 1: Manual joystick aiming.
        // Manual aim always overrides automatic aiming.
        if (manualAimInput.sqrMagnitude > deadZoneSquared)
        {
            player.TryFire(manualAimInput.normalized);

            desktopFireRequested = false;

            return;
        }

        // Priority 2: Desktop mouse firing.
        if (!IsMobile && desktopFireRequested)
        {
            desktopFireRequested = false;

            FireTowardsMouse();

            return;
        }

        // Priority 3: Automatic aiming.
        if (IsMobile &&
            autoAimEnabled &&
            autoAim != null &&
            autoAim.TryGetDirection(
                player.AimOrigin,
                out Vector2 direction))
        {
            player.TryFire(direction.normalized);
        }
    }

    // =========================================================
    // DESKTOP FIRING
    // =========================================================

    public void OnFire(InputAction.CallbackContext context)
    {
        if (CanProcessInput &&
            !IsMobile &&
            context.performed)
        {
            desktopFireRequested = true;
        }
    }

    private void FireTowardsMouse()
    {
        if (Mouse.current == null || Camera.main == null)
            return;

        // Prevent firing while clicking UI elements.
        if (EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        Camera camera = Camera.main;

        Vector2 mouse =
            Mouse.current.position.ReadValue();

        float depth = Vector3.Dot(
            player.transform.position - camera.transform.position,
            camera.transform.forward
        );

        Vector3 worldPosition = camera.ScreenToWorldPoint(
            new Vector3(mouse.x, mouse.y, depth)
        );

        Vector2 direction =
            (Vector2)worldPosition - player.AimOrigin;

        if (direction.sqrMagnitude > 0.0001f)
        {
            player.TryFire(direction.normalized);
        }
    }

    // =========================================================
    // DASH
    // =========================================================

    public void OnDash(InputAction.CallbackContext context)
    {
        if (context.performed)
            RequestDash();
    }

    public void RequestDash()
    {
        if (CanProcessInput)
            player.TryDash();
    }

    // =========================================================
    // INPUT RESET
    // =========================================================

    public void ClearGameplayInput()
    {
        movementInput = Vector2.zero;
        manualAimInput = Vector2.zero;
        desktopFireRequested = false;

        // Remove thrust without removing physical momentum.
        if (player != null)
            player.SetMovementInput(Vector2.zero);
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
            ClearGameplayInput();
    }

    private void OnDisable()
    {
        GameSettings.OnSettingsChanged -= ApplySettings;

        ClearGameplayInput();

        if (tiltMovement != null)
            tiltMovement.SetReadingEnabled(false);

        tiltActive = false;
        settingsApplied = false;
    }
}