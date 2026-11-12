using UnityEngine;

/// <summary>Place on an encounter volume. Spawns only when player enters and respects both local and global caps.</summary>
[RequireComponent(typeof(Collider))]
public class EnemySpawnDirector : MonoBehaviour
{
    [SerializeField] GameObject[] enemyPrefabs;
    [SerializeField, Min(1)] int maximumAliveHere = 3;
    [SerializeField, Min(1)] int initialSpawnCount = 1;
    [SerializeField] bool spawnOnce = true;
    [SerializeField] float spawnRadius = 3f;
    [SerializeField] LayerMask floorMask = ~0;
    bool activated;
    void Reset() { var c = GetComponent<Collider>(); c.isTrigger = true; }
    void OnTriggerEnter(Collider other)
    {
        if (activated || !other.CompareTag("Player")) return;
        activated = true;
        int spawned = 0;
        for (int i = 0; i < initialSpawnCount && spawned < maximumAliveHere; i++)
        {
            if (enemyPrefabs == null || enemyPrefabs.Length == 0 || EnemyPopulationBudget.ActiveCount >= EnemyPopulationBudget.GlobalLimit) break;
            var prefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)]; if (!prefab) continue;
            Vector2 circle = Random.insideUnitCircle * spawnRadius;
            Vector3 p = transform.position + new Vector3(circle.x, 0, circle.y);
            if (Physics.Raycast(p + Vector3.up * 3, Vector3.down, out var hit, 8, floorMask)) p = hit.point;
            Vector3 facing = other.transform.position - p; facing.y = 0;
            var go = Instantiate(prefab, p, facing.sqrMagnitude > .01f ? Quaternion.LookRotation(facing) : Quaternion.identity);
            var spider = go.GetComponent<WallSpider>(); if (spider) spider.SetEncounterLimit(maximumAliveHere, transform);
            var phone = go.GetComponent<RotaryStalker>(); if (phone) phone.SetEncounterLimit(maximumAliveHere, transform);
            spawned++;
        }
        if (!spawnOnce) activated = false;
    }
}
