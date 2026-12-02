using UnityEngine;

/// <summary>Lets a standalone enemy prefab acquire the active Player-tagged character.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyAI))]
public sealed class EnemyPlayerAutoTarget : MonoBehaviour
{
    [SerializeField] string playerTag = "Player";
    [SerializeField, Min(0f)] float chaseRange = 30f;
    [SerializeField, Min(.1f)] float retryInterval = .5f;

    EnemyAI enemyAI;
    Transform currentTarget;
    float nextSearchTime;

    void Awake()
    {
        enemyAI = GetComponent<EnemyAI>();
        AcquirePlayer();
    }

    void Update()
    {
        if (currentTarget && currentTarget.gameObject.activeInHierarchy) return;
        if (Time.time < nextSearchTime) return;
        nextSearchTime = Time.time + retryInterval;
        AcquirePlayer();
    }

    void AcquirePlayer()
    {
        if (!enemyAI) enemyAI = GetComponent<EnemyAI>();
        if (!enemyAI || string.IsNullOrEmpty(playerTag)) return;

        var motor = FindFirstObjectByType<SimpleFpsMotor>();
        GameObject player = motor && motor.CompareTag(playerTag) ? motor.gameObject : GameObject.FindGameObjectWithTag(playerTag);
        if (!player) return;

        currentTarget = player.transform;
        enemyAI.SetChaseRange(chaseRange);
        enemyAI.SetTarget(currentTarget);
    }
}
