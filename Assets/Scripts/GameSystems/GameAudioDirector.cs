using System;
using UnityEngine;

public enum GameAudioCue
{
    UISelect, UIConfirm, PlayerFootstep, PlayerSprint, PlayerJump, PlayerHurt,
    PlayerShot, PlayerReload, Interact, KeyUnlock, DoorOpen, DoorClose,
    DrawerOpen, DrawerClose, ItemPickup, PhoneRing, RadioStart, VoiceLine,
    EnemyIdle, EnemyMove, EnemyAttack, EnemyHurt, EnemyDeath,
    ObjectiveNew, ObjectiveComplete, WaterEntry, WaterExit, SwimStroke, DebrisBreak,
    SwitchToggle, PlayerDeath, CoffeeDrink, EnemyTelegraph, CutsceneWhoosh, ShotgunFire, ShotgunRack, TVAttack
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

    public MotelSounds Sounds { get; private set; }
    AudioSource ambience, music, footsteps;
    const float ChaseVolume = .32f;
    [SerializeField, Min(.1f)] float chaseFadeOutSeconds = 2.5f;
    float pursuitUntil, stepsUntil, nextZoneCheck;
    AudioSource Loop(float volume)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.volume = volume;
        return source;
    }

    static void SetLoop(AudioSource source, AudioClip clip)
    {
        if (source.clip == clip) return;
        source.Stop();
        source.clip = clip;
        if (clip) source.Play();
    }

    public void Pursuit() => pursuitUntil = Time.time + .6f;

    public void Step(bool sprint)
    {
        footsteps.pitch = sprint ? 1.35f : 1f;
        stepsUntil = Time.time + .12f;
        SetLoop(footsteps, Sounds.steps);
    }

    void Update()
    {
        if (!Sounds || Time.timeScale == 0) return;
        if (Time.time > stepsUntil) SetLoop(footsteps, null);
        bool pursuing = Time.time < pursuitUntil;
        if (pursuing) SetLoop(music, Sounds.chase);
        if (music.clip)
        {
            float duration = pursuing ? .2f : Mathf.Max(.1f, chaseFadeOutSeconds);
            music.volume = Mathf.MoveTowards(music.volume, pursuing ? ChaseVolume : 0f,
                ChaseVolume * Time.deltaTime / duration);
            if (!pursuing && music.volume == 0f) SetLoop(music, null);
        }
        if (Time.time < nextZoneCheck) return;
        nextZoneCheck = Time.time + .25f;
        var cam = Camera.main;
        if (!cam) return;
        var pos = cam.transform.position;
        var maze = PoolRoomLighting.Instance;
        bool pool = maze && maze.Contains(pos);
        bool outside = maze && !pool && !Physics.Raycast(pos, Vector3.up, 35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        SetLoop(ambience, pool ? Sounds.pool : outside ? Sounds.wind : null);
    }

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Sounds = Resources.Load<MotelSounds>("MotelSounds");
        ambience = Loop(.23f);
        music = Loop(0f);
        footsteps = Loop(.32f);
    }
    void OnDestroy() { if (Instance == this) Instance = null; }

    public static void Play(GameAudioCue cue, Vector3 position, float volumeScale = 1f)
    {
        var director = Instance;
        if (!director || director.cues == null) return;
        AudioCueSettings setting = null;
        foreach (var entry in director.cues) if (entry != null && entry.cue == cue) { setting = entry; break; }
        if (setting == null || setting.clips == null || setting.clips.Length == 0)
        {
            var bank = director.Sounds;
            if (!bank) return;
            AudioClip fallback = cue switch
            {
                GameAudioCue.ShotgunFire => bank.shot,
                GameAudioCue.ShotgunRack => bank.rack,
                GameAudioCue.DrawerOpen or GameAudioCue.DrawerClose => bank.drawer,
                GameAudioCue.DoorOpen => bank.door,
                GameAudioCue.ItemPickup => bank.pickup,
                GameAudioCue.TVAttack => bank.tvAttack,
                _ => null
            };
            if (fallback) AudioSource.PlayClipAtPoint(fallback, position, .75f * volumeScale);
            return;
        }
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

