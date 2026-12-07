using UnityEngine;
using UnityEngine.Rendering;

public sealed class PoolRoomLighting : MonoBehaviour
{
    public static PoolRoomLighting Instance { get; private set; }
    public static bool IsDark => Instance && Instance.dark;
    Bounds footprint;
    bool hasFloor, dark;
    Camera view;
    Light sun;
    float sunIntensity, reflection;
    AmbientMode ambientMode;
    Color ambientSky, background;
    SphericalHarmonicsL2 probe;
    CameraClearFlags clearFlags;

    void Awake()
    {
        Instance = this;
        // Use the placed slabs, including scene overrides on either level.
        foreach (var panel in GetComponentsInChildren<MeshRenderer>())
        {
            if (panel.name != "Floor slab" && panel.name != "Basin bed") continue;
            if (hasFloor) footprint.Encapsulate(panel.bounds);
            else footprint = panel.bounds;
            hasFloor = true;
        }
        // Include standing eye height, the elevator sill and the sink alcove.
        footprint.Expand(new Vector3(6f, 6f, 6f));
        footprint.center += Vector3.up;
    }

    public bool Contains(Vector3 position) => hasFloor && footprint.Contains(position);

    void LateUpdate()
    {
        var camera = Camera.main;
        if (dark && (view != camera || !camera || !Contains(camera.transform.position))) Restore();
        if (!dark && camera && Contains(camera.transform.position)) Enter(camera);
    }

    void Enter(Camera camera)
    {
        dark = true;
        view = camera;
        background = view.backgroundColor;
        clearFlags = view.clearFlags;
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = new Color(.011f, .008f, .006f);
        sun = RenderSettings.sun;
        if (!sun)
            foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light.type == LightType.Directional) { sun = light; break; }
        if (sun) { sunIntensity = sun.intensity; sun.intensity = sunIntensity * .018f; }
        ambientMode = RenderSettings.ambientMode;
        ambientSky = RenderSettings.ambientSkyColor;
        probe = RenderSettings.ambientProbe;
        reflection = RenderSettings.reflectionIntensity;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.054f, .044f, .036f);
        var dimProbe = new SphericalHarmonicsL2();
        dimProbe.AddAmbientLight(RenderSettings.ambientLight);
        RenderSettings.ambientProbe = dimProbe;
        RenderSettings.reflectionIntensity = .08f;
    }

    void Restore()
    {
        if (!dark) return;
        dark = false;
        if (view) { view.backgroundColor = background; view.clearFlags = clearFlags; }
        if (sun) sun.intensity = sunIntensity;
        RenderSettings.ambientSkyColor = ambientSky;
        RenderSettings.ambientMode = ambientMode;
        RenderSettings.ambientProbe = probe;
        RenderSettings.reflectionIntensity = reflection;
    }

    void OnDisable() => Restore();
    void OnDestroy() { if (Instance == this) Instance = null; }
}
