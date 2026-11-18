using UnityEngine;

/// <summary>Soft level-edge box. Players are returned to their last valid position on exit.</summary>
[RequireComponent(typeof(BoxCollider))]
public sealed class PlayerCollisionBoundary : MonoBehaviour
{
    [SerializeField] bool includeVerticalBounds = true;
    Vector3 lastSafePosition;
    Quaternion lastSafeRotation;
    bool hasSafePosition;

    void Reset() { GetComponent<BoxCollider>().isTrigger = true; }
    void OnTriggerEnter(Collider other) { Remember(other); }
    void OnTriggerStay(Collider other) { Remember(other); }
    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player") || !hasSafePosition) return;
        var player = other.GetComponentInParent<SimpleFpsMotor>();
        if (player) player.Teleport(lastSafePosition, lastSafeRotation);
        else other.transform.root.SetPositionAndRotation(lastSafePosition, lastSafeRotation);
    }
    void Remember(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        lastSafePosition = other.transform.root.position;
        lastSafeRotation = other.transform.root.rotation;
        hasSafePosition = true;
    }
    void OnDrawGizmos() { Gizmos.color = new Color(.2f, .7f, .85f, .12f); var box=GetComponent<BoxCollider>();if(box){Gizmos.matrix=transform.localToWorldMatrix;Gizmos.DrawCube(box.center,box.size);Gizmos.color=new Color(.2f,.85f,1f,.8f);Gizmos.DrawWireCube(box.center,box.size);} }
}
