using UnityEngine;

/// <summary>Player-only trigger that applies lethal fall damage and uses the normal respawn path.</summary>
[RequireComponent(typeof(BoxCollider))]
public sealed class DeathBoundaryVolume : MonoBehaviour
{
    [SerializeField] bool lethal = true;
    [SerializeField, Min(1)] int damage = 9999;
    void Reset() { GetComponent<BoxCollider>().isTrigger = true; }
    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        var health = other.GetComponentInParent<PlayerHealth>();
        if (health) health.Damage(lethal ? health.Current : damage);
    }
    void OnDrawGizmos() { Gizmos.color = new Color(.85f, .12f, .08f, .22f); var box=GetComponent<BoxCollider>(); if(box){Gizmos.matrix=transform.localToWorldMatrix;Gizmos.DrawCube(box.center,box.size);} }
}
