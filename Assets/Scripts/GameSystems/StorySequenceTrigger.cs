using System.Collections;
using UnityEngine;

/// <summary>Fire-and-forget opening/story beat. Voice clips never lock player movement.</summary>
[RequireComponent(typeof(Collider))]
public sealed class StorySequenceTrigger : MonoBehaviour
{
    [SerializeField] bool requirePhoneAnswer;
    [SerializeField] string objectiveOnEnterId = "ReachReception";
    [SerializeField] AudioSource voiceSource;
    [SerializeField] AudioClip voiceLine;
    [TextArea, SerializeField] string subtitle = "I'm sorry, I had an emergency. You're free to go to your room.";
    [SerializeField, Min(0f)] float subtitleSeconds = 5f;
    [SerializeField, Min(0f)] float keyAppearDelay = 1f;
    [SerializeField] GameObject keyReward;
    [SerializeField] Transform keySpawnPoint;
    [SerializeField] string nextObjectiveId = "CollectRoomKey";
    [TextArea, SerializeField] string nextObjective = "Pick up the glowing room key.";
    [SerializeField, Tooltip("Turn on motel room lights after the key appears.")] GameObject[] enableWhenKeyAppears = System.Array.Empty<GameObject>();
    [SerializeField, Tooltip("Remove the reception-area barriers after the key appears.")] GameObject[] disableWhenKeyAppears = System.Array.Empty<GameObject>();
    [SerializeField] bool playOnlyOnce = true;
    [SerializeField] string saveFlagId = "ReceptionVoicemailPlayed";
    bool played;
    AudioClip messageClip;

    void Awake()
    {
        // The phone AudioSource is reserved for its proximity ringtone. Message audio
        // comes from Voice Line or RadioInteractable's Recording field.
        messageClip = voiceLine;
        if (voiceSource && (requirePhoneAnswer || voiceSource.GetComponent<ProximityAudioTrigger>()))
        {
            var originalSource = voiceSource;
            var voicemailSource = gameObject.AddComponent<AudioSource>();
            voicemailSource.playOnAwake = false;
            voicemailSource.outputAudioMixerGroup = originalSource.outputAudioMixerGroup;
            voicemailSource.spatialBlend = originalSource.spatialBlend;
            voicemailSource.volume = originalSource.volume;
            voicemailSource.minDistance = originalSource.minDistance;
            voicemailSource.maxDistance = originalSource.maxDistance;
            voicemailSource.clip = messageClip;
            if (messageClip && originalSource.clip == messageClip) originalSource.clip = null;
            voiceSource = voicemailSource;
        }
    }

    public bool CanAnswerPhone => requirePhoneAnswer && !(played && playOnlyOnce);
    public void UseFallbackMessage(AudioClip clip)
    {
        if (messageClip || !clip) return;
        messageClip = clip;
        if (voiceSource) voiceSource.clip = clip;
    }
    public void AnswerPhone(Transform player) { if (CanAnswerPhone) BeginStoryBeat(player ? player : transform); }

    void Reset() { GetComponent<Collider>().isTrigger = true; }
    void OnValidate() { var trigger = GetComponent<Collider>(); if (trigger) trigger.isTrigger = true; }

    void Start()
    {
        played = GameSaveSystem.HasStoryFlag(saveFlagId);
        RestoreBeatState();
    }

    void OnEnable() { GameSaveSystem.SaveStateRestored += RestoreBeatState; }
    void OnDisable() { GameSaveSystem.SaveStateRestored -= RestoreBeatState; }

    void OnTriggerEnter(Collider other)
    {
        if (requirePhoneAnswer || played && playOnlyOnce || !other.CompareTag("Player")) return;
        BeginStoryBeat(other.transform.root);
    }

    void BeginStoryBeat(Transform player)
    {
        played = true;
        GameSaveSystem.MarkStoryFlag(saveFlagId);
        if (GameObjectiveSystem.Instance)
        {
            GameObjectiveSystem.Instance.CompleteObjective(objectiveOnEnterId);
            GameObjectiveSystem.Instance.ShowSubtitle(subtitle, subtitleSeconds);
        }
        if (voiceSource && messageClip) voiceSource.PlayOneShot(messageClip);
        StartCoroutine(CompleteStoryBeat());
    }

    void RestoreBeatState()
    {
        played = GameSaveSystem.HasStoryFlag(saveFlagId);
        if (!played)
        {
            if (keyReward) keyReward.SetActive(false);
            foreach (var obj in enableWhenKeyAppears) if (obj) obj.SetActive(false);
            foreach (var obj in disableWhenKeyAppears) if (obj) obj.SetActive(true);
            return;
        }
        bool keyCollected = IsObjectiveComplete("CollectRoomKey");
        if (keyReward)
        {
            if (keySpawnPoint) keyReward.transform.SetPositionAndRotation(keySpawnPoint.position, keySpawnPoint.rotation);
            keyReward.SetActive(!keyCollected);
            if (!keyCollected) MakeKeyReadable(keyReward);
        }
        foreach (var obj in enableWhenKeyAppears) if (obj) obj.SetActive(true);
        foreach (var obj in disableWhenKeyAppears) if (obj) obj.SetActive(false);
    }

    static bool IsObjectiveComplete(string id)
    {
        var system = GameObjectiveSystem.Instance;
        if (!system) return false;
        foreach (var objective in system.Objectives)
            if (objective != null && objective.id == id) return objective.complete;
        return false;
    }

    IEnumerator CompleteStoryBeat()
    {
        if (keyAppearDelay > 0f) yield return new WaitForSeconds(keyAppearDelay);
        if (keyReward)
        {
            if (keySpawnPoint) keyReward.transform.SetPositionAndRotation(keySpawnPoint.position, keySpawnPoint.rotation);
            keyReward.SetActive(true);
            MakeKeyReadable(keyReward);
        }
        foreach (var obj in enableWhenKeyAppears) if (obj) obj.SetActive(true);
        foreach (var obj in disableWhenKeyAppears) if (obj) obj.SetActive(false);
        if (GameObjectiveSystem.Instance) GameObjectiveSystem.Instance.SetObjective(nextObjectiveId, nextObjective);
    }

    static void MakeKeyReadable(GameObject key)
    {
        var renderer = key.GetComponentInChildren<Renderer>();
        if (renderer && renderer.material.HasProperty("_EmissionColor"))
        {
            renderer.material.EnableKeyword("_EMISSION");
            renderer.material.SetColor("_EmissionColor", new Color(1f, .58f, .12f) * 1.5f);
        }
        if (!key.GetComponentInChildren<Light>())
        {
            var glow = new GameObject("StoryKeyGlow");
            glow.transform.SetParent(key.transform, false);
            var light = glow.AddComponent<Light>();
            light.color = new Color(1f, .58f, .12f);
            light.intensity = 1.5f;
            light.range = 2.2f;
        }
    }
}
