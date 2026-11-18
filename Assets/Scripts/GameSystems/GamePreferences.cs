using UnityEngine;

/// <summary>Small persistent settings surface for the prototype's options menu.</summary>
public static class GamePreferences
{
    const string VolumeKey = "last_vacancy_master_volume";
    const string SensitivityKey = "last_vacancy_look_sensitivity";
    public static float MasterVolume
    {
        get => PlayerPrefs.GetFloat(VolumeKey, 1f);
        set { float v = Mathf.Clamp01(value); PlayerPrefs.SetFloat(VolumeKey, v); AudioListener.volume = v; PlayerPrefs.Save(); }
    }
    public static float LookSensitivity
    {
        get => PlayerPrefs.GetFloat(SensitivityKey, 1f);
        set { float v = Mathf.Clamp(value, .25f, 2f); PlayerPrefs.SetFloat(SensitivityKey, v); PlayerPrefs.Save(); }
    }
    public static void Apply() => AudioListener.volume = MasterVolume;
}
