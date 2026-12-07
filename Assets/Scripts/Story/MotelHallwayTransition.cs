using UnityEngine;

[RequireComponent(typeof(Collider))]
public sealed class MotelHallwayTransition : MonoBehaviour
{
    [SerializeField] Transform teleportDestination;
    [SerializeField] GameObject hallwayVisuals;
    [SerializeField] string requiredObjectiveId = "Sleep";
    [SerializeField, Min(0f)] float reentryCooldown = .8f;

    static float nextTeleportTime;

    void Start() => RefreshSleepGate();

    void OnEnable()
    {
        GameObjectiveSystem.ObjectiveCompleted += OnObjectiveCompleted;
        RunProgress.RunReset += RefreshSleepGate;
        RefreshSleepGate();
    }

    void OnDisable()
    {
        GameObjectiveSystem.ObjectiveCompleted -= OnObjectiveCompleted;
        RunProgress.RunReset -= RefreshSleepGate;
    }

    void OnObjectiveCompleted(string id)
    {
        if (id == requiredObjectiveId) RefreshSleepGate();
    }

    void RefreshSleepGate()
    {
        ResolveTeleportDestination();
        bool unlocked = GameObjectiveSystem.IsComplete(requiredObjectiveId);
        if (hallwayVisuals && hallwayVisuals.activeSelf != unlocked)
            hallwayVisuals.SetActive(unlocked);
    }

    void Reset()
    {
        var trigger = GetComponent<Collider>();
        if (trigger) trigger.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        ResolveTeleportDestination();
        var playerMotor = other.GetComponentInParent<SimpleFpsMotor>();
        bool isPlayer = other.CompareTag("Player") || (playerMotor && playerMotor.CompareTag("Player"));
        if (!GameObjectiveSystem.IsComplete(requiredObjectiveId) || !isPlayer || !teleportDestination || Time.time < nextTeleportTime)
            return;

        nextTeleportTime = Time.time + reentryCooldown;
        if (playerMotor) playerMotor.Teleport(teleportDestination.position, teleportDestination.rotation);
        else other.transform.SetPositionAndRotation(teleportDestination.position, teleportDestination.rotation);
    }

    void ResolveTeleportDestination()
    {
        if (teleportDestination) return;
        var fullHallDoor = GameObject.Find("MotelHallwayMirageDoorway");
        if (fullHallDoor)
            teleportDestination = fullHallDoor.transform.Find("TeleportArrivalPoint");
    }

}
