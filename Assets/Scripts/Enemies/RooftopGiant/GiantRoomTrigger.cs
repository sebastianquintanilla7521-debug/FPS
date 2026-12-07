using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class GiantRoomTrigger : MonoBehaviour
{
    RooftopGiant giant;
    void Awake() => giant = GetComponentInParent<RooftopGiant>();
    void OnTriggerEnter(Collider other) => Check(other);
    void OnTriggerStay(Collider other) => Check(other);

    void Check(Collider other)
    {
        var player = other.GetComponentInParent<SimpleFpsMotor>();
        if (player) giant.TryReveal(player);
    }
}
