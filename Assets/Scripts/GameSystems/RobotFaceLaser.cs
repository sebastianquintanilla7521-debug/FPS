using System.Collections;
using UnityEngine;

/// <summary>Telegraphed, inspector-tunable laser attack from the robot's face.</summary>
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
    [SerializeField] Color warningColor = new Color(1f, .55f, .14f, .85f);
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
    }

    void Awake()
    {
        if (!faceOrigin) faceOrigin = transform;
        if (!health) health = GetComponentInParent<EnemyHealth>();
        if (beam) beam.enabled = false;
        if (health) health.Died += StopAttack;
    }
    void OnDestroy() { if (health) health.Died -= StopAttack; }

    public void Begin(Transform target)
    {
        if (!target || active) return;
        player = target;
        var camera = roofBeam ? target.GetComponentInChildren<Camera>() : null;
        playerView = camera ? camera.transform : null;
        active = true;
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
    }

    IEnumerator AttackLoop()
    {
        while (active && player)
        {
            IsWarning = true;
            locked = false;
            SetBeam(warningColor, .045f);
            GameAudioDirector.Play(GameAudioCue.EnemyTelegraph, faceOrigin.position);
            float elapsed = 0f;
            while (active && elapsed < WarningDuration)
            {
                if (roofBeam && !locked && elapsed >= WarningDuration * .58f)
                { lockedTarget = TargetPoint; locked = true; }
                UpdateBeam(); elapsed += Time.deltaTime; yield return null;
            }

            if (!active) break;
            if (firingVoice && firingVoice.clip) firingVoice.Play();
            else GameAudioDirector.Play(GameAudioCue.EnemyAttack, faceOrigin.position);
            IsWarning = false;
            IsFiring = true;
            SetBeam(beamColor, roofBeam ? .22f : .14f);
            UpdateBeam();
            if (Physics.Raycast(faceOrigin.position, GetDirection(), out var hit, range, hitMask, QueryTriggerInteraction.Ignore))
            {
                var victim = hit.collider.GetComponentInParent<PlayerHealth>();
                if (victim) victim.Damage(damage);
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
        IsWarning = IsFiring = locked = false;
        active = false;
        attackLoop = null;
    }

    Vector3 GetDirection()
    {
        return (AimPoint - faceOrigin.position).normalized;
    }

    void SetBeam(Color color, float width)
    {
        if (!beam) return;
        beam.enabled = true; beam.positionCount = 2;
        beam.startColor = color; beam.endColor = color;
        if (roofBeam)
        {
            Color red = IsFiring ? new Color(1f, .008f, .004f) : new Color(.8f, .025f, .012f);
            beamTint.SetColor("_BaseColor", red);
            beamTint.SetColor("_EmissionColor", red * (IsFiring ? 32f : 3.2f));
            beam.startColor = beam.endColor = Color.white;
            beam.SetPropertyBlock(beamTint);
        }
        beam.startWidth = width; beam.endWidth = width * .5f;
    }

    void LateUpdate()
    {
        if (roofBeam && beam && beam.enabled && (IsWarning || IsFiring)) UpdateBeam();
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
