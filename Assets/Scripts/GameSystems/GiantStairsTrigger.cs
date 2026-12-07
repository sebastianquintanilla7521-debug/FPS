using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class GiantStairsTrigger : MonoBehaviour
{
    [SerializeField] RooftopGiant giant;

    [SerializeField] bool crossRoof;
    public bool IsCrossRoof => crossRoof;

    void Reset() => GetComponent<BoxCollider>().isTrigger = true;

    void OnTriggerEnter(Collider other) => CheckPlayer(other);
    void OnTriggerStay(Collider other) => CheckPlayer(other);

    void CheckPlayer(Collider other)
    {
        if (crossRoof) return; // The courtyard marks the far end of the crossover.
        if (!giant) giant = FindAnyObjectByType<RooftopGiant>();
        if (!giant || !other.TryGetComponent<SimpleFpsMotor>(out var player)) return;
        giant.TryClimbRoof(player);
    }

    void OnDrawGizmosSelected()
    {
        var box = GetComponent<BoxCollider>();
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(box.center, box.size);
    }
}
