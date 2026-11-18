using System.Collections;
using UnityEngine;

/// <summary>Wakes a TV-headed enemy concealed in a cabinet while keeping its UV emission hue intact.</summary>
public sealed class MimicCabinetWake : MonoBehaviour
{
    [SerializeField] GameObject enemyBody;
    [SerializeField] EnemyHealth enemyHealth;
    [SerializeField] Animator cabinetAnimator;
    [SerializeField] Animator enemyAnimator;
    [SerializeField] string cabinetOpenTrigger = "Open";
    [SerializeField] string enemyWakeTrigger = "Wake";
    [SerializeField] Renderer[] tvScreenRenderers = System.Array.Empty<Renderer>();
    [SerializeField] bool startScreenDark = true;
    [SerializeField, Min(0f)] float screenLightIntensity = 1f;
    [SerializeField, Min(0f)] float bodyRevealDelay = .35f;
    [SerializeField] MonoBehaviour[] behavioursToEnable = System.Array.Empty<MonoBehaviour>();
    MaterialPropertyBlock block;
    Color[] originalEmission;
    bool awake;
    public event System.Action<MimicCabinetWake> Died;
    public bool HasAwakened => awake;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        originalEmission = new Color[tvScreenRenderers.Length];
        for (int i = 0; i < tvScreenRenderers.Length; i++)
        {
            var renderer = tvScreenRenderers[i];
            if (!renderer) continue;
            var mat = renderer.sharedMaterial;
            originalEmission[i] = mat && mat.HasProperty("_EmissionColor") ? mat.GetColor("_EmissionColor") : Color.white;
            if (startScreenDark) SetEmission(i, 0f);
        }
        if (enemyBody) enemyBody.SetActive(true);
        foreach (var behaviour in behavioursToEnable) if (behaviour) behaviour.enabled = false;
        if (!enemyHealth && enemyBody) enemyHealth = enemyBody.GetComponentInChildren<EnemyHealth>(true);
        if (enemyHealth) enemyHealth.Died += OnEnemyDied;
    }

    void OnDestroy() { if (enemyHealth) enemyHealth.Died -= OnEnemyDied; }

    public void Wake()
    {
        if (awake) return;
        awake = true;
        if (cabinetAnimator && !string.IsNullOrEmpty(cabinetOpenTrigger)) cabinetAnimator.SetTrigger(cabinetOpenTrigger);
        for (int i = 0; i < tvScreenRenderers.Length; i++) SetEmission(i, screenLightIntensity);
        StartCoroutine(RevealBody());
    }

    IEnumerator RevealBody()
    {
        if (bodyRevealDelay > 0f) yield return new WaitForSeconds(bodyRevealDelay);
        if (enemyBody) enemyBody.SetActive(true);
        if (enemyAnimator && !string.IsNullOrEmpty(enemyWakeTrigger)) enemyAnimator.SetTrigger(enemyWakeTrigger);
        foreach (var behaviour in behavioursToEnable) if (behaviour) behaviour.enabled = true;
    }

    public void HideForSafeRoom()
    {
        foreach (var behaviour in behavioursToEnable) if (behaviour) behaviour.enabled = false;
        if (enemyBody) enemyBody.SetActive(false);
    }

    void OnEnemyDied() { Died?.Invoke(this); }

    void SetEmission(int index, float intensity)
    {
        if (index < 0 || index >= tvScreenRenderers.Length || !tvScreenRenderers[index]) return;
        var renderer = tvScreenRenderers[index];
        renderer.GetPropertyBlock(block);
        block.SetColor("_EmissionColor", originalEmission[index] * intensity);
        renderer.SetPropertyBlock(block);
    }
}
