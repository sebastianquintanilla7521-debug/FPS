using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class FallDeathBoundary : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        var player = other.GetComponentInParent<PlayerHealth>();
        if (player) player.TakeDamage(player.Current);
    }
}
