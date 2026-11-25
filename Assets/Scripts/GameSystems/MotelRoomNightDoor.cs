using UnityEngine;

/// <summary>Closes and locks the room door after the player washes up for the night.</summary>
public sealed class MotelRoomNightDoor : MonoBehaviour
{
    [SerializeField] string lockAfterObjective = "WashFace";
    [SerializeField, TextArea] string response = "It's pretty late. I should probably call it a night.";
    DoorInteractable door;
    LinkedRoomDoorway linkedDoor;

    void Awake() { door = GetComponent<DoorInteractable>(); linkedDoor = GetComponent<LinkedRoomDoorway>(); }
    void OnEnable()
    {
        GameObjectiveSystem.ObjectiveCompleted += OnObjectiveCompleted;
        GameSaveSystem.SaveStateRestored += OnSaveRestored;
        if (ObjectiveIsComplete("Sleep")) UnlockAfterNight();
        else if (ObjectiveIsComplete(lockAfterObjective)) LockForNight();
    }
    void OnDisable()
    {
        GameObjectiveSystem.ObjectiveCompleted -= OnObjectiveCompleted;
        GameSaveSystem.SaveStateRestored -= OnSaveRestored;
    }
    void OnObjectiveCompleted(string id)
    {
        if (id == lockAfterObjective) LockForNight();
        else if (id == "Sleep") UnlockAfterNight();
    }
    void OnSaveRestored()
    {
        if (ObjectiveIsComplete("Sleep")) UnlockAfterNight();
        else if (ObjectiveIsComplete(lockAfterObjective)) LockForNight();
    }
    void LockForNight()
    {
        if (!door) door = GetComponent<DoorInteractable>();
        if (!linkedDoor) linkedDoor = GetComponent<LinkedRoomDoorway>();
        if (door) door.LockForNight(response);
        if (linkedDoor) linkedDoor.LockForNight(response);
    }
    void UnlockAfterNight()
    {
        if (!door) door = GetComponent<DoorInteractable>();
        if (!linkedDoor) linkedDoor = GetComponent<LinkedRoomDoorway>();
        if (door) door.UnlockAfterNight();
        if (linkedDoor) linkedDoor.UnlockAfterNight();
    }

    static bool ObjectiveIsComplete(string id)
    {
        var system = GameObjectiveSystem.Instance;
        if (!system) return false;
        foreach (var objective in system.Objectives)
            if (objective != null && objective.id == id) return objective.complete;
        return false;
    }
}
