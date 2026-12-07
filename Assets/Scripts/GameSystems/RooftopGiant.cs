using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Animator))]
public sealed class RooftopGiant : MonoBehaviour
{
    const string Revealed = "MotelGiantRevealed";
    const string Climbed = "GiantOnMotelRoof";
    const string ClimbState = "Base Layer.Drop Roof and Climb";
    const string MoveState = "Base Layer.Cross Motel Roof";
    const string Escaped = "MotelGiantEscaped";
    enum Phase { Dormant, WaitingInRoom, Peeling, Firing, Climbing, RoofFiring, Defeated }

    public Transform actor, head, hand, roofGrip, roomCenter, escapeCar;
    public Vector3 screenCenter, screenNormal;
    public Material laserMaterial;
    public AnimationClip reveal;
    public Texture2D neutral, glare, glitch;
    Animator animator;
    RobotFaceLaser laser;
    Transform muzzle;
    Transform crossStart, crossEnd;
    AnimationClip crossClip;
    float sampledCrossTime;

    SimpleFpsMotor motor;
    MaterialPropertyBlock display;
    Renderer face;
    int faceSlot;
    Texture2D lastFace;
    float angryUntil;
    Quaternion headRest;
    Vector3 initialActorPosition;
    Phase phase;
    [SerializeField] Material fixtureMaterial;
    static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
    struct Fixture
    {
        public Renderer renderer;
        public int slot;
        public MaterialPropertyBlock original, animated;
        public Color emission;
        public float period, offset;
    }
    readonly List<Fixture> fixtures = new List<Fixture>();
    float flickerTime;
    public bool IsClimbing => phase == Phase.Climbing;
    public static RooftopGiant Current { get; private set; }
    GiantShotTargets targets;
    public bool CanTakeShot => CanEscape && phase != Phase.Defeated;
    public bool IsPeeling => phase == Phase.Peeling;
    RoofBreakEffects breakEffects;
    BoxCollider revealBox;
    AudioSource climbVoice;
    public AudioClip mechSteps, bossLaser;
    Vector3 previousFeet;
    public bool CanEscape => motor && (phase == Phase.Firing || phase == Phase.Climbing || phase == Phase.RoofFiring || phase == Phase.Defeated);

    void Awake()
    {
        Current = this;
        revealBox = roomCenter.GetComponent<BoxCollider>();
        climbVoice = actor.gameObject.AddComponent<AudioSource>();
        climbVoice.playOnAwake = false;
        climbVoice.spatialBlend = .65f;
        climbVoice.minDistance = 12f;
        climbVoice.clip = mechSteps;
        breakEffects = GetComponent<RoofBreakEffects>();
        animator = GetComponent<Animator>();
        animator.enabled = false;
        headRest = head.localRotation;
        initialActorPosition = actor.localPosition;
        muzzle = new GameObject("CRT laser origin").transform;
        muzzle.SetParent(head, false);
        muzzle.localPosition = screenCenter;
        muzzle.localRotation = Quaternion.LookRotation(screenNormal);
        targets = gameObject.AddComponent<GiantShotTargets>();
        targets.Build(actor, muzzle);
        var beam = muzzle.gameObject.AddComponent<LineRenderer>();
        beam.sharedMaterial = laserMaterial;
        beam.enabled = false;
        laser = muzzle.gameObject.AddComponent<RobotFaceLaser>();
        laser.ConfigureRoofBeam(beam, bossLaser);
        foreach (var renderer in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (!renderer.name.StartsWith("Part_003_")) continue;
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
                if (materials[i] && materials[i].name == "GiantCRT") { face = renderer; faceSlot = i; }
        }
        display = new MaterialPropertyBlock();
        escapeCar.GetComponent<RoofEscapeCar>().giant = this;
        actor.gameObject.SetActive(false);
    }

    void OnEnable() => GameSaveSystem.SaveStateRestored += Restore;
    void Start() => Restore();
    void OnDisable()
    {
        ResetFixtures();
        GameSaveSystem.SaveStateRestored -= Restore;
        ReleaseCamera();
        if (laser) laser.StopAttack();
        if (climbVoice) climbVoice.Stop();
    }

    void Restore()
    {
        ResetFixtures();
        if (!laser) return;
        climbVoice.Stop();
        breakEffects.ClearEffects();
        ReleaseCamera();
        laser.StopAttack();
        actor.gameObject.SetActive(true);
        animator.enabled = false;
        actor.localPosition = initialActorPosition;
        reveal.SampleAnimation(gameObject, 0);
        head.localRotation = headRest;
        lastFace = null;
        angryUntil = 0f;
        laser.Anger = GameSaveSystem.GiantShellDamage / 8f;
        actor.gameObject.SetActive(false);
        phase = Phase.Dormant;
        motor = null;
        if (!GameSaveSystem.HasStoryFlag(RoofEscapeCar.ReturnFlag) || GameSaveSystem.HasStoryFlag(Escaped)) return;
        var savedPlayer = FindAnyObjectByType<SimpleFpsMotor>();
        if (!savedPlayer) return;
        Begin(savedPlayer.transform);
        if (GameSaveSystem.HasStoryFlag(Revealed))
        {
            bool onRoof = GameSaveSystem.HasStoryFlag(Climbed);
            PlayBeat(onRoof ? ClimbState : "Base Layer.Peel Motel Roof", 1f);
            StartAttack(onRoof);
            if (GameSaveSystem.GiantShellDamage >= 8f) PowerDown();
            else if (!onRoof && GameSaveSystem.HasStoryFlag("GiantClimbStarted")) TryClimbRoof(motor);
        }
    }

    public void Begin(Transform target)
    {
        if (phase != Phase.Dormant || !target || GameSaveSystem.HasStoryFlag(Escaped)) return;
        motor = target.GetComponent<SimpleFpsMotor>();
        if (!motor) return;
        previousFeet = motor.transform.position;
        actor.gameObject.SetActive(true);
        ShowFace(neutral);
        phase = Phase.WaitingInRoom;
    }

    void PlayBeat(string state, float normalizedTime)
    {
        animator.enabled = true;
        animator.speed = 1f;
        animator.Play(state, 0, normalizedTime);
        animator.Update(0f);
    }

    void LateUpdate()
    {
        if (!motor || Time.timeScale <= 0f) return;
        if (phase == Phase.WaitingInRoom)
        {
            Vector3 a = roomCenter.InverseTransformPoint(previousFeet);
            previousFeet = motor.transform.position;
            Vector3 b = roomCenter.InverseTransformPoint(previousFeet);
            var zone = new Bounds(revealBox.center, revealBox.size);
            Vector3 travel = b - a;
            if (zone.Contains(b) || (travel.sqrMagnitude > .0001f &&
                zone.IntersectRay(new Ray(a, travel.normalized), out float distance) && distance <= travel.magnitude))
                TryReveal(motor);
            return;
        }
        if (phase == Phase.Defeated) return;
        UpdateFixtures();
        GameAudioDirector.Instance?.Pursuit();
        if (phase == Phase.Peeling)
        {
            float t = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
            Vector3 grip = Vector3.Lerp(roofGrip.position, hand.position, Mathf.SmoothStep(0f, 1f, t * 2f));
            motor.RoofFocus = Vector3.Lerp(grip, muzzle.position, Mathf.SmoothStep(0f, 1f, (t - .64f) / .33f));
            if (t >= 1f) StartAttack();
            return;
        }
        if (phase == Phase.Climbing)
        {
            var state = animator.GetCurrentAnimatorStateInfo(0);
            if (state.IsName(ClimbState) && state.normalizedTime >= 1f)
            {
                GameSaveSystem.MarkStoryFlag(Climbed);
                StartAttack(true);
            }
            return;
        }
        if (phase != Phase.Firing && phase != Phase.RoofFiring) return;
        if (phase == Phase.RoofFiring) SampleRoofPosition();
        Vector3 aim = laser.AimPoint - muzzle.position;
        if (aim.sqrMagnitude > .01f)
            head.rotation = Quaternion.RotateTowards(head.rotation,
                Quaternion.FromToRotation(muzzle.forward, aim) * head.rotation, 90f * Time.deltaTime);
        ShowFace(laser.IsFiring ? glitch : (laser.IsWarning || Time.time < angryUntil) ? glare : neutral);
    }

    public void TryReveal(SimpleFpsMotor player)
    {
        if (phase != Phase.WaitingInRoom || player != motor) return;
        phase = Phase.Peeling;
        BeginFixtureFlicker();
        GameSaveSystem.MarkStoryFlag(Revealed);
        GameHUDVisibility.RoofShotActive = true;
        motor.RoofFocus = roofGrip.position;
        PlayBeat("Base Layer.Peel Motel Roof", 0f);
    }

    public void TryClimbRoof(SimpleFpsMotor player)
    {
        if (phase != Phase.Firing || player != motor) return;
        laser.StopAttack();
        ShowFace(neutral);
        phase = Phase.Climbing;
        GameSaveSystem.MarkStoryFlag("GiantClimbStarted");
        climbVoice.Play();
        PlayBeat(ClimbState, 0f);
    }

    void BeginCrossRoof()
    {
        crossStart = roomCenter;
        crossEnd = escapeCar;
        foreach (var marker in FindObjectsByType<GiantStairsTrigger>(FindObjectsSortMode.None))
        {
            if (marker.gameObject.scene != gameObject.scene) continue;
            if (marker.IsCrossRoof) crossEnd = marker.transform;
            else crossStart = marker.transform;
        }

        climbVoice.Stop();
        crossClip = null;
        sampledCrossTime = 0f;
        animator.speed = 1f;
        animator.CrossFadeInFixedTime(MoveState, .25f, 0, 0f);
    }

    void SampleRoofPosition()
    {
        if (!crossClip)
        {
            if (animator.IsInTransition(0) || !animator.GetCurrentAnimatorStateInfo(0).IsName(MoveState)) return;
            crossClip = animator.GetCurrentAnimatorClipInfo(0)[0].clip;
            animator.speed = 0f;
            return;
        }
        Vector3 span = crossEnd.position - crossStart.position;
        span.y = 0f;
        float progress = span.sqrMagnitude > .0001f
            ? Mathf.Clamp01(Vector3.Dot(motor.transform.position - crossStart.position, span) / span.sqrMagnitude)
            : 0f;
        float seconds = progress * Mathf.Min(1f, crossClip.length);
        seconds = Mathf.MoveTowards(sampledCrossTime, seconds, Time.deltaTime);
        if (Mathf.Approximately(seconds, sampledCrossTime)) return;
        sampledCrossTime = seconds;
        Quaternion trackingRotation = head.localRotation;
        animator.Play(MoveState, 0, seconds / crossClip.length);
        animator.Update(0f);
        head.localRotation = trackingRotation;
    }

    public bool TraceShot(Ray ray, float range, out RaycastHit hit) => targets.Trace(ray, range, out hit);

    public void TakeShell(float fraction)
    {
        if (!CanTakeShot) return;
        GameSaveSystem.GiantShellDamage = Mathf.Min(8f, GameSaveSystem.GiantShellDamage + fraction);
        laser.Anger = GameSaveSystem.GiantShellDamage / 8f;
        lastFace = null;
        if (GameSaveSystem.GiantShellDamage >= 7.9999f)
        {
            GameSaveSystem.GiantShellDamage = 8f;
            PowerDown();
        }
        else
        {
            angryUntil = Time.time + .4f;
            ShowFace(glare);
        }
    }

    void PowerDown()
    {
        ResetFixtures();
        laser.StopAttack();
        animator.speed = 0f;
        climbVoice.Stop();
        phase = Phase.Defeated;
        ShowFace(glitch);
        head.localRotation *= Quaternion.Euler(0f, 0f, 22f);
    }

    void ReleaseCamera()
    {
        if (motor) motor.RoofFocus = null;
        GameHUDVisibility.RoofShotActive = false;
    }
    void StartAttack(bool onRoof = false)
    {
        if (phase == Phase.WaitingInRoom) BeginFixtureFlicker(); // Resuming a saved fight.
        ReleaseCamera();
        animator.speed = 0f;
        phase = onRoof ? Phase.RoofFiring : Phase.Firing;
        if (onRoof) BeginCrossRoof();
        laser.Begin(motor.transform);
    }
    void ShowFace(Texture2D texture)
    {
        if (!face || !texture || lastFace == texture) return;
        lastFace = texture;
        face.GetPropertyBlock(display, faceSlot);
        display.SetTexture("_BaseMap", texture);
        display.SetColor("_BaseColor", phase == Phase.Defeated ? Color.black :
            Color.Lerp(new Color(3f,.08f,.04f), new Color(11f,.015f,.008f), laser.Anger));
        face.SetPropertyBlock(display, faceSlot);
    }
    public void Escape()
    {
        if (!CanEscape) return;
        ResetFixtures();
        laser.StopAttack();
        phase = Phase.Dormant;
        motor = null;
        GameSaveSystem.MarkStoryFlag(Escaped);
        GameObjectiveSystem.Instance?.CompleteObjective("ReachTheCar");
        FindAnyObjectByType<GameSessionManager>()?.ShowEnding();
    }

    void BeginFixtureFlicker()
    {
        flickerTime = 0f;
        if (!fixtureMaterial) return;
        var materials = new List<Material>();
        foreach (var renderer in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
        {
            if (renderer.gameObject.scene != gameObject.scene) continue;
            renderer.GetSharedMaterials(materials);
            uint seed = unchecked((uint)(fixtures.Count + 1) * 2654435761u);
            float period = Mathf.Lerp(5f, 8f, (seed & 65535u) / 65535f);
            for (int slot = 0; slot < materials.Count; slot++)
            {
                if (materials[slot] != fixtureMaterial) continue;
                var original = new MaterialPropertyBlock();
                var animated = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(original, slot);
                if (original.isEmpty) renderer.GetPropertyBlock(animated);
                else renderer.GetPropertyBlock(animated, slot);
                fixtures.Add(new Fixture {
                    renderer = renderer, slot = slot, original = original, animated = animated,
                    emission = animated.HasColor(EmissionColor) ? animated.GetColor(EmissionColor) : fixtureMaterial.GetColor(EmissionColor),
                    period = period, offset = period * ((seed >> 16) / 65536f)
                });
            }
        }
    }

    void UpdateFixtures()
    {
        flickerTime += Time.deltaTime;
        float strength = .08f * Mathf.SmoothStep(0f, 1f, flickerTime / 2f);
        foreach (var fixture in fixtures)
        {
            if (!fixture.renderer || !fixture.renderer.enabled || !fixture.renderer.gameObject.activeInHierarchy) continue;
            float t = Mathf.Repeat(flickerTime + fixture.offset, fixture.period);
            // A two-second dip, with a smooth transition at both ends.
            float dip = t < 2f ? .5f * (1f - Mathf.Cos(Mathf.PI * t)) : 0f;
            fixture.animated.SetColor(EmissionColor, fixture.emission * (1f - strength * dip));
            fixture.renderer.SetPropertyBlock(fixture.animated, fixture.slot);
        }
    }

    void ResetFixtures()
    {
        foreach (var fixture in fixtures)
            if (fixture.renderer)
                fixture.renderer.SetPropertyBlock(fixture.original.isEmpty ? null : fixture.original, fixture.slot);
        fixtures.Clear();
    }
}
