using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Starts on player entry, caps each wave, and waits for every enemy to die before continuing.</summary>
public class TVHeadWaveSpawner : MonoBehaviour
{
    [SerializeField] GameObject enemyPrefab;
    [SerializeField] Transform[] spawnPoints;
    [SerializeField, Min(1)] int enemiesPerWave = 5;
    [SerializeField, Min(0.05f)] float spawnInterval = 0.65f;
    [SerializeField] GameObject batteryPickupPrefab;
    [SerializeField, Range(0f, 1f)] float batteryDropChance = 0.25f;
    [SerializeField] bool startOnPlayerEnter = true;
    readonly List<GameObject> alive = new List<GameObject>();
    bool started;

    public int AliveCount { get { alive.RemoveAll(e => !e); return alive.Count; } }
    public void Begin() { if (!started && enemyPrefab && spawnPoints != null && spawnPoints.Length > 0) { started = true; StartCoroutine(WaveLoop()); } }
    void Start() { if (!startOnPlayerEnter) Begin(); }

    IEnumerator WaveLoop()
    {
        int wave = 0;
        while (true)
        {
            wave++;
            int count = Mathf.Max(1, enemiesPerWave);
            for (int i = 0; i < count; i++)
            {
                Transform point = spawnPoints[Random.Range(0, spawnPoints.Length)];
                if (!point) continue;
                GameObject enemy = Instantiate(enemyPrefab, point.position, point.rotation);
                enemy.name = $"TVHead_Wave{wave}_{i + 1}";
                alive.Add(enemy);
                var ai = enemy.GetComponent<EnemyAI>();
                var player = GameObject.FindGameObjectWithTag("Player");
                if (ai) { ai.SetChaseRange(30f); if (player) ai.SetTarget(player.transform); }
                var health = enemy.GetComponent<EnemyHealth>();
                if (health) health.ConfigureBatteryDrop(batteryPickupPrefab, batteryDropChance);
                yield return new WaitForSeconds(spawnInterval);
            }
            while (AliveCount > 0) yield return new WaitForSeconds(0.5f);
            yield return new WaitForSeconds(1.25f);
        }
    }

    void OnTriggerEnter(Collider other) { if (startOnPlayerEnter && other.CompareTag("Player")) Begin(); }
    void OnDrawGizmosSelected() { if (spawnPoints == null) return; Gizmos.color = new Color(1f, .35f, .12f, .85f); foreach (var point in spawnPoints) if (point) Gizmos.DrawWireSphere(point.position, .5f); }
}
