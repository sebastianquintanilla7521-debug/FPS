using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed class RobotFaceLaser : MonoBehaviour
{
    [SerializeField] Transform faceOrigin;
    [SerializeField] LineRenderer beam;
    [SerializeField] EnemyHealth health;
    [SerializeField, Min(1f)] float range = 40f;
    [SerializeField, Min(0f)] float telegraphSeconds = 1.1f;
    [SerializeField, Min(0f)] float fireSeconds = .32f;
    [SerializeField, Min(0f)] float recoverySeconds = 1.8f;
    [SerializeField, Min(1)] int damage = 24;
    [SerializeField] LayerMask hitMask = ~0;
    [SerializeField] Color beamColor = new Color(1f, .14f, .07f, 1f);
    Transform player, playerView;
    Vector3 TargetPoint => playerView ? playerView.position : player.position + Vector3.up * .9f;
    public Vector3 AimPoint => locked ? lockedTarget : player ? TargetPoint : faceOrigin.position + faceOrigin.forward;
    bool active;
    Coroutine attackLoop;

    public float Anger { get; set; }
    float WarningDuration => telegraphSeconds * Mathf.Lerp(1f, .72f, Anger);
    bool roofBeam, locked;
    Vector3 lockedTarget;
    MaterialPropertyBlock beamTint;
    Volume beamBloom;
    VolumeProfile bloomProfile;
    public bool IsWarning { get; private set; }
    public bool IsFiring { get; private set; }

    AudioSource firingVoice;
    public void ConfigureRoofBeam(LineRenderer renderer, AudioClip shot)
    {
        beam = renderer;
        faceOrigin = transform;
        range = 160f;
        roofBeam = true;
        firingVoice = gameObject.AddComponent<AudioSource>();
        firingVoice.playOnAwake = false;
        firingVoice.spatialBlend = .7f;
        firingVoice.minDistance = 12f;
        firingVoice.clip = shot;
        beamTint = new MaterialPropertyBlock();
        beam.textureMode = LineTextureMode.Tile;
        beam.shadowCastingMode = ShadowCastingMode.Off;
        beam.receiveShadows = false;
        beamBloom = gameObject.AddComponent<Volume>();
        beamBloom.enabled = false;
        beamBloom.isGlobal = true;
        beamBloom.priority = 10f;
        bloomProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        var bloom = bloomProfile.Add<Bloom>();
        bloom.threshold.Override(2.4f);
        bloom.intensity.Override(.22f);
        beamBloom.sharedProfile = bloomProfile;
    }

    void Awake()
    {
        if (!faceOrigin) faceOrigin = transform;
        if (!health) health = GetComponentInParent<EnemyHealth>();
        if (beam) beam.enabled = false;
        if (health) health.Died += StopAttack;
    }
    void OnDestroy()
    {
        if (health) health.Died -= StopAttack;
        if (bloomProfile)
        {
            foreach (var component in bloomProfile.components) Destroy(component);
            Destroy(bloomProfile);
        }
    }

    public void Begin(Transform target)
    {
        if (!target || active) return;
        player = target;
        var camera = roofBeam ? target.GetComponentInChildren<Camera>() : null;
        playerView = camera ? camera.transform : null;
        active = true;
        if (beamBloom) beamBloom.enabled = true;
        attackLoop = StartCoroutine(AttackLoop());
    }

    public void StopAttack()
    {
        IsWarning = IsFiring = locked = false;
        active = false;
        if (firingVoice) firingVoice.Stop();
        if (attackLoop != null) StopCoroutine(attackLoop);
        attackLoop = null;
        if (beam) beam.enabled = false;
        if (beamBloom) beamBloom.enabled = false;
    }

    IEnumerator AttackLoop()
    {
        while (active && player)
        {
            IsWarning = true;
            locked = false;
            if (beam) beam.enabled = false;
            GameAudioDirector.Play(GameAudioCue.EnemyTelegraph, faceOrigin.position);
            float elapsed = 0f;
            while (active && player && elapsed < WarningDuration)
            {
                if (roofBeam && !locked && elapsed >= WarningDuration * .58f)
                {
                    lockedTarget = TargetPoint;
                    locked = true;
                }
                elapsed += Time.deltaTime;
                yield return null;
            }
            if (!active || !player) break;
            IsWarning = false;
            if (firingVoice && firingVoice.clip) firingVoice.Play();
            else GameAudioDirector.Play(GameAudioCue.EnemyAttack, faceOrigin.position);
            IsFiring = true;
            ShowBeam();
            UpdateBeam();
            if (Physics.Raycast(faceOrigin.position, GetDirection(), out var hit, range, hitMask, QueryTriggerInteraction.Ignore))
            {
                var victim = hit.collider.GetComponentInParent<PlayerHealth>();
                if (victim) victim.TakeDamage(damage);
            }
            yield return new WaitForSeconds(fireSeconds);
            if (beam) beam.enabled = false;
            if (firingVoice) firingVoice.Stop();
            IsFiring = false;
            float recoveryElapsed = 0f;
            while (active && recoveryElapsed < recoverySeconds * Mathf.Lerp(1f, .32f, Anger))
            {
                recoveryElapsed += Time.deltaTime;
                yield return null;
            }
        }
        if (beam) beam.enabled = false;
        if (beamBloom) beamBloom.enabled = false;
        IsWarning = IsFiring = locked = false;
        active = false;
        attackLoop = null;
    }

    Vector3 GetDirection()
    {
        return (AimPoint - faceOrigin.position).normalized;
    }

    void ShowBeam()
    {
        if (!beam) return;
        beam.enabled = true; beam.positionCount = 2;
        beam.startColor = beam.endColor = beamColor;
        if (roofBeam)
        {
            beamTint.SetColor("_EmissionColor", new Color(9f, .65f, .13f));
            beam.startColor = beam.endColor = Color.white;
            beam.SetPropertyBlock(beamTint);
        }
        float width = roofBeam ? 2f : .14f;
        beam.startWidth = width; beam.endWidth = width * (roofBeam ? .8f : .5f);
    }

    void LateUpdate()
    {
        if (roofBeam && IsFiring) UpdateBeam();
    }

    void UpdateBeam()
    {
        if (!beam || !faceOrigin) return;
        Vector3 direction = GetDirection();
        Vector3 end = faceOrigin.position + direction * range;
        if (Physics.Raycast(faceOrigin.position, direction, out var hit, range, hitMask, QueryTriggerInteraction.Ignore)) end = hit.point;
        beam.SetPosition(0, faceOrigin.position); beam.SetPosition(1, end);
    }
}
