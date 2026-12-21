using System;
using UnityEngine;

public static class GameSettings
{
    private const string VolumeKey = "MasterVolume";
    private const string BrightnessKey = "Brightness";
    private const string AutoAimKey = "AutoAim";
    private const string TiltKey = "TiltControls";

    public static event Action OnSettingsChanged;

    public static float MasterVolume =>
        PlayerPrefs.GetFloat(VolumeKey, 0.8f);

    public static float Brightness =>
        PlayerPrefs.GetFloat(BrightnessKey, 1f);

    public static bool AutoAim =>
        PlayerPrefs.GetInt(AutoAimKey, 1) == 1;

    public static bool TiltControls =>
        PlayerPrefs.GetInt(TiltKey, 0) == 1;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        AudioListener.volume = MasterVolume;
    }

    public static void SetMasterVolume(float value)
    {
        value = Mathf.Clamp01(value);

        PlayerPrefs.SetFloat(VolumeKey, value);

        AudioListener.volume = value;

        OnSettingsChanged?.Invoke();
    }

    public static void SetBrightness(float value)
    {
        value = Mathf.Clamp(value, 0.3f, 1f);

        PlayerPrefs.SetFloat(BrightnessKey, value);

        OnSettingsChanged?.Invoke();
    }

    public static void SetAutoAim(bool enabled)
    {
        PlayerPrefs.SetInt(
            AutoAimKey,
            enabled ? 1 : 0
        );

        OnSettingsChanged?.Invoke();
    }

    public static void SetTiltControls(bool enabled)
    {
        PlayerPrefs.SetInt(
            TiltKey,
            enabled ? 1 : 0
        );

        OnSettingsChanged?.Invoke();
    }

    public static void Save()
    {
        PlayerPrefs.Save();
    }
}