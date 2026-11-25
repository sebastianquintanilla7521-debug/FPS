using UnityEngine;

/// <summary>Applies the motel night look on scene start and restores daylight after the player sleeps.</summary>
public sealed class MotelDayNightCycle : MonoBehaviour
{
    public static MotelDayNightCycle Instance { get; private set; }
    [SerializeField, Range(0f, 2f)] float nightSkyExposure = .22f;
    [SerializeField, Range(0f, 2f)] float daySkyExposure = 1f;
    [SerializeField, Tooltip("Adds a restrained night dim while keeping material detail readable.")] bool dimSceneLighting = true;
    [SerializeField, Range(0f, 1f)] float nightLightingMultiplier = .58f;
    Material originalSkybox;
    Material runtimeSkybox;
    float daySkyOriginal = 1f;
    float originalAmbientIntensity = 1f;
    Light sunOrMainDirectionalLight;
    float originalSunIntensity = 1f;
    bool hasSkyExposure;
    bool hasSkyTint;
    Color daySkyTint = Color.white;

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(this); return; }
        Instance = this;
        originalAmbientIntensity = RenderSettings.ambientIntensity;
        if (RenderSettings.skybox)
        {
            originalSkybox = RenderSettings.skybox;
            runtimeSkybox = new Material(RenderSettings.skybox);
            runtimeSkybox.name = RenderSettings.skybox.name + " (Runtime Day Night)";
            RenderSettings.skybox = runtimeSkybox;
            hasSkyExposure = runtimeSkybox.HasProperty("_Exposure");
            if (hasSkyExposure) daySkyOriginal = runtimeSkybox.GetFloat("_Exposure");
            hasSkyTint = runtimeSkybox.HasProperty("_Tint");
            if (hasSkyTint) daySkyTint = runtimeSkybox.GetColor("_Tint");
        }
        if (!sunOrMainDirectionalLight)
        {
            var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (var light in lights) if (light.type == LightType.Directional) { sunOrMainDirectionalLight = light; break; }
        }
        if (sunOrMainDirectionalLight) originalSunIntensity = sunOrMainDirectionalLight.intensity;
        ApplyNight();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (runtimeSkybox)
        {
            RenderSettings.skybox = originalSkybox;
            Destroy(runtimeSkybox);
        }
        RenderSettings.ambientIntensity = originalAmbientIntensity;
        if (sunOrMainDirectionalLight) sunOrMainDirectionalLight.intensity = originalSunIntensity;
    }

    public void ApplyNight()
    {
        if (runtimeSkybox && hasSkyExposure) runtimeSkybox.SetFloat("_Exposure", nightSkyExposure);
        else if (runtimeSkybox) DimSkyTint(nightSkyExposure);
        if (dimSceneLighting)
        {
            RenderSettings.ambientIntensity = originalAmbientIntensity * nightLightingMultiplier;
            if (sunOrMainDirectionalLight) sunOrMainDirectionalLight.intensity = originalSunIntensity * nightLightingMultiplier;
        }
    }

    public void ApplyDay()
    {
        if (runtimeSkybox && hasSkyExposure) runtimeSkybox.SetFloat("_Exposure", daySkyOriginal * daySkyExposure);
        else if (runtimeSkybox) DimSkyTint(daySkyExposure);
        RenderSettings.ambientIntensity = originalAmbientIntensity;
        if (sunOrMainDirectionalLight) sunOrMainDirectionalLight.intensity = originalSunIntensity;
    }

    void DimSkyTint(float amount)
    {
        if (runtimeSkybox && hasSkyTint) runtimeSkybox.SetColor("_Tint", daySkyTint * amount);
    }
}
