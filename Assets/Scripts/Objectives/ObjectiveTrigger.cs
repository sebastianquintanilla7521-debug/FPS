using UnityEngine;

[RequireComponent(typeof(Collider))]
public sealed class ObjectiveTrigger : MonoBehaviour
{
    [SerializeField] string completeId;
    [SerializeField] string nextId;
    [TextArea, SerializeField] string nextText;
    [SerializeField] GameObject[] enableWhenEntered;
    [SerializeField] GameObject[] removeWhenEntered;
    [SerializeField] bool oneShot = true;
    bool fired;

    void Reset() { GetComponent<Collider>().isTrigger = true; }
    void OnTriggerEnter(Collider other)
    {
        if (fired && oneShot || !other.CompareTag("Player")) return;
        fired = true;
        var objectives = GameObjectiveSystem.Instance;
        if (objectives)
        {
            objectives.CompleteObjective(completeId);
            if (!string.IsNullOrEmpty(nextId)) objectives.SetObjective(nextId, nextText);
        }
        SetObjects(enableWhenEntered, true);
        SetObjects(removeWhenEntered, false);
    }

    static void SetObjects(GameObject[] objects, bool state)
    {
        if (objects == null) return;
        foreach (var item in objects) if (item) item.SetActive(state);
    }
}
