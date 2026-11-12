using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField] int maxHealth = 60;
    [SerializeField, Range(0,1)] float batteryDropChance = .35f;
    [SerializeField] GameObject batteryPickupPrefab;
    int current;
    void Awake() => current = maxHealth;
    public void Damage(int amount) { current -= Mathf.Max(0, amount); if (current <= 0) Die(); }
    void Die() { if (batteryPickupPrefab && Random.value < batteryDropChance) Instantiate(batteryPickupPrefab, transform.position + Vector3.up * .25f, Quaternion.identity); Destroy(gameObject); }
}
