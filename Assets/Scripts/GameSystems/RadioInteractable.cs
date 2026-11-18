using UnityEngine;

/// <summary>Audio log/radio prop. Assign a voice clip and optional subtitle in the Inspector.</summary>
[RequireComponent(typeof(AudioSource))]
public sealed class RadioInteractable : MonoBehaviour, IGameInteractable
{
    [SerializeField] AudioClip recording;
    [TextArea, SerializeField] string transcript;
    [SerializeField, Min(0f)] float subtitleSeconds = 6f;
    [SerializeField] bool replayAllowed = true;
    [SerializeField] ObjectiveRelay objectiveRelay;
    [SerializeField] StorySequenceTrigger storySequence;
    [SerializeField] AudioSource audioOutput;
    AudioSource source;
    bool played;
    void Awake()
    {
        source=audioOutput?audioOutput:GetComponent<AudioSource>();
        if (!storySequence) storySequence=FindFirstObjectByType<StorySequenceTrigger>();
        if (source) source.playOnAwake=false;
    }
    void Start()
    {
        if (!storySequence) storySequence=FindFirstObjectByType<StorySequenceTrigger>();
        if (storySequence && recording) storySequence.UseFallbackMessage(recording);
    }
    public string Prompt => storySequence ? "Answer call" : "Play recording";
    public bool CanInteract(GameInventory inventory) => storySequence ? storySequence.CanAnswerPhone : recording && (!played || replayAllowed);
    public void Interact(GameInventory inventory)
    {
        if (!CanInteract(inventory)) return;
        if (storySequence) storySequence.AnswerPhone(inventory ? inventory.transform.root : transform.root);
        else
        {
            played=true;source.Stop();source.clip=recording;source.Play();
            GameAudioDirector.Play(GameAudioCue.RadioStart,transform.position);
            if(GameObjectiveSystem.Instance&&!string.IsNullOrEmpty(transcript))GameObjectiveSystem.Instance.ShowSubtitle(transcript,subtitleSeconds);
            if(objectiveRelay)objectiveRelay.Fire();
        }
    }
}
