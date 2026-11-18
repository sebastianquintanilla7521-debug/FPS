using System.Collections;
using UnityEngine;

/// <summary>One room investigation awakens every authored cabinet mimic in a staggered broadcast.</summary>
[RequireComponent(typeof(Collider))]
public sealed class MotelMimicDirector : MonoBehaviour
{
    [SerializeField] MimicCabinetWake[] cabinetMimics = System.Array.Empty<MimicCabinetWake>();
    [SerializeField, Min(0f)] float secondsBetweenWakes = 1.15f;
    [SerializeField, Min(1)] int maximumActiveMimics = 3;
    [SerializeField] string encounterObjectiveId = "RunToYourRoom";
    [SerializeField, TextArea] string encounterObjective = "Run to your room.";
    [SerializeField] string safeObjectiveId = "WashAndSleep";
    [SerializeField, TextArea] string safeObjective = "Wash your face and go to bed.";
    bool started, ended, spawnRoutineRunning;
    int nextMimic, activeMimics;

    void Awake()
    {
        foreach (var mimic in cabinetMimics) if (mimic) mimic.Died += OnMimicDied;
    }
    void OnDestroy() { foreach (var mimic in cabinetMimics) if (mimic) mimic.Died -= OnMimicDied; }

    void Reset() { GetComponent<Collider>().isTrigger = true; }
    void OnValidate() { var trigger = GetComponent<Collider>(); if (trigger) trigger.isTrigger = true; }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || started) return;
        BeginEncounter();
    }

    public void BeginEncounter()
    {
        if (started) return;
        started = true;
        if (GameObjectiveSystem.Instance) GameObjectiveSystem.Instance.SetObjective(encounterObjectiveId, encounterObjective);
        StartNextWave();
    }

    void StartNextWave()
    {
        if (!spawnRoutineRunning && !ended && nextMimic < cabinetMimics.Length && activeMimics < maximumActiveMimics)
            StartCoroutine(WakeMimics());
    }

    IEnumerator WakeMimics()
    {
        spawnRoutineRunning = true;
        while (!ended && nextMimic < cabinetMimics.Length && activeMimics < maximumActiveMimics)
        {
            var mimic = cabinetMimics[nextMimic++];
            if (mimic) { mimic.Wake(); activeMimics++; }
            if (secondsBetweenWakes > 0f) yield return new WaitForSeconds(secondsBetweenWakes);
        }
        spawnRoutineRunning = false;
    }

    void OnMimicDied(MimicCabinetWake mimic)
    {
        activeMimics = Mathf.Max(0, activeMimics - 1);
        StartNextWave();
    }

    public void EnterSafeRoom()
    {
        if (!started || ended) return;
        ended = true;
        StopAllCoroutines();
        foreach (var mimic in cabinetMimics) if (mimic) mimic.HideForSafeRoom();
        if (GameObjectiveSystem.Instance) GameObjectiveSystem.Instance.SetObjective(safeObjectiveId, safeObjective);
    }
}
