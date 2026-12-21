using UnityEngine;
using UnityEngine.UI;

public class SettingsMenu : MonoBehaviour
{
    [Header("Sliders")]
    [SerializeField] private Slider soundSlider;
    [SerializeField] private Slider brightnessSlider;

    [Header("Toggles")]
    [SerializeField] private Toggle autoAimToggle;
    [SerializeField] private Toggle tiltControlsToggle;

    [Header("Toggle Sprites")]
    [SerializeField] private Sprite toggleOnSprite;
    [SerializeField] private Sprite toggleOffSprite;

    private void OnEnable()
    {
        LoadSettings();

        soundSlider.onValueChanged.AddListener(
            GameSettings.SetMasterVolume
        );

        brightnessSlider.onValueChanged.AddListener(
            GameSettings.SetBrightness
        );

        autoAimToggle.onValueChanged.AddListener(
            SetAutoAim
        );

        tiltControlsToggle.onValueChanged.AddListener(
            SetTiltControls
        );
    }

    private void LoadSettings()
    {
        soundSlider.SetValueWithoutNotify(
            GameSettings.MasterVolume
        );

        brightnessSlider.SetValueWithoutNotify(
            GameSettings.Brightness
        );

        autoAimToggle.SetIsOnWithoutNotify(
            GameSettings.AutoAim
        );

        // Allow the player to change their preferred
        // control mode regardless of sensor availability.
        tiltControlsToggle.interactable = true;

        tiltControlsToggle.SetIsOnWithoutNotify(
            GameSettings.TiltControls
        );

        UpdateToggleSprite(autoAimToggle);
        UpdateToggleSprite(tiltControlsToggle);
    }

    private void SetAutoAim(bool enabled)
    {
        GameSettings.SetAutoAim(enabled);

        UpdateToggleSprite(autoAimToggle);
    }

    private void SetTiltControls(bool enabled)
    {
        GameSettings.SetTiltControls(enabled);

        UpdateToggleSprite(tiltControlsToggle);
    }

    private void UpdateToggleSprite(Toggle toggle)
    {
        Image image = toggle.targetGraphic as Image;

        if (image == null)
            return;

        image.sprite = toggle.isOn
            ? toggleOnSprite
            : toggleOffSprite;
    }

    public void CloseSettings()
    {
        GameSettings.Save();

        gameObject.SetActive(false);
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
            GameSettings.Save();
    }

    private void OnDisable()
    {
        soundSlider.onValueChanged.RemoveListener(
            GameSettings.SetMasterVolume
        );

        brightnessSlider.onValueChanged.RemoveListener(
            GameSettings.SetBrightness
        );

        autoAimToggle.onValueChanged.RemoveListener(
            SetAutoAim
        );

        tiltControlsToggle.onValueChanged.RemoveListener(
            SetTiltControls
        );

        GameSettings.Save();
    }
}