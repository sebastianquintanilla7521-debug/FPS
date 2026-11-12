using System.Collections;
using UnityEngine;

/// <summary>Retro phone-headed humanoid placeholder with elastic telegraphed punch arms.</summary>
public class RotaryStalker : MonoBehaviour
{
    [SerializeField] float moveSpeed = 2.2f, attackRange = 8f, windup = .8f, strikeDuration = .24f, recovery = 1.4f;
    [SerializeField] int damage = 20; [SerializeField] Transform leftShoulder, rightShoulder, leftFist, rightFist;
    [SerializeField] LineRenderer leftArm, rightArm;
    [SerializeField] float maximumArmLength = 7f; [SerializeField] LayerMask hitMask = ~0;
    Transform player; int localLimit = 8; Transform encounterRoot; bool busy; CharacterController bodyController;
    void Awake() => bodyController = GetComponent<CharacterController>();
    void OnEnable() { if (!EnemyPopulationBudget.TryRegister(this, localLimit, encounterRoot)) { gameObject.SetActive(false); return; } var p = GameObject.FindGameObjectWithTag("Player"); if (p) player = p.transform; }
    void OnDisable() => EnemyPopulationBudget.Unregister(this);
    public void SetEncounterLimit(int limit, Transform root) { EnemyPopulationBudget.Unregister(this); localLimit = Mathf.Max(1, limit); encounterRoot = root; if (!EnemyPopulationBudget.TryRegister(this, localLimit, encounterRoot)) gameObject.SetActive(false); }
    void Update()
    {
        if (busy || !player || Time.timeScale <= 0) return;
        Vector3 target = player.position; Vector3 delta = target - transform.position; delta.y = 0;
        if (delta.magnitude > attackRange * .72f) { Vector3 step = delta.normalized * moveSpeed * Time.deltaTime; if (bodyController) bodyController.Move(step); else transform.position += step; }
        if (delta.sqrMagnitude > .01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(delta), Time.deltaTime * 5f);
        DrawArm(leftShoulder, leftFist, leftArm); DrawArm(rightShoulder, rightFist, rightArm);
        if (delta.magnitude <= attackRange) StartCoroutine(Punch());
    }
    IEnumerator Punch()
    {
        busy = true; yield return new WaitForSeconds(windup);
        bool left = Random.value > .5f; Transform shoulder = left ? leftShoulder : rightShoulder; Transform fist = left ? leftFist : rightFist;
        Vector3 from = shoulder ? shoulder.position : transform.position + transform.right * (left ? -.35f : .35f) + Vector3.up;
        Vector3 to = player.position + Vector3.up * .9f;
        if (Vector3.Distance(from, to) > maximumArmLength) to = from + (to - from).normalized * maximumArmLength;
        bool blocked = false;
        var rayHits = Physics.RaycastAll(from, (to - from).normalized, Vector3.Distance(from, to), hitMask, QueryTriggerInteraction.Ignore);
        System.Array.Sort(rayHits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var rayHit in rayHits)
        {
            if (rayHit.transform == transform || rayHit.transform.IsChildOf(transform)) continue;
            if (rayHit.transform == player || rayHit.transform.IsChildOf(player)) { to = rayHit.point; break; }
            blocked = true; to = rayHit.point; break;
        }
        if (fist) fist.gameObject.SetActive(true);
        float elapsed = 0; while (elapsed < strikeDuration) { elapsed += Time.deltaTime; if (fist) fist.position = Vector3.Lerp(from, to, Mathf.Clamp01(elapsed / strikeDuration)); DrawArm(shoulder, fist, left ? leftArm : rightArm); yield return null; }
        if (!blocked && player && Vector3.Distance(to, player.position + Vector3.up * .9f) < 1.15f) { var health = player.GetComponent<PlayerHealth>(); if (health) health.Damage(damage); }
        yield return new WaitForSeconds(recovery); if (fist) fist.gameObject.SetActive(false); busy = false;
    }
    void DrawArm(Transform shoulder, Transform fist, LineRenderer line)
    {
        if (!line || !shoulder) return;
        line.SetPosition(0, shoulder.position);
        line.SetPosition(1, fist && fist.gameObject.activeSelf ? fist.position : shoulder.position + transform.forward * .35f);
    }
}
