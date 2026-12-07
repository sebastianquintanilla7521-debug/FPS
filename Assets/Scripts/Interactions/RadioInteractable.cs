using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public sealed class RadioInteractable : MonoBehaviour, IGameInteractable
{
    [SerializeField] StorySequenceTrigger storySequence;
    [SerializeField] AudioSource audioOutput;

    void Awake()
    {
        if (!audioOutput) audioOutput = GetComponent<AudioSource>();
        audioOutput.playOnAwake = false;
    }

    public string Prompt => "Answer call";
    public bool CanInteract(GameInventory inventory) => storySequence && storySequence.CanAnswerPhone;

    public void Interact(GameInventory inventory)
    {
        if (storySequence) storySequence.AnswerPhone();
    }
}
