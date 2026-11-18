using UnityEngine;

/// <summary>Attach beside an interactable or trigger to advance the objective flow.</summary>
public sealed class ObjectiveRelay : MonoBehaviour
{
    [SerializeField] string completeId;
    [SerializeField] string nextId;
    [TextArea, SerializeField] string nextText;
    [SerializeField] GameObject[] enableOnComplete;
    [SerializeField] GameObject[] disableOnComplete;
    [SerializeField] bool destroySelfAfter;

    public void Fire()
    {
        var objectives = GameObjectiveSystem.Instance;
        if (objectives)
        {
            objectives.CompleteObjective(completeId);
            if (!string.IsNullOrEmpty(nextId)) objectives.SetObjective(nextId, nextText);
        }
        SetObjects(enableOnComplete, true);
        SetObjects(disableOnComplete, false);
        if (destroySelfAfter) Destroy(gameObject);
    }

    static void SetObjects(GameObject[] list, bool value)
    {
        if (list == null) return;
        foreach (var item in list) if (item) item.SetActive(value);
    }
}
