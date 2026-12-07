using UnityEngine;
using UnityEngine.AI;

// TVHead-specific extensions. EnemyAI still measures proximity, engages the target,
// and uses the class NavMeshAgent.SetDestination chase method.
[RequireComponent(typeof(EnemyAI), typeof(NavMeshAgent), typeof(Animator))]
public class TVHeadEnemyBehavior : MonoBehaviour
{
    public enum BehaviorState { Idle, Turning, Chasing, Attacking, SearchStart, Searching }

    [Header("Aggro and search")]
    [SerializeField, Min(0f)] float loseRange = 12f;
    [SerializeField, Min(0f)] float searchDuration = 60f;
    [SerializeField, Min(0f)] float searchRadius = 6f;
    [SerializeField, Min(0.1f)] float searchSpeed = 1.2f;
    [SerializeField, Min(0.1f)] float searchRepathInterval = 4f;
    [SerializeField, Range(0f, 90f)] float frontAngle = 35f;
    [SerializeField, Min(0f)] float attackSideDeadZone = 0.15f;
    [Header("Turn handoff")]
    [SerializeField, Range(0.1f, 1f), Tooltip("How much of each turn clip plays before the next turn or run (0.45 = 45%).")] float turnPlaybackFraction = 0.45f;
    [SerializeField, Min(0.1f)] float turnPlaybackSpeed = 1.5f;
    [SerializeField, Min(0.1f), Tooltip("Maximum real seconds per turn. Actual duration is the shorter of this and clip length x playback fraction / speed.")] float maximumTurnDuration = 0.9f;
    [SerializeField, Range(90f, 180f), Tooltip("Players beyond this angle trigger two consecutive turn clips.")]
    float rearAggroAngle = 135f;
    [SerializeField, Min(0f), Tooltip("Seconds of pose blending at the turn/run or turn/turn handoff.")]
    float turnHandoffBlend = 0.22f;
    [SerializeField, Tooltip("Calibrated from the running pose by the setup tool.")]
    Vector3 hipsForwardAxis = Vector3.forward;
    [Header("Search animation speed")]
    [SerializeField, Min(0.05f), Tooltip("World movement speed represented by the walk clip at 1x. Lower this to speed up the feet.")]
    float searchAnimationReferenceSpeed = 0.6f;
    [SerializeField, Min(0.1f), Tooltip("Extra playback multiplier for the search walk.")]
    float searchAnimationMultiplier = 1f;
    [SerializeField, Range(0.1f, 1f), Tooltip("Fraction of the search-start clip to play before its looping version.")]
    float searchStartExitFraction = 1f;
    [SerializeField, Min(0f)] float searchMoveThreshold = 0.08f;
    [Header("One-shot animation timing")]
    [SerializeField] AnimationClip turnClip;
    [SerializeField] AnimationClip searchStartClip;
    [SerializeField] AnimationClip leftAttackClip;
    [SerializeField] AnimationClip rightAttackClip;

    static readonly int Mode = Animator.StringToHash("behaviorMode");
    static readonly int Side = Animator.StringToHash("attackSide");
    static readonly int TurnSide = Animator.StringToHash("turnSide");
    static readonly int SearchMoving = Animator.StringToHash("searchMoving");
    static readonly int Attack = Animator.StringToHash("attack");

    public BehaviorState State { get; private set; }
    public bool IsProvoked { get; private set; }
    public int RearTurnPass => State == BehaviorState.Turning && rearTurnSequence ?
        (turnPassesRemaining > 1 ? 1 : 2) : 0;
    Animator animator;
    NavMeshAgent agent;
    Transform visual;
    Transform hips;
    Quaternion visualBaseRotation;
    float headingTransferEndsAt;
    float headingTransferStartedAt;
    Quaternion headingTransferStartRotation;
    Vector3 headingTransferStartOffset;
    TVHeadGrounding grounding;
    int turnPassesRemaining;
    bool rearTurnSequence;
    Quaternion rearSequenceStartRotation;
    int turnSide;
    Transform leftHand;
    Transform rightHand;
    float chaseSpeed;
    CharacterController directMovement;
    float nextNavMeshCheck;
    float turnStartedAt;
    bool searchMoving;
    float stateEndsAt;
    float searchEndsAt;
    float nextSearchDestinationAt;
    float nextAttackChoiceAt;
    Vector3 lastKnownPosition;
    int attackSide = 1;
    bool initialized;
    bool preserveAnimatorStateOnDisable;
    TVHeadAnimationTuning animationTuning;

    AudioSource staticNoise;
    void Awake() { Initialize(); }
    void LateUpdateAudio()
    {
        var audio = GameAudioDirector.Instance;
        if (!audio || !audio.Sounds || Time.timeScale == 0) return;
        if (!staticNoise)
        {
            staticNoise = gameObject.AddComponent<AudioSource>();
            staticNoise.clip = audio.Sounds.tvIdle;
            staticNoise.loop = true;
            staticNoise.spatialBlend = 1f;
            staticNoise.volume = .28f;
            staticNoise.maxDistance = 14f;
            staticNoise.rolloffMode = AudioRolloffMode.Linear;
        }
        if (!staticNoise.isPlaying) staticNoise.Play();
        if (State == BehaviorState.Chasing || State == BehaviorState.Attacking) audio.Pursuit();
    }

    void Initialize()
    {
        if (initialized) return;
        animator = GetComponent<Animator>();
        animationTuning = GetComponent<TVHeadAnimationTuning>();
        agent = GetComponent<NavMeshAgent>();
        chaseSpeed = agent.speed;
        grounding = GetComponent<TVHeadGrounding>();
        visual = transform.Find("Visual");
        hips = transform.Find("Visual/SmartRigArmature/mixamorig:Hips");
        if (visual != null) visualBaseRotation = visual.localRotation;
        animator.applyRootMotion = false;
        animator.SetFloat("turnPlaybackSpeed", turnPlaybackSpeed);
        foreach (var bone in GetComponentsInChildren<Transform>(true))
        {
            if (bone.name == "mixamorig:LeftHand") leftHand = bone;
            if (bone.name == "mixamorig:RightHand") rightHand = bone;
        }
        initialized = true;
    }

    // Called by EnemyAI after its original Vector3.Distance measurement.
    public bool EnsureNavigation()
    {
        if (!agent.isOnNavMesh && Time.time >= nextNavMeshCheck)
        {
            nextNavMeshCheck = Time.time + 1f;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (NavMesh.SamplePosition(transform.position, out var hit, 1.5f, filter)
                && Mathf.Abs(hit.position.y - transform.position.y) < .75f
                && !Physics.Linecast(transform.position + Vector3.up, hit.position + Vector3.up, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                agent.Warp(hit.position);
        }
        if (!agent.isOnNavMesh) return false;
        if (directMovement) directMovement.enabled = false;
        return true;
    }

    // A placed enemy can still engage on an unbaked motel floor.
    public bool TickOffMesh(Transform target, float range, float distance)
    {
        IsProvoked = distance <= (IsProvoked ? Mathf.Max(loseRange, range + .5f) : range);
        if (!IsProvoked)
        {
            EnterState(BehaviorState.Idle);
            return false;
        }
        lastKnownPosition = target.position;
        if (!directMovement)
        {
            directMovement = gameObject.AddComponent<CharacterController>();
            directMovement.height = agent.height;
            directMovement.radius = agent.radius;
            directMovement.center = Vector3.up * (agent.height * .5f);
        }
        directMovement.enabled = true;
        Vector3 direction = Vector3.ProjectOnPlane(target.position - transform.position, Vector3.up).normalized;
        if (direction.sqrMagnitude > 0f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), agent.angularSpeed * Time.deltaTime);
        bool inReach = distance <= agent.stoppingDistance;
        if (inReach && Physics.Linecast(transform.position + Vector3.up, target.position + Vector3.up,
                out var obstruction, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            inReach = obstruction.transform.IsChildOf(target);
        if (inReach && State != BehaviorState.Attacking) ChooseAttack(target);
        EnterState(inReach ? BehaviorState.Attacking : BehaviorState.Chasing);
        directMovement.SimpleMove(inReach ? Vector3.zero : direction * chaseSpeed);
        return inReach;
    }

    // Returning true lets the professor's EngageTarget/ChaseTarget/AttackTarget run.
    public bool Tick(Transform target, float chaseRange, float distanceToTarget, NavMeshAgent navigation)
    {
        Initialize();
        if (target == null || !navigation.isActiveAndEnabled || !navigation.isOnNavMesh)
            return false;

        if (animationTuning != null && animationTuning.isActiveAndEnabled)
            animationTuning.Apply(turnPlaybackSpeed, CurrentWalkPlayback());

        if (IsProvoked)
        {
            if (distanceToTarget > Mathf.Max(loseRange, chaseRange + 0.5f))
                BeginSearch();
            else
                lastKnownPosition = target.position;
        }
        else if (distanceToTarget <= chaseRange)
        {
            BeginAggro(target);
        }

        if (IsProvoked)
        {
            if (State == BehaviorState.Turning)
            {
                // The authored clip supplies the visible turn; navigation never adds a turn here.
                string turnName = turnSide < 0 ? "TurnLeft" : "TurnRight";
                var turnState = animator.GetCurrentAnimatorStateInfo(0);
                bool finished = !animator.IsInTransition(0) && turnState.IsName(turnName) &&
                    turnState.normalizedTime >= EffectiveTurnCutoff();
                if (!finished && Time.time < stateEndsAt) return false;
                TransferAnimatedHeading();
                if (--turnPassesRemaining > 0)
                {
                    animator.CrossFadeInFixedTime(turnSide < 0 ? "TurnLeft" : "TurnRight", turnHandoffBlend, 0, SecondTurnStartSeconds());
                    BeginTurnPass();
                    return false;
                }
            }

            if (distanceToTarget <= navigation.stoppingDistance)
            {
                string attackName = attackSide < 0 ? "AttackLeft" : "AttackRight";
                var attackState = animator.GetCurrentAnimatorStateInfo(0);
                bool swingFinished = !animator.IsInTransition(0) && attackState.IsName(attackName) &&
                    attackState.normalizedTime >= Cutoff(attackName);
                if (State != BehaviorState.Attacking || swingFinished || Time.time >= nextAttackChoiceAt)
                    ChooseAttack(target);
                EnterState(BehaviorState.Attacking);
                StopNavigation();
            }
            else
            {
                bool leavingTurn = State == BehaviorState.Turning;
                EnterState(BehaviorState.Chasing);
                if (leavingTurn) animator.CrossFadeInFixedTime("Run", turnHandoffBlend, 0, 0f);
                navigation.speed = chaseSpeed;
                navigation.updateRotation = true;
                navigation.isStopped = false;
            }
            return true;
        }

        if (State == BehaviorState.SearchStart || State == BehaviorState.Searching)
        {
            if (Time.time >= searchEndsAt)
            {
                EnterState(BehaviorState.Idle);
                StopNavigation();
                agent.speed = chaseSpeed;
            }
            else if (State == BehaviorState.SearchStart)
            {
                var state = animator.GetCurrentAnimatorStateInfo(0);
                if (Time.time >= stateEndsAt || (state.IsName("SearchStart") && state.normalizedTime >= searchStartExitFraction * Cutoff("SearchStart")))
                {
                    EnterState(BehaviorState.Searching);
                    agent.updateRotation = true;
                    agent.isStopped = false;
                    agent.SetDestination(lastKnownPosition);
                    nextSearchDestinationAt = Time.time + searchRepathInterval;
                }
            }
            else if (!agent.pathPending && Time.time >= nextSearchDestinationAt)
            {
                ChooseSearchDestination();
                nextSearchDestinationAt = Time.time + searchRepathInterval;
            }
        }
        UpdateSearchAnimation();
        return false;
    }

    void UpdateSearchAnimation()
    {
        bool searching = State == BehaviorState.SearchStart || State == BehaviorState.Searching;
        float speedSquared = new Vector2(agent.velocity.x, agent.velocity.z).sqrMagnitude;
        float threshold = searchMoving ? searchMoveThreshold * 0.5f : searchMoveThreshold;
        searchMoving = searching && !agent.isStopped && speedSquared > threshold * threshold;
        animator.SetBool(SearchMoving, searchMoving);
        float playback = CurrentWalkPlayback();
        animator.SetFloat("walkPlaybackSpeed", playback);
        if (animationTuning != null && animationTuning.isActiveAndEnabled)
            animationTuning.Apply(turnPlaybackSpeed, playback);
    }

    void BeginAggro(Transform target)
    {
        IsProvoked = true;
        lastKnownPosition = target.position;
        agent.speed = chaseSpeed;
        Vector3 direction = target.position - transform.position;
        direction.y = 0f;
        float angle = direction.sqrMagnitude < 0.0001f ? 0f : Vector3.SignedAngle(transform.forward, direction, Vector3.up);
        if (Mathf.Abs(angle) <= frontAngle || turnClip == null)
        {
            EnterState(BehaviorState.Chasing);
            agent.updateRotation = true;
            agent.isStopped = false;
        }
        else
        {
            turnSide = angle < 0f ? -1 : 1;
            rearSequenceStartRotation = transform.rotation;
            rearTurnSequence = Mathf.Abs(angle) >= rearAggroAngle;
            turnPassesRemaining = rearTurnSequence ? 2 : 1;
            animator.SetInteger(TurnSide, turnSide);
            EnterState(BehaviorState.Turning);
            StopNavigation();
            BeginTurnPass();
        }
    }

    void BeginSearch()
    {
        IsProvoked = false;
        searchEndsAt = Time.time + searchDuration;
        EnterState(BehaviorState.SearchStart);
        agent.speed = searchSpeed;
        agent.updateRotation = true;
        agent.isStopped = false;
        agent.SetDestination(lastKnownPosition);
        // Completion follows the Animator's played fraction, including its speed multiplier.
        stateEndsAt = float.PositiveInfinity;
    }

    void ChooseAttack(Transform target)
    {
        GameAudioDirector.Play(GameAudioCue.TVAttack, transform.position);
        float side = Vector3.Dot(target.position - transform.position, transform.right);
        if (Mathf.Abs(side) > attackSideDeadZone)
            attackSide = side < 0f ? -1 : 1;
        else if (leftHand != null && rightHand != null)
            attackSide = (target.position - leftHand.position).sqrMagnitude <
                (target.position - rightHand.position).sqrMagnitude ? -1 : 1;
        else
            attackSide = side < 0f ? -1 : 1;

        animator.SetInteger(Side, attackSide);
        // Restart the selected swing at its boundary, never halfway through a strike.
        if (State == BehaviorState.Attacking)
            animator.CrossFadeInFixedTime(attackSide < 0 ? "AttackLeft" : "AttackRight", 0.16f, 0, 0f);
        // Animator normalized time tracks live speed/cutoff edits without stale wall-clock timers.
        nextAttackChoiceAt = float.PositiveInfinity;
    }

    void ChooseSearchDestination()
    {
        Vector2 offset = Random.insideUnitCircle * searchRadius;
        Vector3 point = lastKnownPosition + new Vector3(offset.x, 0f, offset.y);
        if (NavMesh.SamplePosition(point, out var hit, 2f, agent.areaMask))
        {
            var path = new NavMeshPath();
            if (agent.CalculatePath(hit.position, path) && path.status == NavMeshPathStatus.PathComplete)
                agent.SetDestination(hit.position);
        }
    }

    void EnterState(BehaviorState state)
    {
        if (State == state) return;
        State = state;
        animator.ResetTrigger("run");
        animator.ResetTrigger("idle");
        animator.SetBool(Attack, state == BehaviorState.Attacking);
        animator.SetInteger(Mode, (int)state);
    }

    void BeginTurnPass()
    {
        turnStartedAt = Time.time;
        animator.SetFloat("turnPlaybackSpeed", turnPlaybackSpeed);
        if (animationTuning != null && animationTuning.isActiveAndEnabled)
            animationTuning.Apply(turnPlaybackSpeed, CurrentWalkPlayback());
        stateEndsAt = float.PositiveInfinity;
    }

    float CurrentWalkPlayback()
    {
        float speed = new Vector2(agent.velocity.x, agent.velocity.z).magnitude;
        return Mathf.Clamp(speed / Mathf.Max(0.05f, searchAnimationReferenceSpeed) * searchAnimationMultiplier, 0.1f, 8f);
    }

    float Cutoff(string state)
    {
        return animationTuning != null && animationTuning.isActiveAndEnabled ? animationTuning.Cutoff(state) : 1f;
    }

    float SecondTurnStartSeconds()
    {
        if (!rearTurnSequence || animationTuning == null || !animationTuning.isActiveAndEnabled) return 0f;
        float length = turnClip != null ? turnClip.length : 1f;
        float end = EffectiveTurnCutoff() * length;
        return Mathf.Clamp(animationTuning.rearSecondTurnStartSeconds, 0f, Mathf.Max(0f, end - 0.05f));
    }

    float EffectiveTurnCutoff()
    {
        float length = turnClip != null ? turnClip.length : 1f;
        if (rearTurnSequence && animationTuning != null && animationTuning.isActiveAndEnabled && animationTuning.useRearTurnCutoffs)
        {
            float seconds = turnPassesRemaining > 1 ? animationTuning.rearFirstTurnPlaySeconds : animationTuning.rearSecondTurnPlaySeconds;
            return Mathf.Clamp(seconds / Mathf.Max(0.001f, length), 0.001f, 1f);
        }
        float cap = maximumTurnDuration * turnPlaybackSpeed / Mathf.Max(0.001f, length);
        return Mathf.Min(turnPlaybackFraction * Cutoff(turnSide < 0 ? "TurnLeft" : "TurnRight"), cap);
    }

    Vector3 AnimatedForward()
    {
        Vector3 forward = hips != null ? hips.TransformDirection(hipsForwardAxis) : transform.forward;
        forward.y = 0f;
        return forward.sqrMagnitude > 0.0001f ? forward.normalized : transform.forward;
    }

    void TransferAnimatedHeading()
    {
        if (visual == null || hips == null) return;
        // Transfer the already-visible heading into the navigation root. Counter-rotate
        // Visual in the same update, preserving its exact world pose at this boundary.
        Quaternion visualWorldRotation = visual.rotation;
        Vector3 visualWorldPosition = visual.position;
        Vector3 visualLocalPosition = visual.localPosition;
        // Rear passes land on an exact quarter turn, even if the authored clip is cut early.
        // Visual's counter-transform below preserves the pose and blends the remaining angle.
        transform.rotation = rearTurnSequence
            ? rearSequenceStartRotation * Quaternion.AngleAxis(turnSide * (turnPassesRemaining > 1 ? 90f : 180f), Vector3.up)
            : Quaternion.LookRotation(AnimatedForward());
        visual.rotation = visualWorldRotation;
        visual.position = visualWorldPosition;
        headingTransferStartOffset = visual.localPosition - visualLocalPosition;
        if (grounding != null) grounding.HandoffOffset = headingTransferStartOffset;
        headingTransferStartedAt = Time.time;
        headingTransferEndsAt = Time.time + turnHandoffBlend;
        headingTransferStartRotation = visual.localRotation;
    }

    void LateUpdate()
    {
        LateUpdateAudio();
        if (!initialized || visual == null || hips == null) return;
        if (Time.time < headingTransferEndsAt)
        {
            // Fade the counter-rotation with the outgoing pose. Incoming turn/run
            // motion remains authored, including the second turn for rear aggro.
            float progress = animator.IsInTransition(0)
                ? animator.GetAnimatorTransitionInfo(0).normalizedTime
                : (Time.time - headingTransferStartedAt) / Mathf.Max(0.001f, turnHandoffBlend);
            visual.localRotation = Quaternion.Slerp(headingTransferStartRotation, visualBaseRotation, Mathf.Clamp01(progress));
            if (grounding != null) grounding.HandoffOffset = Vector3.Lerp(headingTransferStartOffset, Vector3.zero, Mathf.Clamp01(progress));
        }
        else
        {
            visual.localRotation = visualBaseRotation;
            if (grounding != null) grounding.HandoffOffset = Vector3.zero;
        }
    }

    void StopNavigation()
    {
        if (!agent.isActiveAndEnabled || !agent.isOnNavMesh) return;
        agent.ResetPath();
        agent.isStopped = true;
        agent.updateRotation = false;
    }

    void OnDisable()
    {
        if (staticNoise) staticNoise.Stop();
        if (!initialized) return;
        if (directMovement) directMovement.enabled = false;
        StopNavigation();
        agent.speed = chaseSpeed;
        agent.updateRotation = true;
        IsProvoked = false;
        State = BehaviorState.Idle;
        headingTransferEndsAt = 0f;
        turnPassesRemaining = 0;
        rearTurnSequence = false;
        if (visual != null) visual.localRotation = visualBaseRotation;
        if (grounding != null) grounding.HandoffOffset = Vector3.zero;
        // Death playback disables behavior updates but must retain the death Animator state.
        if (preserveAnimatorStateOnDisable) return;
        animator.SetBool(Attack, false);
        searchMoving = false;
        animator.SetBool(SearchMoving, false);
        animator.SetInteger(Mode, 0);
    }

    public void StopForDeath()
    {
        preserveAnimatorStateOnDisable = true;
        enabled = false;
    }
}
