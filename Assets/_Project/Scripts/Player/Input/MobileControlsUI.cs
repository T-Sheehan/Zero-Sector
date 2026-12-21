using UnityEngine;

public class MobileControlsUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerInputHandler playerInput;
    [SerializeField] private GameObject mobileControls;
    [SerializeField] private GameObject movementJoystick;

    [Header("Testing")]
    [SerializeField] private bool previewInEditor;

    private bool showMobileControls;

    private void OnEnable()
    {
        showMobileControls =
            Application.isMobilePlatform ||
            (Application.isEditor && previewInEditor);

        if (mobileControls != null)
            mobileControls.SetActive(showMobileControls);

        if (playerInput != null)
        {
            playerInput.SetTouchControlsActive(
                showMobileControls
            );
        }
    }

    private void LateUpdate()
    {
        if (!showMobileControls ||
            playerInput == null ||
            movementJoystick == null)
        {
            return;
        }

        // Hide movement joystick only when tilt is operational.
        bool showMovementJoystick = !playerInput.IsTiltActive;

        if (movementJoystick.activeSelf != showMovementJoystick)
        {
            movementJoystick.SetActive(showMovementJoystick);
        }
    }

    private void OnDisable()
    {
        if (playerInput != null)
            playerInput.SetTouchControlsActive(false);
    }
}