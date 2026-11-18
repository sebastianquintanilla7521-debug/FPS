using System.Collections;
using UnityEngine;
using UnityEngine.Playables;

/// <summary>Starts the motel arrival Timeline, then returns control to the first-person player.</summary>
public sealed class MotelIntroSequence : MonoBehaviour
{
    [SerializeField] PlayableDirector introTimeline;
    [SerializeField] Transform player;
    [SerializeField] Transform playerControlStart;
    [SerializeField] Camera firstPersonCamera;
    [SerializeField] Camera cinematicCamera;
    [SerializeField, Min(0f)] float fallbackSequenceSeconds = 5f;
    [SerializeField] GameObject[] enableWhenPlayerTakesControl = System.Array.Empty<GameObject>();
    [SerializeField] GameObject[] disableWhenPlayerTakesControl = System.Array.Empty<GameObject>();
    [SerializeField] string objectiveId = "InvestigatePhone";
    [SerializeField, TextArea] string objectiveText = "Investigate the ringing telephone.";
    bool playing;

    public bool IsPlaying => playing;

    public void Begin(Transform playerTransform = null)
    {
        if (playing) return;
        if (playerTransform) player = playerTransform;
        if (!player)
        {
            var playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject) player = playerObject.transform;
        }
        if (!firstPersonCamera && player) firstPersonCamera = player.GetComponentInChildren<Camera>(true);
        StartCoroutine(PlayIntro());
    }

    IEnumerator PlayIntro()
    {
        playing = true;
        var motor = player ? player.GetComponent<SimpleFpsMotor>() : null;
        if (!introTimeline && !cinematicCamera)
        {
            if (GameObjectiveSystem.Instance) GameObjectiveSystem.Instance.SetObjective(objectiveId, objectiveText);
            playing = false;
            yield break;
        }
        if (motor) motor.enabled = false;
        if (firstPersonCamera) firstPersonCamera.enabled = false;
        if (cinematicCamera) cinematicCamera.enabled = true;

        if (introTimeline)
        {
            introTimeline.timeUpdateMode = DirectorUpdateMode.UnscaledGameTime;
            introTimeline.Play();
            double elapsed = 0;
            while (introTimeline && elapsed < introTimeline.duration && introTimeline.state == PlayState.Playing)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
            if (introTimeline && introTimeline.state == PlayState.Playing) introTimeline.Stop();
        }
        else
        {
            float elapsed = 0f;
            while (elapsed < fallbackSequenceSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        if (playerControlStart && player)
        {
            var character = player.GetComponent<CharacterController>();
            if (character) character.enabled = false;
            player.SetPositionAndRotation(playerControlStart.position, playerControlStart.rotation);
            if (character) character.enabled = true;
        }
        foreach (var obj in enableWhenPlayerTakesControl) if (obj) obj.SetActive(true);
        foreach (var obj in disableWhenPlayerTakesControl) if (obj) obj.SetActive(false);
        if (cinematicCamera) cinematicCamera.enabled = false;
        if (firstPersonCamera) firstPersonCamera.enabled = true;
        if (motor) motor.enabled = true;
        if (GameObjectiveSystem.Instance) GameObjectiveSystem.Instance.SetObjective(objectiveId, objectiveText);
        playing = false;
    }
}
