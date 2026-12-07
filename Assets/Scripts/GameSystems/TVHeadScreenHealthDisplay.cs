using System.Collections.Generic;
using UnityEngine;

/// <summary>Drives emissive screen-map material slots from the TVHead's remaining health.</summary>
[DisallowMultipleComponent]
public class TVHeadScreenHealthDisplay : MonoBehaviour
{
    [SerializeField] EnemyHealth health;
    [SerializeField, Tooltip("Optional. If empty, finds child renderers that use an emissive material.")] Renderer[] screenRenderers;

    static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
    readonly List<(Renderer renderer, int materialIndex, Color originalEmission)> targets =
        new List<(Renderer, int, Color)>();
    MaterialPropertyBlock block;
    static readonly Texture2D[] crackedGlass = new Texture2D[2];
    static readonly Texture2D[] crackedEmission = new Texture2D[2];

    void Awake()
    {
        block = new MaterialPropertyBlock();
        if (!health) health = GetComponent<EnemyHealth>();
        FindEmissionSlots();
        for (int stage = 0; stage < crackedGlass.Length; stage++)
        {
            if (!crackedGlass[stage]) crackedGlass[stage] = Resources.Load<Texture2D>("TVGlass/BaseMap" + (stage + 1));
            if (!crackedEmission[stage]) crackedEmission[stage] = Resources.Load<Texture2D>("TVGlass/Emissive" + (stage + 1));
        }
    }

    void OnEnable()
    {
        if (health) health.HealthChanged += UpdateHealthDisplay;
    }

    void Start()
    {
        if (!health) health = GetComponent<EnemyHealth>();
        if (health)
        {
            health.HealthChanged -= UpdateHealthDisplay;
            health.HealthChanged += UpdateHealthDisplay;
            UpdateHealthDisplay(health.HealthFraction);
        }
    }

    void OnDisable() { if (health) health.HealthChanged -= UpdateHealthDisplay; }

    void FindEmissionSlots()
    {
        targets.Clear();
        if (screenRenderers == null || screenRenderers.Length == 0)
            screenRenderers = GetComponentsInChildren<Renderer>(true);
        foreach (var renderer in screenRenderers)
        {
            if (!renderer) continue;
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                var material = materials[i];
                if (material && material.HasProperty("_EmissionColor") && material.HasProperty("_EmissionMap") &&
                    material.GetTexture("_EmissionMap") && material.IsKeywordEnabled("_EMISSION"))
                    targets.Add((renderer, i, material.GetColor("_EmissionColor")));
            }
        }
    }

    void UpdateHealthDisplay(float fraction)
    {
        // Preserve the Substance-authored emission color and intensity at full health;
        // scale that exact color toward black as health is lost.
        float intensity = Mathf.Clamp01(fraction);
        foreach (var target in targets)
        {
            if (!target.renderer) continue;
            target.renderer.GetPropertyBlock(block, target.materialIndex);
            var material = target.renderer.sharedMaterials[target.materialIndex];
            var emissionMap = material.GetTexture("_EmissionMap");
            if (emissionMap && emissionMap.name == "tvheadrobot_standardSurface1_Emissive")
            {
                int stage = intensity <= .45f ? 1 : 0;
                bool damaged = intensity < 1f;
                block.SetTexture("_EmissionMap", damaged && crackedEmission[stage] ? crackedEmission[stage] : emissionMap);
                var baseMap = material.GetTexture("_BaseMap");
                if (baseMap) block.SetTexture("_BaseMap", damaged && crackedGlass[stage] ? crackedGlass[stage] : baseMap);
            }
            block.SetColor(EmissionColor, target.originalEmission * intensity);
            target.renderer.SetPropertyBlock(block, target.materialIndex);
        }
    }
}
