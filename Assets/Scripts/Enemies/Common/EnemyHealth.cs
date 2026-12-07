using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField] int maxHealth = 60;
    [SerializeField, Range(0,1)] float batteryDropChance = .35f;
    [SerializeField] GameObject batteryPickupPrefab;
    [SerializeField] GameObject shotgunAmmoPickupPrefab;
    int current;
    public int Current => current;
    public int Maximum => Mathf.Max(1, maxHealth);
    public float HealthFraction => Mathf.Clamp01((float)current / Maximum);
    public event System.Action<float> HealthChanged;
    public event System.Action Died;
    void Awake() => current = maxHealth;
    public void TakeDamage(int amount, Vector3 attackerPosition)
    {
        if (current <= 0 || amount <= 0) return;
        current = Mathf.Max(0, current - amount);
        bool lethalHit = current == 0;
        try { HealthChanged?.Invoke(HealthFraction); }
        finally { if (lethalHit) Die(attackerPosition); }
    }

    void Die(Vector3 attackerPosition)
    {
        Died?.Invoke();
        var audioProfile = GetComponent<EnemyAudioProfile>();
        if(audioProfile)audioProfile.PlayDeath();else GameAudioDirector.Play(GameAudioCue.EnemyDeath, transform.position);
        if (TryGetComponent<RotaryStalker>(out _) && shotgunAmmoPickupPrefab)
            SpawnDrop(shotgunAmmoPickupPrefab);
        else if (TryGetComponent<TVHeadEnemyBehavior>(out _) && batteryPickupPrefab && Random.value < batteryDropChance)
            SpawnDrop(batteryPickupPrefab);
        var deathAnimation = GetComponent<TVHeadDeathAnimation>();
        if (deathAnimation && deathAnimation.TryPlay(attackerPosition)) return;
        Destroy(gameObject);
    }

    void SpawnDrop(GameObject pickup)
    {
        Vector2 direction = Random.insideUnitCircle;
        if (direction.sqrMagnitude < .01f) direction = Vector2.right;
        direction.Normalize();
        Vector3 dropPosition = transform.position + new Vector3(direction.x, 0f, direction.y) * .75f;
        Vector3 rayOrigin = dropPosition + Vector3.up * .75f;
        float floorY = transform.position.y;
        float nearestDistance = float.PositiveInfinity;
        foreach (var hit in Physics.RaycastAll(rayOrigin, Vector3.down, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider == null || hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform))
                continue;
            if (hit.collider.GetComponentInParent<PlayerHealth>() || hit.collider.GetComponentInParent<EnemyHealth>())
                continue;
            if (hit.distance < nearestDistance)
            {
                nearestDistance = hit.distance;
                floorY = hit.point.y;
            }
        }
        dropPosition.y = floorY + .25f;
        Instantiate(pickup, dropPosition, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
    }

}
