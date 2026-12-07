using UnityEngine;

public sealed class MotelRoomNightDoor : MonoBehaviour
{
    [SerializeField] string lockAfterObjective = "WashFace";
    [SerializeField, TextArea] string response = "It's pretty late. I should probably call it a night.";
    DoorInteractable door;

    void Awake() => door = GetComponent<DoorInteractable>();
    void OnEnable()
    {
        GameObjectiveSystem.ObjectiveCompleted += OnObjectiveCompleted;
        RunProgress.RunReset += OnRunReset;
        OnRunReset();
    }
    void OnDisable()
    {
        GameObjectiveSystem.ObjectiveCompleted -= OnObjectiveCompleted;
        RunProgress.RunReset -= OnRunReset;
    }
    void OnObjectiveCompleted(string id)
    {
        if (id == lockAfterObjective) door?.LockForNight(response);
        else if (id == "Sleep") door?.UnlockAfterNight();
    }
    void OnRunReset()
    {
        if (GameObjectiveSystem.IsComplete("Sleep")) door?.UnlockAfterNight();
        else if (GameObjectiveSystem.IsComplete(lockAfterObjective)) door?.LockForNight(response);
    }
}
