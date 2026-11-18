using System;
using UnityEngine;

public enum GameAudioCue
{
    UISelect, UIConfirm, PlayerFootstep, PlayerSprint, PlayerJump, PlayerHurt,
    PlayerShot, PlayerReload, Interact, KeyUnlock, DoorOpen, DoorClose,
    DrawerOpen, DrawerClose, ItemPickup, PhoneRing, RadioStart, VoiceLine,
    EnemyIdle, EnemyMove, EnemyAttack, EnemyHurt, EnemyDeath,
    ObjectiveNew, ObjectiveComplete, WaterEntry, WaterExit, SwimStroke, DebrisBreak,
    SwitchToggle, PlayerDeath, CoffeeDrink, EnemyTelegraph, CutsceneWhoosh
}

[Serializable]
public class AudioCueSettings
{
    public GameAudioCue cue;
    public AudioClip[] clips;
    [Range(0f, 1f)] public float volume = .8f;
    [Range(.1f, 2f)] public float minimumPitch = .95f;
    [Range(.1f, 2f)] public float maximumPitch = 1.05f;
    [Range(0f, 1f)] public float spatialBlend = 1f;
}

/// <summary>One editable audio bank for UI, player, enemy, interaction and environment cues.</summary>
public sealed class GameAudioDirector : MonoBehaviour
{
    public static GameAudioDirector Instance { get; private set; }
    [SerializeField] AudioCueSettings[] cues = Array.Empty<AudioCueSettings>();
    [SerializeField] int temporarySourcePoolLimit = 24;

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }
    void OnDestroy() { if (Instance == this) Instance = null; }

    public static void Play(GameAudioCue cue, Vector3 position, float volumeScale = 1f)
    {
        var director = Instance;
        if (!director || director.cues == null) return;
        AudioCueSettings setting = null;
        foreach (var entry in director.cues) if (entry != null && entry.cue == cue) { setting = entry; break; }
        if (setting == null || setting.clips == null || setting.clips.Length == 0) return;
        AudioClip clip = setting.clips[UnityEngine.Random.Range(0, setting.clips.Length)];
        if (!clip) return;
        var sourceObject = new GameObject("Audio_" + cue);
        sourceObject.transform.position = position;
        var source = sourceObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = setting.volume * volumeScale;
        source.pitch = UnityEngine.Random.Range(Mathf.Min(setting.minimumPitch, setting.maximumPitch), Mathf.Max(setting.minimumPitch, setting.maximumPitch));
        source.spatialBlend = setting.spatialBlend;
        source.Play();
        Destroy(sourceObject, clip.length / Mathf.Max(.1f, source.pitch) + .1f);
    }
}

/// <summary>Optional 3D room tone, assigned by a level designer on any volume.</summary>
[RequireComponent(typeof(Collider), typeof(AudioSource))]
public sealed class AmbientAudioZone : MonoBehaviour
{
    [SerializeField] AudioClip ambientLoop;
    [SerializeField, Range(0f, 1f)] float volume = .35f;
    [SerializeField] bool playOnStart;
    AudioSource source;
    void Awake() { source = GetComponent<AudioSource>(); source.clip = ambientLoop; source.loop = true; source.volume = volume; source.playOnAwake = false; }
    void Start() { if (playOnStart && ambientLoop) source.Play(); }
    void OnTriggerEnter(Collider other) { if (other.CompareTag("Player") && ambientLoop && !source.isPlaying) source.Play(); }
    void OnTriggerExit(Collider other) { if (other.CompareTag("Player") && source.isPlaying) source.Stop(); }
    void OnValidate() { var col = GetComponent<Collider>(); if (col) col.isTrigger = true; }
}

