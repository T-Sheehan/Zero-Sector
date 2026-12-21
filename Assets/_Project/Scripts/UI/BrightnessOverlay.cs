using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class BrightnessOverlay : MonoBehaviour
{
    private Image overlay;

    private void Awake()
    {
        overlay = GetComponent<Image>();

        overlay.raycastTarget = false;
    }

    private void OnEnable()
    {
        GameSettings.OnSettingsChanged += UpdateBrightness;

        UpdateBrightness();
    }

    private void UpdateBrightness()
    {
        float opacity =
            1f - GameSettings.Brightness;

        overlay.color = new Color(
            0f,
            0f,
            0f,
            opacity
        );
    }

    private void OnDisable()
    {
        GameSettings.OnSettingsChanged -= UpdateBrightness;
    }
}