using System;
using System.Collections;
using UnityEngine;

public sealed class SinkWashSequence : MonoBehaviour
{
    [SerializeField] Vector3 basinCenter = new Vector3(0f, .88f, 0f);
    [SerializeField] AudioClip splash;

    [SerializeField] bool originalMotelSink;
    [SerializeField] Vector3 returnStandingPoint = new Vector3(0f, 0f, 1.05f);
    public static SinkWashSequence OriginalSink { get; private set; }
    public bool IsPlaying => playing;

    Camera view;
    Quaternion originalLook;
    SimpleFpsMotor motor;
    PlayerInteractor interaction;
    WeaponSystem weapon;
    FlashlightSystem pausedFlashlight;
    bool restoreMotor, restoreInteraction, restoreWeapon, playing;
    AudioSource water;
    float black;

    void Awake()
    {
        water = gameObject.AddComponent<AudioSource>();
        water.playOnAwake = false;
        water.spatialBlend = .65f;
    }

    void OnEnable()
    {
        if (originalMotelSink) OriginalSink = this;
        GameSaveSystem.SaveStateRestored += Cancel;
    }
    void OnDisable()
    {
        if (OriginalSink == this) OriginalSink = null;
        GameSaveSystem.SaveStateRestored -= Cancel;
        Cancel();
    }

    public void Play(GameInventory inventory, Action whenFinished, SinkWashSequence destination = null)
    {
        if (playing) return;
        var actor = inventory ? inventory.transform.root : null;
        view = actor ? actor.GetComponentInChildren<Camera>() : null;
        if (!view) { whenFinished?.Invoke(); return; }

        if (destination)
        {
            var flashlight = actor.GetComponentInChildren<FlashlightSystem>();
            if (flashlight)
            {
                flashlight.TurnOff();
                if (flashlight.enabled)
                {
                    pausedFlashlight = flashlight;
                    flashlight.enabled = false;
                }
            }
        }
        motor = actor.GetComponentInChildren<SimpleFpsMotor>();
        if (originalMotelSink && motor)
        {
            // Return to the side of the basin where the player actually stood.
            returnStandingPoint = transform.InverseTransformPoint(motor.transform.position);
        }
        interaction = actor.GetComponentInChildren<PlayerInteractor>();
        weapon = actor.GetComponentInChildren<WeaponSystem>();
        restoreMotor = motor && motor.enabled;
        restoreInteraction = interaction && interaction.enabled;
        restoreWeapon = weapon && weapon.enabled;
        playing = true;
        originalLook = view.transform.localRotation;
        if (restoreMotor) motor.enabled = false;
        if (restoreInteraction) interaction.enabled = false;
        if (restoreWeapon) weapon.enabled = false;
        StartCoroutine(Wash(whenFinished, destination));
    }

    Quaternion BasinLook(SinkWashSequence sink)
    {
        Vector3 aim = sink.transform.TransformPoint(sink.basinCenter) - view.transform.position;
        Quaternion towardsBowl = view.transform.rotation;
        if (aim.sqrMagnitude > .001f)
            towardsBowl = Quaternion.LookRotation(aim, Mathf.Abs(aim.normalized.y) > .99f ? view.transform.forward : Vector3.up);
        if (view.transform.parent)
            towardsBowl = Quaternion.Inverse(view.transform.parent.rotation) * towardsBowl;
        return towardsBowl;
    }

    IEnumerator Wash(Action whenFinished, SinkWashSequence destination)
    {
        Quaternion towardsBowl = BasinLook(this);
        yield return Blend(originalLook, towardsBowl, 0f, 0f, .58f);
        yield return Blend(towardsBowl, towardsBowl, 0f, 1f, .26f);
        if (splash) water.PlayOneShot(splash);
        yield return new WaitForSeconds(.17f);
        bool returnedToMotel = destination && destination.originalMotelSink && motor && view;
        if (destination && motor && view)
        {
            Vector3 feet = destination.transform.TransformPoint(destination.returnStandingPoint);
            Vector3 forward = Vector3.ProjectOnPlane(destination.transform.TransformPoint(destination.basinCenter) - feet, Vector3.up);
            Quaternion facing = forward.sqrMagnitude > .0001f ? Quaternion.LookRotation(forward) : motor.transform.rotation;
            motor.Teleport(feet, facing);
            if (returnedToMotel)
            {
                GameSaveSystem.MarkStoryFlag(RoofEscapeCar.ReturnFlag);
                FindAnyObjectByType<RooftopGiant>()?.Begin(motor.transform);
            }
            towardsBowl = BasinLook(destination);
            view.transform.localRotation = towardsBowl;
        }
        yield return new WaitForSeconds(.17f);
        yield return Blend(towardsBowl, towardsBowl, 1f, 0f, .35f);
        yield return Blend(towardsBowl, originalLook, 0f, 0f, .64f);
        RestoreView();
        if (returnedToMotel)
        {
            GameObjectiveSystem.Instance?.CompleteObjective(PoolRoomSink.WashObjective);
            GameObjectiveSystem.Instance?.SetObjective("ReachTheCar", "Get to your car.", true);
        }
        whenFinished?.Invoke();
    }

    IEnumerator Blend(Quaternion from, Quaternion to, float startAlpha, float endAlpha, float duration)
    {
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            if (view) view.transform.localRotation = Quaternion.Slerp(from, to, t);
            black = Mathf.Lerp(startAlpha, endAlpha, t);
            yield return null;
        }
        if (view) view.transform.localRotation = to;
        black = endAlpha;
    }

    void Cancel()
    {
        if (!playing) return;
        StopAllCoroutines();
        water.Stop();
        RestoreView();
    }

    void RestoreView()
    {
        if (view) view.transform.localRotation = originalLook;
        if (restoreMotor && motor) motor.enabled = true;
        if (restoreInteraction && interaction) interaction.enabled = true;
        if (restoreWeapon && weapon) weapon.enabled = true;
        if (pausedFlashlight) pausedFlashlight.enabled = true;
        pausedFlashlight = null;
        black = 0f;
        playing = false;
    }

    void OnGUI()
    {
        if (black <= 0f || Event.current.type != EventType.Repaint) return;
        var previous = GUI.color;
        int depth = GUI.depth;
        GUI.depth = -1000;
        GUI.color = new Color(0f, 0f, 0f, black);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = previous;
        GUI.depth = depth;
    }
}
