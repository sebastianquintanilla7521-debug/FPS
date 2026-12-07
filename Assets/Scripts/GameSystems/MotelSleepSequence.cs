using System.Collections;
using UnityEngine;

/// <summary>Bed interaction with a blocked pre-wash response, camera move, fade, and daytime transition.</summary>
[RequireComponent(typeof(Collider))]
[DefaultExecutionOrder(10000)]
public sealed class MotelSleepSequence : MonoBehaviour, IGameInteractable
{
    [SerializeField] string washObjectiveId = "WashFace";
    [SerializeField] string sleepObjectiveId = "Sleep";
    [SerializeField] string morningObjectiveId = "MorningHallway";
    [SerializeField, TextArea] string morningObjectiveText = "Wake up and leave your room.";
    [SerializeField, TextArea] string washFirstResponse = "I should probably wash my face before going to bed.";
    [SerializeField] Transform sleepCameraTarget;
    [SerializeField] Transform wakeUpPoint;
    [SerializeField] Animator sleepAnimator;
    [SerializeField] string sleepTriggerName = "Sleep";
    [SerializeField, Min(.1f)] float cameraMoveSeconds = 1.4f;
    [SerializeField, Min(.1f)] float fadeSeconds = .8f;
    [SerializeField, Min(0f)] float blackHoldSeconds = .35f;
    [SerializeField] MotelDayNightCycle dayNightCycle;
    bool busy;
    float blackAlpha;

    public string Prompt => ObjectiveComplete(washObjectiveId) ? "Go to sleep" : "Try to sleep";
    public bool CanInteract(GameInventory inventory) => !busy && !ObjectiveComplete(sleepObjectiveId);

    void Reset() { var c = GetComponent<Collider>(); if (c) c.isTrigger = true; }
    void Awake() { if (!dayNightCycle) dayNightCycle = MotelDayNightCycle.Instance; }
    public void Interact(GameInventory inventory)
    {
        if (!CanInteract(inventory)) return;
        var player = inventory ? inventory.transform.root : GameObject.FindGameObjectWithTag("Player")?.transform;
        if (!ObjectiveComplete(washObjectiveId))
        {
            if (GameObjectiveSystem.Instance) GameObjectiveSystem.Instance.ShowSubtitle(washFirstResponse, 3f);
            return;
        }
        if (player) StartCoroutine(Sleep(player));
    }

    IEnumerator Sleep(Transform player)
    {
        busy = true;
        var motor = player.GetComponent<SimpleFpsMotor>();
        var interactor = player.GetComponentInChildren<PlayerInteractor>(true);
        var weapons = player.GetComponent<WeaponSystem>();
        var camera = player.GetComponentInChildren<Camera>(true);
        bool motorWasEnabled = motor && motor.enabled;
        bool interactorWasEnabled = interactor && interactor.enabled;
        bool weaponsWereEnabled = weapons && weapons.enabled;
        if (motor) motor.enabled = false;
        if (interactor) interactor.enabled = false;
        if (weapons) weapons.enabled = false;
        if (sleepAnimator && !string.IsNullOrEmpty(sleepTriggerName))
            foreach (var parameter in sleepAnimator.parameters)
                if (parameter.name == sleepTriggerName && parameter.type == AnimatorControllerParameterType.Trigger)
                { sleepAnimator.SetTrigger(sleepTriggerName); break; }

        Vector3 cameraStartPosition = camera ? camera.transform.position : Vector3.zero;
        Quaternion cameraStartRotation = camera ? camera.transform.rotation : Quaternion.identity;
        Vector3 cameraStartLocalPosition = camera ? camera.transform.localPosition : Vector3.zero;
        Quaternion cameraStartLocalRotation = camera ? camera.transform.localRotation : Quaternion.identity;
        if (camera && sleepCameraTarget)
        {
            yield return MoveCamera(camera.transform, cameraStartPosition, cameraStartRotation,
                sleepCameraTarget.position, sleepCameraTarget.rotation, cameraMoveSeconds);
        }
        yield return Fade(0f, 1f);

        if (wakeUpPoint && motor)
            motor.Teleport(wakeUpPoint.position, wakeUpPoint.rotation);
        else if (wakeUpPoint)
        {
            var controller = player.GetComponent<CharacterController>();
            bool restoreController = controller && controller.enabled;
            if (restoreController) controller.enabled = false;
            player.SetPositionAndRotation(wakeUpPoint.position, wakeUpPoint.rotation);
            if (restoreController) controller.enabled = true;
        }
        if (camera)
        {
            if (wakeUpPoint)
            {
                camera.transform.localPosition = cameraStartLocalPosition;
                camera.transform.localRotation = cameraStartLocalRotation;
            }
            else camera.transform.SetPositionAndRotation(cameraStartPosition, cameraStartRotation);
        }
        if (!dayNightCycle) dayNightCycle = MotelDayNightCycle.Instance;
        if (dayNightCycle) dayNightCycle.ApplyDay();
        yield return new WaitForSecondsRealtime(blackHoldSeconds);
        if (GameObjectiveSystem.Instance)
        {
            GameObjectiveSystem.Instance.CompleteObjective(sleepObjectiveId);
            GameObjectiveSystem.Instance.SetObjective(morningObjectiveId, morningObjectiveText);
        }
        yield return Fade(1f, 0f);
        if (motor) motor.enabled = motorWasEnabled;
        if (interactor) interactor.enabled = interactorWasEnabled;
        if (weapons) weapons.enabled = weaponsWereEnabled;
        busy = false;
    }

    IEnumerator MoveCamera(Transform camera, Vector3 fromPosition, Quaternion fromRotation, Vector3 toPosition, Quaternion toRotation, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            camera.SetPositionAndRotation(Vector3.Lerp(fromPosition, toPosition, t), Quaternion.Slerp(fromRotation, toRotation, t));
            yield return null;
        }
        camera.SetPositionAndRotation(toPosition, toRotation);
    }

    IEnumerator Fade(float from, float to)
    {
        float elapsed = 0f;
        while (elapsed < fadeSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            blackAlpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / fadeSeconds));
            yield return null;
        }
        blackAlpha = to;
    }

    static bool ObjectiveComplete(string id)
    {
        var system = GameObjectiveSystem.Instance;
        if (!system) return false;
        foreach (var objective in system.Objectives)
            if (objective != null && objective.id == id) return objective.complete;
        return false;
    }

    void OnGUI()
    {
        if (blackAlpha <= 0f) return;
        var old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, blackAlpha);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = old;
    }
}
