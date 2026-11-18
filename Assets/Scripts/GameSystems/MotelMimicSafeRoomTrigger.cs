using UnityEngine;

[RequireComponent(typeof(Collider))]
public sealed class MotelMimicSafeRoomTrigger : MonoBehaviour
{
    [SerializeField] MotelMimicDirector director;
    void Reset() { GetComponent<Collider>().isTrigger = true; }
    void OnValidate() { var trigger = GetComponent<Collider>(); if (trigger) trigger.isTrigger = true; }
    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (!director) director = FindFirstObjectByType<MotelMimicDirector>();
        if (director) director.EnterSafeRoom();
    }
}
