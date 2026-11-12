using System.Collections;
using UnityEngine;

/// <summary>Small surface-crawling spider proxy with bounded brood spawning and a brief face-attack sequence.</summary>
public class WallSpider : MonoBehaviour
{
    [Header("Movement")][SerializeField] float crawlSpeed = 2.8f; [SerializeField] float turnSpeed = 12f;
    [SerializeField] float surfaceProbe = .75f; [SerializeField] float attackRange = 1.35f;
    [Header("Brood")][SerializeField] GameObject spiderlingPrefab; [SerializeField, Range(0,8)] int broodSize = 3;
    [SerializeField, Min(0)] int maximumBroods = 1; [SerializeField] float broodCooldown = 8f;
    [Header("Damage")][SerializeField] int attackDamage = 100; [SerializeField] float attackCooldown = 2f;
    [Header("Face scare")][SerializeField] float faceScareDuration = 1.1f; [SerializeField] Vector3 faceOffset = new Vector3(0, -.08f, .42f);
    Transform player; Vector3 normal = Vector3.up; float nextAttack, nextBrood; int broods; int localLimit = 12; Transform encounterRoot; bool scareActive;
    void OnEnable()
    {
        if (!EnemyPopulationBudget.TryRegister(this, localLimit, encounterRoot)) { gameObject.SetActive(false); return; }
        var p = GameObject.FindGameObjectWithTag("Player"); if (p) player = p.transform;
    }
    void OnDisable() => EnemyPopulationBudget.Unregister(this);
    public void SetEncounterLimit(int limit, Transform root) { EnemyPopulationBudget.Unregister(this); localLimit = Mathf.Max(1, limit); encounterRoot = root; if (!EnemyPopulationBudget.TryRegister(this, localLimit, encounterRoot)) gameObject.SetActive(false); }
    void Update()
    {
        if (Time.timeScale <= 0 || !player || scareActive) return;
        Vector3 to = player.position + Vector3.up * .9f - transform.position;
        if (to.magnitude <= attackRange && Time.time >= nextAttack) { nextAttack = Time.time + attackCooldown; StartCoroutine(AttackPlayer()); return; }
        if (broods < maximumBroods && Time.time >= nextBrood && to.magnitude < 10f) { nextBrood = Time.time + broodCooldown; SpawnBrood(); }
        Crawl(to);
    }
    void Crawl(Vector3 toward)
    {
        Vector3 tangent = Vector3.ProjectOnPlane(toward, normal).normalized;
        if (tangent.sqrMagnitude < .01f) tangent = Vector3.ProjectOnPlane(transform.forward, normal).normalized;
        Vector3 origin = transform.position + normal * .3f;
        if (Physics.Raycast(origin, -normal, out var contact, surfaceProbe * 2f, ~0, QueryTriggerInteraction.Ignore)) normal = contact.normal;
        else if (Physics.Raycast(origin, tangent, out contact, surfaceProbe * 2f, ~0, QueryTriggerInteraction.Ignore)) normal = contact.normal;
        transform.position += tangent * crawlSpeed * Time.deltaTime;
        if (Physics.Raycast(transform.position + normal * .5f, -normal, out contact, surfaceProbe * 1.5f, ~0, QueryTriggerInteraction.Ignore)) transform.position = contact.point + contact.normal * .18f;
        Quaternion face = Quaternion.LookRotation(tangent, normal); transform.rotation = Quaternion.Slerp(transform.rotation, face, Time.deltaTime * turnSpeed);
    }
    void SpawnBrood()
    {
        if (!spiderlingPrefab || broodSize <= 0) return;
        int count = Mathf.Min(broodSize, Mathf.Min(EnemyPopulationBudget.GlobalLimit - EnemyPopulationBudget.ActiveCount, localLimit - EnemyPopulationBudget.EncounterCount(encounterRoot)));
        for (int i = 0; i < count; i++) { Vector3 p = transform.position + Random.insideUnitSphere * .5f; var child = Instantiate(spiderlingPrefab, p, Random.rotation); var spider = child.GetComponent<WallSpider>(); if (spider) spider.SetEncounterLimit(localLimit, encounterRoot); }
        broods++;
    }
    IEnumerator AttackPlayer()
    {
        scareActive = true;
        Camera cam = player.GetComponentInChildren<Camera>();
        if (cam)
        {
            Vector3 start = transform.position; Quaternion startRot = transform.rotation;
            float elapsed = 0;
            while (elapsed < faceScareDuration && player)
            {
                elapsed += Time.deltaTime; float t = Mathf.Clamp01(elapsed / faceScareDuration);
                transform.position = Vector3.Lerp(start, cam.transform.TransformPoint(faceOffset), t);
                transform.rotation = Quaternion.Slerp(startRot, cam.transform.rotation, t);
                yield return null;
            }
        }
        if (player) { var health = player.GetComponent<PlayerHealth>(); if (health) health.Damage(attackDamage); }
        Destroy(gameObject);
    }
}
