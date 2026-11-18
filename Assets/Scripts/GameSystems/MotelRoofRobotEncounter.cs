using System.Collections;
using UnityEngine;
using UnityEngine.Playables;

/// <summary>Roof reveal and run-or-fight encounter setup for the motel's giant robot.</summary>
[RequireComponent(typeof(Collider))]
public sealed class MotelRoofRobotEncounter : MonoBehaviour
{
    [SerializeField] Animator roofAnimator;
    [SerializeField] string roofLiftTrigger = "LiftRoof";
    [SerializeField] PlayableDirector roofLiftTimeline;
    [SerializeField] RobotFaceLaser robot;
    [SerializeField] GameObject[] revealOnTrigger = System.Array.Empty<GameObject>();
    [SerializeField] string objectiveId = "ReachTheCar";
    [SerializeField, TextArea] string objectiveText = "Run to your car or stop the robot.";
    bool started;

    void Reset() { GetComponent<Collider>().isTrigger = true; }
    void OnValidate() { var trigger = GetComponent<Collider>(); if (trigger) trigger.isTrigger = true; }

    void OnTriggerEnter(Collider other)
    {
        if (started || !other.CompareTag("Player")) return;
        started = true;
        foreach (var obj in revealOnTrigger) if (obj) obj.SetActive(true);
        if (GameObjectiveSystem.Instance) GameObjectiveSystem.Instance.SetObjective(objectiveId, objectiveText);
        if (roofAnimator && !string.IsNullOrEmpty(roofLiftTrigger)) roofAnimator.SetTrigger(roofLiftTrigger);
        StartCoroutine(BeginRobot(other.transform.root));
    }

    IEnumerator BeginRobot(Transform player)
    {
        if (roofLiftTimeline)
        {
            roofLiftTimeline.timeUpdateMode = DirectorUpdateMode.UnscaledGameTime;
            roofLiftTimeline.Play();
            double elapsed = 0;
            while (roofLiftTimeline && elapsed < roofLiftTimeline.duration && roofLiftTimeline.state == PlayState.Playing)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
            if (roofLiftTimeline && roofLiftTimeline.state == PlayState.Playing) roofLiftTimeline.Stop();
        }
        if (robot) robot.Begin(player);
    }
}
