using System.Collections;
using UnityEngine;

/// <summary>Reusable scene-authored story beat for entering areas or pressing the interact key.</summary>
[RequireComponent(typeof(Collider))]
public sealed class StoryActionTrigger : MonoBehaviour, IGameInteractable
{
    public enum Activation { PlayerEnters, PlayerInteracts }
    [SerializeField] Activation activation = Activation.PlayerEnters;
    [SerializeField] string requiredCompletedObjective;
    [SerializeField] string completesObjective;
    [SerializeField] string startsObjective;
    [SerializeField, TextArea] string objectiveText;
    [SerializeField, TextArea] string subtitle;
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip voiceOrCue;
    [SerializeField, Min(0f)] float subtitleSeconds = 4f;
    [SerializeField] bool waitForAudioBeforeStartingObjective;
    [SerializeField] GameObject[] activateImmediately = System.Array.Empty<GameObject>();
    [SerializeField] GameObject[] deactivateImmediately = System.Array.Empty<GameObject>();
    [SerializeField, Tooltip("Objects activate in order. Use for staggered enemy reveals/spawns.")] GameObject[] activateInOrder = System.Array.Empty<GameObject>();
    [SerializeField, Min(0f)] float secondsBetweenActivations = .5f;
    [SerializeField] string interactionPrompt = "Continue";
    [SerializeField] bool onlyOnce = true;
    [SerializeField] bool saveAfterActivation;
    [SerializeField, Tooltip("Stable unique ID to prevent this story beat replaying after Load Game.")] string saveFlagId;
    bool activated;
    Transform player;
    bool[] activateInitial, deactivateInitial, orderedInitial;

    public string Prompt => interactionPrompt;
    void Reset() { GetComponent<Collider>().isTrigger = true; }
    void OnValidate() { var trigger = GetComponent<Collider>(); if (trigger) trigger.isTrigger = true; }
    void Awake()
    {
        activateInitial = CaptureActive(activateImmediately);
        deactivateInitial = CaptureActive(deactivateImmediately);
        orderedInitial = CaptureActive(activateInOrder);
        activated = GameSaveSystem.HasStoryFlag(saveFlagId);
    }
    void OnEnable() { GameSaveSystem.SaveStateRestored += RestoreFromSave; }
    void OnDisable() { GameSaveSystem.SaveStateRestored -= RestoreFromSave; }
    public bool CanInteract(GameInventory inventory)
    {
        return activation == Activation.PlayerInteracts && (!onlyOnce || !activated) && ObjectiveRequirementMet();
    }

    public void Interact(GameInventory inventory)
    {
        if (!CanInteract(inventory)) return;
        Transform actor = inventory ? inventory.transform.root : transform.root;
        if (TryGetComponent<SinkWashSequence>(out var wash)) wash.Play(inventory, () => Run(actor));
        else Run(actor);
    }

    void OnTriggerEnter(Collider other)
    {
        if (activation != Activation.PlayerEnters || !other.CompareTag("Player") || (onlyOnce && activated) || !ObjectiveRequirementMet()) return;
        Run(other.transform.root);
    }

    bool ObjectiveRequirementMet()
    {
        if (string.IsNullOrEmpty(requiredCompletedObjective)) return true;
        var system = GameObjectiveSystem.Instance;
        if (!system) return false;
        foreach (var objective in system.Objectives)
            if (objective != null && objective.id == requiredCompletedObjective) return objective.complete;
        return false;
    }

    void Run(Transform playerRoot)
    {
        if (onlyOnce && activated) return;
        activated = true;
        GameSaveSystem.MarkStoryFlag(saveFlagId);
        player = playerRoot;
        if (GameObjectiveSystem.Instance)
        {
            GameObjectiveSystem.Instance.CompleteObjective(completesObjective);
            if (!string.IsNullOrWhiteSpace(subtitle)) GameObjectiveSystem.Instance.ShowSubtitle(subtitle, subtitleSeconds);
        }
        foreach (var obj in deactivateImmediately) if (obj) obj.SetActive(false);
        foreach (var obj in activateImmediately) if (obj) obj.SetActive(true);
        if (audioSource && voiceOrCue) audioSource.PlayOneShot(voiceOrCue);
        if (saveAfterActivation)
            GameSaveSystem.Save(player, player ? player.GetComponent<PlayerHealth>() : null, player ? player.GetComponent<GameInventory>() : null);
        StartCoroutine(FinishBeat());
    }

    IEnumerator FinishBeat()
    {
        float delay = waitForAudioBeforeStartingObjective && voiceOrCue ? voiceOrCue.length : 0f;
        delay = Mathf.Max(delay, subtitleSeconds);
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        foreach (var obj in activateInOrder)
        {
            if (obj) obj.SetActive(true);
            if (secondsBetweenActivations > 0f) yield return new WaitForSecondsRealtime(secondsBetweenActivations);
        }
        if (!string.IsNullOrWhiteSpace(startsObjective) && GameObjectiveSystem.Instance)
            GameObjectiveSystem.Instance.SetObjective(startsObjective, objectiveText);
    }

    void RestoreFromSave()
    {
        activated = GameSaveSystem.HasStoryFlag(saveFlagId);
        ApplySavedObjects(activateImmediately, activateInitial, activated, true);
        ApplySavedObjects(deactivateImmediately, deactivateInitial, activated, false);
        ApplySavedObjects(activateInOrder, orderedInitial, activated, true);
    }

    static bool[] CaptureActive(GameObject[] objects)
    {
        var result = new bool[objects == null ? 0 : objects.Length];
        for (int i = 0; i < result.Length; i++) result[i] = objects[i] && objects[i].activeSelf;
        return result;
    }

    static void ApplySavedObjects(GameObject[] objects, bool[] initial, bool activated, bool triggeredActive)
    {
        if (objects == null) return;
        for (int i = 0; i < objects.Length; i++)
        {
            if (!objects[i]) continue;
            bool startActive = initial != null && i < initial.Length && initial[i];
            objects[i].SetActive(activated ? triggeredActive : startActive);
        }
    }
}
