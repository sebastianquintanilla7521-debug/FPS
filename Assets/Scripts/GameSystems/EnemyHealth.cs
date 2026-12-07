using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField] int maxHealth = 60;
    [SerializeField, Range(0,1)] float batteryDropChance = .35f;
    [SerializeField] GameObject batteryPickupPrefab;
    [SerializeField] GameObject shotgunAmmoPickupPrefab;
    int current;
    bool dying;
    public int Current => current;
    public int Maximum => Mathf.Max(1, maxHealth);
    public float HealthFraction => Mathf.Clamp01((float)current / Maximum);
    public event System.Action<float> HealthChanged;
    public event System.Action Died;
    void Awake() => current = maxHealth;
    public void ConfigureBatteryDrop(GameObject pickup, float chance) { batteryPickupPrefab = pickup; batteryDropChance = Mathf.Clamp01(chance); }
    public void Damage(int amount) => Damage(amount, transform.position + transform.forward);
    public void Damage(int amount, Vector3 attackerPosition)
    {
        if (dying || current <= 0 || amount <= 0) return;
        current = Mathf.Max(0, current - amount);
        try { HealthChanged?.Invoke(HealthFraction); }
        finally { if (current <= 0) Die(attackerPosition); }
    }

    void Die(Vector3 attackerPosition)
    {
        if (dying) return;
        dying = true;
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
        // Place loot beside the enemy, then snap it to the first floor surface below.
        // Spawning at the enemy pivot can leave it inside the body/collider; that can
        // push the pickup upward and make it look as though the corpse is floating.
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

    public void FinishDeathAnimation() => Destroy(gameObject);
}
