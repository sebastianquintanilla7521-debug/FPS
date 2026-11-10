using System;
using UnityEngine;

// Temporary tuning controls, separate from the professor's EnemyAI/NavMesh tracking.
[DisallowMultipleComponent, RequireComponent(typeof(Animator))]
public class TVHeadAnimationTuning : MonoBehaviour
{
    [Serializable]
    public class ClipSettings
    {
        [Range(0.1f, 4f)] public float speed = 1f;
        [Range(0.05f, 1f)] public float playUntil = 1f;
    }

    [Range(0.1f, 4f), Tooltip("Playback multiplier for every animation. Does not change NavMesh movement speed.")]
    public float allAnimationSpeed = 1f;
    [Range(0.05f, 1f), Tooltip("Portion of every clip to play. 1 = full clip; 0.5 = first half. Looping behaviors repeat the shortened cycle.")]
    public float allAnimationPlayUntil = 1f;

    [Tooltip("Use exact clip-time cut points for each half of the rear-aggro turn, overriding fraction cutoffs.")]
    public bool useRearTurnCutoffs = true;
    [Range(0.05f, 10f), Tooltip("Clip-time seconds played in the first rear turn. Playback speed still affects real duration.")]
    public float rearFirstTurnPlaySeconds = 0.48f;
    [Range(0.05f, 10f), Tooltip("Clip-time seconds played in the second rear turn before running.")]
    public float rearSecondTurnPlaySeconds = 1.26f;
    [Range(0f, 10f), Tooltip("Skip this many clip-time seconds at the beginning of the second rear turn. Clamped before its end cutoff.")]
    public float rearSecondTurnStartSeconds = 0.332f;
    [Range(0.1f, 4f), Tooltip("Additional playback multiplier for only the FIRST rear turn.")]
    public float rearFirstTurnSpeed = 2f;
    [Range(0.1f, 4f), Tooltip("Additional playback multiplier for only the SECOND rear turn.")]
    public float rearSecondTurnSpeed = 1.19f;

    public ClipSettings idle = new ClipSettings();
    public ClipSettings run = new ClipSettings();
    public ClipSettings turnRight = new ClipSettings();
    public ClipSettings turnLeft = new ClipSettings();
    public ClipSettings attackRight = new ClipSettings();
    public ClipSettings attackLeft = new ClipSettings();
    public ClipSettings searchStart = new ClipSettings();
    public ClipSettings searchLoop = new ClipSettings();

    Animator animator;
    TVHeadEnemyBehavior behavior;
    float baseTurnSpeed = 1.5f;
    float baseWalkSpeed = 1f;
    int lastRestartFrame = -1;

    void Awake() { animator = GetComponent<Animator>(); }
    void Update() { Apply(baseTurnSpeed, baseWalkSpeed); }

    public void Apply(float turnSpeed, float walkSpeed)
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (behavior == null) behavior = GetComponent<TVHeadEnemyBehavior>();
        int rearPass = behavior != null ? behavior.RearTurnPass : 0;
        float rearSpeed = rearPass == 1 ? rearFirstTurnSpeed : rearPass == 2 ? rearSecondTurnSpeed : 1f;
        rearSpeed = Mathf.Clamp(rearSpeed, 0.1f, 4f);
        baseTurnSpeed = turnSpeed;
        baseWalkSpeed = walkSpeed;
        animator.speed = Mathf.Clamp(allAnimationSpeed, 0.1f, 4f);
        animator.SetFloat("idlePlaybackSpeed", Speed("Idle"));
        animator.SetFloat("runPlaybackSpeed", Speed("Run"));
        animator.SetFloat("turnRightPlaybackSpeed", turnSpeed * Speed("TurnRight") * rearSpeed);
        animator.SetFloat("turnLeftPlaybackSpeed", turnSpeed * Speed("TurnLeft") * rearSpeed);
        animator.SetFloat("attackRightPlaybackSpeed", Speed("AttackRight"));
        animator.SetFloat("attackLeftPlaybackSpeed", Speed("AttackLeft"));
        animator.SetFloat("searchStartPlaybackSpeed", walkSpeed * Speed("SearchStart"));
        animator.SetFloat("searchLoopPlaybackSpeed", walkSpeed * Speed("SearchLoop"));
        RestartShortenedLoop();
    }

    public float Speed(string state) { return Mathf.Clamp(Settings(state).speed, 0.1f, 4f); }
    public float Cutoff(string state)
    {
        return Mathf.Clamp(allAnimationPlayUntil * Settings(state).playUntil, 0.05f, 1f);
    }

    ClipSettings Settings(string state)
    {
        switch (state)
        {
            case "Run": return run;
            case "TurnRight": return turnRight;
            case "TurnLeft": return turnLeft;
            case "AttackRight": return attackRight;
            case "AttackLeft": return attackLeft;
            case "SearchStart": return searchStart;
            case "SearchLoop": return searchLoop;
            default: return idle;
        }
    }

    void RestartShortenedLoop()
    {
        if (lastRestartFrame == Time.frameCount || animator.IsInTransition(0)) return;
        var state = animator.GetCurrentAnimatorStateInfo(0);
        string name = state.IsName("Idle") ? "Idle" : state.IsName("Run") ? "Run" :
            state.IsName("SearchLoop") ? "SearchLoop" : null;
        if (name == null || Cutoff(name) >= 0.999f || state.normalizedTime % 1f < Cutoff(name)) return;
        lastRestartFrame = Time.frameCount;
        animator.CrossFadeInFixedTime(state.fullPathHash, 0.04f, 0, 0f);
    }

    void OnDisable() { if (animator != null) animator.speed = 1f; }
}
