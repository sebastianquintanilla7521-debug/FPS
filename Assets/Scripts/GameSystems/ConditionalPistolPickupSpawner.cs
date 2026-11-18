using UnityEngine;

/// <summary>Places the hallway fallback pistol only if the player skipped the room pickup.</summary>
[RequireComponent(typeof(Collider))]
public sealed class ConditionalPistolPickupSpawner : MonoBehaviour
{
    [SerializeField] GameObject pistolPickupPrefab;
    [SerializeField] Transform spawnPoint;
    [SerializeField] bool destroyTriggerAfterCheck = true;
    bool checkedPlayer;

    void Reset() { GetComponent<Collider>().isTrigger = true; }

    void OnTriggerEnter(Collider other)
    {
        if (checkedPlayer || !other.CompareTag("Player")) return;
        checkedPlayer = true;
        var weapons = other.GetComponentInParent<WeaponSystem>();
        if ((!weapons || !weapons.HasPistol) && pistolPickupPrefab)
        {
            var point = spawnPoint ? spawnPoint : transform;
            Instantiate(pistolPickupPrefab, point.position, point.rotation);
        }
        if (destroyTriggerAfterCheck) Destroy(gameObject);
    }
}
