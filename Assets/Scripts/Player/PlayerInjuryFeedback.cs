using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[DisallowMultipleComponent]
public sealed class PlayerInjuryFeedback : MonoBehaviour
{
    PlayerHealth health;
    AudioLowPassFilter muffle;
    Volume grading;
    VolumeProfile profile;
    Texture2D border;
    float injury;

    public void ShowDamageImpact() { }

    void Start()
    {
        health = GetComponent<PlayerHealth>();
        var listener = GetComponentInChildren<AudioListener>(true);
        if (listener)
        {
            muffle = listener.gameObject.AddComponent<AudioLowPassFilter>();
            muffle.lowpassResonanceQ = 1f;
            muffle.enabled = false;
        }

        var effects = new GameObject("Injury color grading");
        effects.transform.SetParent(transform, false);
        grading = effects.AddComponent<Volume>();
        grading.isGlobal = true;
        grading.priority = 100f;
        grading.weight = 0f;
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.Add<ColorAdjustments>().saturation.Override(-48f);
        grading.sharedProfile = profile;
        border = BuildBorder();
    }

    void LateUpdate()
    {
        float target = Time.timeScale > 0f ? 1f - (float)health.Current / health.Maximum : 0f;
        injury = Mathf.MoveTowards(injury, target, Time.unscaledDeltaTime * 6f);
        grading.weight = injury;
        if (muffle)
        {
            muffle.enabled = injury > .001f;
            if (muffle.enabled) muffle.cutoffFrequency = 22000f * Mathf.Pow(.16f, injury);
        }
    }

    static Texture2D BuildBorder()
    {
        const int width = 320, height = 180;
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float u = Mathf.Abs(2f * x / (width - 1) - 1f);
            float v = Mathf.Abs(2f * y / (height - 1) - 1f);
            float edge = Mathf.Max(u, v) + .12f * u * v;
            float grain = Mathf.PerlinNoise(x * .075f, y * .11f);
            float shape = Mathf.SmoothStep(0f, 1f, (edge + .13f * grain - .68f) / .46f);
            pixels[y * width + x] = new Color(.42f + .18f * grain, .016f, .022f, shape * (.56f + grain * .42f));
        }
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    void OnGUI()
    {
        if (!border || injury <= 0f || Time.timeScale <= 0f || !GameHUDVisibility.Visible || Event.current.type != EventType.Repaint) return;
        var color = GUI.color;
        int depth = GUI.depth;
        GUI.depth = 10;
        GUI.color = new Color(1f, 1f, 1f, injury);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), border);
        GUI.color = color;
        GUI.depth = depth;
    }

    void OnDisable()
    {
        if (grading) grading.weight = 0f;
        if (muffle) muffle.enabled = false;
        injury = 0f;
    }

    void OnDestroy()
    {
        if (grading) Destroy(grading.gameObject);
        if (profile)
        {
            foreach (var component in profile.components) Destroy(component);
            Destroy(profile);
        }
        if (muffle) Destroy(muffle);
        if (border) Destroy(border);
    }
}
