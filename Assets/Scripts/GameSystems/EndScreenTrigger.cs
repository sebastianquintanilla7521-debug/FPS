using System.Collections;
using UnityEngine;
using UnityEngine.Playables;

[RequireComponent(typeof(Collider))]
public sealed class EndScreenTrigger : MonoBehaviour
{
    [SerializeField] string finalObjectiveId = "FinishTheStay";
    [SerializeField] GameSessionManager session;
    [SerializeField] bool saveOnComplete;
    [SerializeField] PlayableDirector finalDriveTimeline;
    [SerializeField] Camera playerCamera;
    [SerializeField] Camera endingCamera;
    bool complete;
    void Reset() { GetComponent<Collider>().isTrigger = true; }
    void OnTriggerEnter(Collider other)
    {
        if (complete || !other.CompareTag("Player")) return;
        complete = true;
        if (GameObjectiveSystem.Instance)
        {
            GameObjectiveSystem.Instance.CompleteObjective("ReachTheCar");
        }
        if (saveOnComplete)
            GameSaveSystem.Save(other.transform.root, other.GetComponentInParent<PlayerHealth>(), other.GetComponentInParent<GameInventory>());
        if (!session) session = FindFirstObjectByType<GameSessionManager>();
        StartCoroutine(PlayEnding(other.transform.root));
    }

    IEnumerator PlayEnding(Transform player)
    {
        var motor = player ? player.GetComponent<SimpleFpsMotor>() : null;
        if (motor) motor.enabled = false;
        if (!playerCamera && player) playerCamera = player.GetComponentInChildren<Camera>(true);
        if (finalDriveTimeline)
        {
            if (playerCamera) playerCamera.enabled = false;
            if (endingCamera) endingCamera.enabled = true;
            finalDriveTimeline.timeUpdateMode = DirectorUpdateMode.UnscaledGameTime;
            finalDriveTimeline.Play();
            double elapsed = 0;
            while (finalDriveTimeline && elapsed < finalDriveTimeline.duration && finalDriveTimeline.state == PlayState.Playing)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
            if (finalDriveTimeline && finalDriveTimeline.state == PlayState.Playing) finalDriveTimeline.Stop();
        }
        if (endingCamera) endingCamera.enabled = false;
        if (playerCamera) playerCamera.enabled = true;
        if (GameObjectiveSystem.Instance)
        {
            GameObjectiveSystem.Instance.SetObjective(finalObjectiveId, "You made it back to the road.");
            GameObjectiveSystem.Instance.CompleteObjective(finalObjectiveId);
            GameObjectiveSystem.Instance.ShowSubtitle("Thank you for staying. Your room will be kept.", 5f);
        }
        if (session) session.ShowEnding();
    }
}
