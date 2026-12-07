using UnityEngine;

/// <summary>A folded rotary phone that reveals itself once before engaging the player.</summary>
[RequireComponent(typeof(CharacterController), typeof(EnemyHealth))]
public class RotaryStalker : MonoBehaviour
{
    enum Phase { Dormant, Revealing, VentCrawl, Hunting, Striking }

    [SerializeField, Min(0f)] float triggerRadius = 3.25f;
    [SerializeField, Min(0f)] float moveSpeed = 2.2f;
    [SerializeField, Min(0f)] float attackRange = .85f;
    [SerializeField, Min(.1f)] float recovery = 1.4f;
    [SerializeField, Min(1)] int damage = 20;
    [SerializeField] LayerMask hitMask = ~0;

    [Header("Unfolding")]
    [SerializeField] AudioClip latchSound, ratchetSound, plantSound;
    AudioSource revealSpeaker;
    Light contactFlash;
    int nextRevealBeat;

    [Header("Twin-leg shock attack")]
    [SerializeField, Min(.05f)] float windupSeconds = .32f, swingSeconds = .14f, returnSeconds = .34f;
    [SerializeField] AudioClip dischargeSound;
    readonly Transform[] strikeRoots = new Transform[2], strikeTips = new Transform[2];
    readonly LineRenderer[] arcs = new LineRenderer[2];
    float strikeTime;
    bool impactResolved, connected;

    CharacterController body;
    EnemyHealth health;
    EnemyAudioProfile sounds;
    Transform player;
    PlayerHealth playerHealth;
    Animation motion;
    AnimationClip reveal, walk;
    Phase phase;
    float elapsed, nextAttack, verticalSpeed, nextSearch;
    int localLimit = 8;
    Transform encounterRoot;

    public bool RidingElevator { get; set; }
    public bool IsRevealing => isActiveAndEnabled && phase == Phase.Revealing && health.Current > 0;
    public float RevealTime => elapsed;
    public Vector3 FocusPoint => transform.TransformPoint(body.center);

    void Awake()
    {
        body = GetComponent<CharacterController>();
        health = GetComponent<EnemyHealth>();
        sounds = GetComponent<EnemyAudioProfile>();
        revealSpeaker = GetComponent<AudioSource>();
        motion = GetComponentInChildren<Animation>(true);
        if (motion)
        {
            motion.playAutomatically = false;
            motion.Stop();
            motion.enabled = false;
            reveal = motion.GetClip("PopUp");
            walk = motion.GetClip("Walk");
        }
        if (!reveal || !walk)
            Debug.LogError("Rotary mimic needs its animated phone model with PopUp and Walk clips.", this);
    }

    void OnEnable()
    {
        if (!EnemyPopulationBudget.TryRegister(this, localLimit, encounterRoot))
        {
            gameObject.SetActive(false);
            return;
        }
        phase = Phase.Dormant;
        elapsed = verticalSpeed = nextSearch = 0f;
        nextAttack = 0f;
        health.HealthChanged += OnDamaged;
        if (reveal) reveal.SampleAnimation(motion.gameObject, 0f);
        FindPlayer();
    }

    void OnDisable()
    {
        HideArcs();
        if (contactFlash) contactFlash.enabled = false;
        health.HealthChanged -= OnDamaged;
        EnemyPopulationBudget.Unregister(this);
    }

    public void SetEncounterLimit(int limit, Transform root)
    {
        EnemyPopulationBudget.Unregister(this);
        localLimit = Mathf.Max(1, limit);
        encounterRoot = root;
        if (!EnemyPopulationBudget.TryRegister(this, localLimit, encounterRoot)) gameObject.SetActive(false);
    }

    void FindPlayer()
    {
        nextSearch = Time.time + .5f;
        var target = GameObject.FindGameObjectWithTag("Player");
        if (!target) return;
        player = target.transform;
        playerHealth = target.GetComponentInParent<PlayerHealth>();
        if (!playerHealth) playerHealth = target.GetComponentInChildren<PlayerHealth>();
    }

    void OnDamaged(float remaining)
    {
        if (remaining > 0f && remaining < 1f) TriggerMimic();
    }

    public void TriggerMimic() => StartReveal(true);
    public void RevealInBedroom() => StartReveal(false);

    void StartReveal(bool directCamera)
    {
        if (!isActiveAndEnabled || phase != Phase.Dormant || !reveal || !walk) return;
        if (!player) FindPlayer();
        var motor = player ? player.GetComponentInChildren<SimpleFpsMotor>() : null;
        if (directCamera && motor) motor.WatchReveal(this);
        phase = Phase.Revealing;
        nextRevealBeat = 0;
        PlayRevealBeat(latchSound, 7, new Color(.55f, .82f, 1f), .85f);
        elapsed = 0f;
    }

    void PlayRevealBeat(AudioClip clip, int sparks, Color flashColor, float volume)
    {
        if (clip && revealSpeaker) revealSpeaker.PlayOneShot(clip, volume);
        if (!contactFlash)
        {
            var source = new GameObject("Mimic electrical flash");
            source.transform.SetParent(transform, false);
            contactFlash = source.AddComponent<Light>();
            contactFlash.shadows = LightShadows.None;
        }
        Vector3 origin = FocusPoint;
        float radius = Mathf.Max(.04f, body.bounds.extents.x);
        contactFlash.transform.position = origin + Vector3.up * radius;
        contactFlash.range = radius * 9f;
        contactFlash.color = flashColor;
        contactFlash.intensity = 3.6f;
        contactFlash.enabled = true;
        BurstSparks(origin, radius, sparks, radius * .7f);
    }

    static void BurstSparks(Vector3 origin, float radius, int sparks, float spread)
    {
        for (int i = 0; i < sparks; i++)
        {
            Vector3 direction = Random.onUnitSphere;
            direction.y = Mathf.Abs(direction.y) + .12f;
            Vector3 start = origin + direction * spread;
            Vector3 end = start + direction * radius * Random.Range(.9f, 2.4f);
            ShotgunPelletVisual.Spawn(start, end, radius * 10f, radius * .045f, radius * .36f);
        }
    }

    const float EmergeSeconds = .4f;
    const float WallCrawlSeconds = .9f;
    const float FallSeconds = .5f;
    public const float VentDropSeconds = EmergeSeconds + WallCrawlSeconds + FallSeconds;

    public void EnterFromVent(Vector3 opening, Vector3 inward, Vector3 along, Vector3 landing)
    {
        phase = Phase.VentCrawl;
        walk.SampleAnimation(motion.gameObject, 0f);
        BindFrontLegs();
        StartCoroutine(CrawlThenDrop(opening, inward, along, landing));
    }

    System.Collections.IEnumerator CrawlThenDrop(Vector3 opening, Vector3 inward, Vector3 along, Vector3 landing)
    {
        Quaternion wallPose = Quaternion.LookRotation(along, inward);
        Vector3 start = opening - inward * .42f;
        Vector3 lip = opening + inward * .18f;
        Vector3 release = lip + along * 1.25f - Vector3.up * .5f;
        Quaternion upright = Quaternion.LookRotation(inward);
        if (revealSpeaker && ratchetSound) revealSpeaker.PlayOneShot(ratchetSound, .65f);
        for (float time = 0f; time < VentDropSeconds; time += Time.deltaTime)
        {
            if (health.Current <= 0) yield break;
            walk.SampleAnimation(motion.gameObject, Mathf.Repeat(time, walk.length));
            if (time < EmergeSeconds)
                transform.SetPositionAndRotation(Vector3.Lerp(start, lip, time / EmergeSeconds), wallPose);
            else if (time < EmergeSeconds + WallCrawlSeconds)
                transform.SetPositionAndRotation(Vector3.Lerp(lip, release, (time - EmergeSeconds) / WallCrawlSeconds), wallPose);
            else
            {
                float t = (time - EmergeSeconds - WallCrawlSeconds) / FallSeconds;
                Vector3 position = Vector3.Lerp(release, landing, t);
                position.y = Mathf.Lerp(release.y, landing.y, t * t);
                transform.SetPositionAndRotation(position, Quaternion.Slerp(wallPose, upright, t));
            }
            yield return null;
        }
        transform.SetPositionAndRotation(landing, upright);
        if (revealSpeaker && plantSound) revealSpeaker.PlayOneShot(plantSound, .75f);
        phase = Phase.Hunting;
        nextAttack = Time.time + .18f;
    }

    bool ClearPath(Vector3 target)
    {
        Vector3 origin = transform.TransformPoint(body.center);
        if (!Physics.Linecast(origin, target, out var hit, hitMask, QueryTriggerInteraction.Ignore)) return true;
        return hit.transform == player || hit.transform.IsChildOf(player) ||
               (playerHealth && hit.collider.GetComponentInParent<PlayerHealth>() == playerHealth);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (contactFlash && contactFlash.enabled)
        {
            contactFlash.intensity = Mathf.MoveTowards(contactFlash.intensity, 0f, dt * 32f);
            contactFlash.enabled = contactFlash.intensity > 0f;
        }
        if (health.Current <= 0) { HideArcs(); return; }
        if ((phase == Phase.Hunting || phase == Phase.Striking) && player &&
            Vector3.Distance(transform.position, player.position) < 14f) GameAudioDirector.Instance?.Pursuit();
        if (RidingElevator || dt <= 0f || phase == Phase.VentCrawl) return;
        if (phase == Phase.Revealing)
        {
            elapsed += dt;
            reveal.SampleAnimation(motion.gameObject, Mathf.Min(elapsed, reveal.length));
            if (nextRevealBeat == 0 && elapsed >= reveal.length * .33f)
            {
                PlayRevealBeat(ratchetSound, 10, new Color(.38f, .72f, 1f), .78f);
                nextRevealBeat++;
            }
            if (nextRevealBeat == 1 && elapsed >= reveal.length * .85f)
            {
                PlayRevealBeat(plantSound, 5, new Color(1f, .56f, .22f), 1f);
                nextRevealBeat++;
            }
            if (elapsed >= reveal.length)
            {
                phase = Phase.Hunting;
                elapsed = 0f;
                walk.SampleAnimation(motion.gameObject, 0f);
                BindFrontLegs();
            }
            return;
        }

        if (!player && Time.time >= nextSearch) FindPlayer();
        if (!player || (playerHealth && playerHealth.Current <= 0))
        {
            if (phase == Phase.Striking) EndStrike();
            return;
        }
        Vector3 aim = player.position + Vector3.up * .6f;
        Vector3 delta = player.position - transform.position;
        if (phase == Phase.Dormant)
        {
            if (delta.sqrMagnitude <= triggerRadius * triggerRadius && ClearPath(aim)) TriggerMimic();
            return;
        }

        float heightDifference = Mathf.Abs(delta.y);
        delta.y = 0f;
        float distance = delta.magnitude;
        if (distance > .01f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(delta), 480f * dt);
        if (phase == Phase.Striking)
        {
            verticalSpeed = body.isGrounded ? -1f : verticalSpeed + Physics.gravity.y * dt;
            body.Move(Vector3.up * (verticalSpeed * dt));
            AnimateStrike(dt, aim);
            return;
        }
        float step = Mathf.Min(moveSpeed * dt, Mathf.Max(0f, distance - attackRange * .8f));
        verticalSpeed = body.isGrounded ? -1f : verticalSpeed + Physics.gravity.y * dt;
        body.Move(delta.normalized * step + Vector3.up * (verticalSpeed * dt));
        if (step > 0f && walk.length > 0f)
        {
            elapsed = Mathf.Repeat(elapsed + dt, walk.length);
            walk.SampleAnimation(motion.gameObject, elapsed);
        }
        if (distance <= attackRange && heightDifference < 1.3f && Time.time >= nextAttack && playerHealth && ClearPath(aim))
        {
            nextAttack = Time.time + recovery;
            phase = Phase.Striking;
            strikeTime = 0f;
            impactResolved = connected = false;
            if (sounds) sounds.PlayAttack();
        }
    }

    // Cache one forward foot on each side while the rig is in its unfolded walk pose.
    void BindFrontLegs()
    {
        float[] best = { float.NegativeInfinity, float.NegativeInfinity };
        foreach (Transform root in motion.GetComponentsInChildren<Transform>(true))
        {
            if (!root.name.StartsWith("RotaryPhone_Branch_") || !root.name.EndsWith("_01_JNT")) continue;
            Transform tip = root;
            while (tip.childCount == 1 && tip.GetChild(0).name.EndsWith("_JNT")) tip = tip.GetChild(0);
            Vector3 foot = transform.InverseTransformPoint(tip.position);
            int side = foot.x < transform.InverseTransformPoint(FocusPoint).x ? 0 : 1;
            if (tip == root || foot.z <= best[side]) continue;
            best[side] = foot.z;
            strikeRoots[side] = root;
            strikeTips[side] = tip;
        }
    }

    void AnimateStrike(float dt, Vector3 aim)
    {
        strikeTime += dt;
        float impact = windupSeconds + swingSeconds;
        float raise = Mathf.SmoothStep(0f, 1f, strikeTime / windupSeconds);
        float swing = Mathf.SmoothStep(0f, 1f, (strikeTime - windupSeconds) / swingSeconds);
        // Sample the impact pose even when a long frame skips across the contact beat.
        float relax = impactResolved ? Mathf.SmoothStep(0f, 1f, (strikeTime - impact) / returnSeconds) : 0f;
        walk.SampleAnimation(motion.gameObject, elapsed);
        for (int i = 0; i < 2; i++)
        {
            Transform root = strikeRoots[i], tip = strikeTips[i];
            if (!root || !tip) continue;
            Vector3 rest = tip.position - root.position;
            Vector3 raised = (Vector3.up + transform.right * (i == 0 ? -.55f : .55f)).normalized;
            Vector3 direction = Vector3.Slerp(rest.normalized, raised, raise);
            direction = Vector3.Slerp(direction, (aim - root.position).normalized, swing);
            direction = Vector3.Slerp(direction, rest.normalized, relax);
            root.rotation = Quaternion.FromToRotation(rest, direction) * root.rotation;
        }
        if (!impactResolved && strikeTime >= impact)
        {
            impactResolved = true;
            Vector3 delta = player.position - transform.position;
            connected = new Vector2(delta.x, delta.z).magnitude <= attackRange && Mathf.Abs(delta.y) < 1.3f && ClearPath(aim);
            float size = Mathf.Max(.04f, body.bounds.extents.x);
            foreach (Transform tip in strikeTips)
                if (tip) BurstSparks(tip.position, size, 6, 0f);
            if (revealSpeaker && dischargeSound) revealSpeaker.PlayOneShot(dischargeSound, .85f);
            if (connected) playerHealth.Damage(damage);
        }
        if (connected && strikeTime < impact + .12f)
        {
            for (int i = 0; i < 2; i++)
            {
                if (!strikeTips[i]) continue;
                if (!arcs[i])
                {
                    var bolt = new GameObject("Leg discharge");
                    bolt.transform.SetParent(transform, false);
                    arcs[i] = bolt.AddComponent<LineRenderer>();
                    arcs[i].sharedMaterial = ShotgunPelletVisual.StreakMaterial;
                    arcs[i].positionCount = 7;
                    arcs[i].startWidth = .016f;
                    arcs[i].endWidth = .006f;
                    arcs[i].startColor = Color.cyan;
                    arcs[i].endColor = Color.white;
                }
                arcs[i].enabled = true;
                for (int k = 0; k < 7; k++)
                {
                    Vector3 point = Vector3.Lerp(strikeTips[i].position, aim, k / 6f);
                    if (k > 0 && k < 6) point += Random.insideUnitSphere * .035f;
                    arcs[i].SetPosition(k, point);
                }
            }
        }
        else HideArcs();
        if (strikeTime >= impact + returnSeconds) EndStrike();
    }

    void HideArcs()
    {
        foreach (var arc in arcs) if (arc) arc.enabled = false;
    }

    void EndStrike()
    {
        HideArcs();
        walk.SampleAnimation(motion.gameObject, elapsed);
        phase = Phase.Hunting;
    }
}
