using UnityEngine;
using UnityEngine.EventSystems;

public class MobileDashGesture : MonoBehaviour,
    IPointerDownHandler,
    IPointerClickHandler,
    IDragHandler
{
    [Header("References")]
    [SerializeField] private PlayerInputHandler playerInput;

    [Header("Double Tap Settings")]
    [SerializeField] private float maxTapInterval = 0.3f;
    [SerializeField] private float maxTapDuration = 0.25f;
    [SerializeField] private float maxTapDistance = 80f;
    [SerializeField] private float maxTapMovement = 24f;

    private float lastTapTime = float.NegativeInfinity;
    private Vector2 lastTapPosition;

    private float pointerDownTime;
    private Vector2 pointerDownPosition;
    private int activePointerId;

    private bool validTap;

    private float ScreenScale =>
        Mathf.Min(Screen.width, Screen.height) / 1080f;

    public void OnPointerDown(PointerEventData eventData)
    {
        validTap = false;

        if (Time.timeScale == 0f ||
            eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        activePointerId = eventData.pointerId;
        pointerDownTime = Time.unscaledTime;
        pointerDownPosition = eventData.position;

        validTap = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointerId)
            return;

        float distance = Vector2.Distance(
            eventData.position,
            pointerDownPosition
        );

        if (distance > maxTapMovement * ScreenScale)
            validTap = false;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!validTap ||
            eventData.pointerId != activePointerId ||
            Time.timeScale == 0f)
        {
            return;
        }

        validTap = false;

        float now = Time.unscaledTime;

        if (now - pointerDownTime > maxTapDuration)
            return;

        if (Vector2.Distance(
                eventData.position,
                pointerDownPosition
            ) > maxTapMovement * ScreenScale)
        {
            return;
        }

        bool withinTime =
            now - lastTapTime <= maxTapInterval;

        bool withinDistance = Vector2.Distance(
            eventData.position,
            lastTapPosition
        ) <= maxTapDistance * ScreenScale;

        if (withinTime && withinDistance)
        {
            if (playerInput != null)
                playerInput.RequestDash();

            lastTapTime = float.NegativeInfinity;
        }
        else
        {
            lastTapTime = now;
            lastTapPosition = eventData.position;
        }
    }

    private void OnDisable()
    {
        validTap = false;
        lastTapTime = float.NegativeInfinity;
    }
}