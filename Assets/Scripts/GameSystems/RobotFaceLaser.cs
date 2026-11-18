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
    Transform player;
    bool active;
    Coroutine attackLoop;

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
        active = true;
        attackLoop = StartCoroutine(AttackLoop());
    }

    public void StopAttack()
    {
        active = false;
        if (attackLoop != null) StopCoroutine(attackLoop);
        attackLoop = null;
        if (beam) beam.enabled = false;
    }

    IEnumerator AttackLoop()
    {
        while (active && player)
        {
            SetBeam(warningColor, .045f);
            GameAudioDirector.Play(GameAudioCue.EnemyTelegraph, faceOrigin.position);
            float elapsed = 0f;
            while (active && elapsed < telegraphSeconds)
            {
                UpdateBeam(); elapsed += Time.deltaTime; yield return null;
            }

            if (!active) break;
            GameAudioDirector.Play(GameAudioCue.EnemyAttack, faceOrigin.position);
            SetBeam(beamColor, .14f);
            UpdateBeam();
            if (Physics.Raycast(faceOrigin.position, GetDirection(), out var hit, range, hitMask, QueryTriggerInteraction.Ignore))
            {
                var victim = hit.collider.GetComponentInParent<PlayerHealth>();
                if (victim) victim.Damage(damage);
            }
            yield return new WaitForSeconds(fireSeconds);
            if (beam) beam.enabled = false;
            yield return new WaitForSeconds(recoverySeconds);
        }
        if (beam) beam.enabled = false;
        active = false;
        attackLoop = null;
    }

    Vector3 GetDirection()
    {
        Vector3 target = player ? player.position + Vector3.up * .9f : faceOrigin.position + faceOrigin.forward;
        return (target - faceOrigin.position).normalized;
    }

    void SetBeam(Color color, float width)
    {
        if (!beam) return;
        beam.enabled = true; beam.positionCount = 2;
        beam.startColor = color; beam.endColor = color;
        beam.startWidth = width; beam.endWidth = width * .5f;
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
