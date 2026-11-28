using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Blends from the current animation into the authored TV head death pose.</summary>
[DisallowMultipleComponent]
public sealed class TVHeadDeathAnimation : MonoBehaviour
{
    [SerializeField] AnimationClip hitFromFrontClip;
    [SerializeField] AnimationClip hitFromBackClip;
    [SerializeField] string fallForwardState = "DeathForward";
    [SerializeField] string fallBackwardState = "DeathBackward";
    [SerializeField, Min(0f)] float deathHangTime = .25f;
    [SerializeField, Min(0f)] float deathBlendDuration = .25f;
    [SerializeField, Min(0f)] float deathClipStartTime = 1f;

    Animator animator;
    EnemyHealth health;

    void Awake()
    {
        animator = GetComponent<Animator>();
        health = GetComponent<EnemyHealth>();
    }

    public bool TryPlay(Vector3 attackerPosition)
    {
        if (!animator || !animator.runtimeAnimatorController) return false;

        bool hitFromFront = Vector3.Dot(transform.forward, attackerPosition - transform.position) >= 0f;
        string state = hitFromFront ? fallBackwardState : fallForwardState;
        AnimationClip clip = hitFromFront ? hitFromFrontClip : hitFromBackClip;
        int stateHash = Animator.StringToHash("Base Layer." + state);
        if (!clip || !animator.HasState(0, stateHash)) return false;

        StopCharacterControl();

        // Stop locomotion transitions, then crossfade from the currently displayed
        // pose into the death state one second into its clip.
        if (HasIntParameter(animator, "behaviorMode")) animator.SetInteger("behaviorMode", -1);
        animator.SetFloat("deathForwardPlaybackSpeed", 1f);
        animator.SetFloat("deathBackwardPlaybackSpeed", 1f);
        animator.speed = 1f;
        float startTime = Mathf.Min(deathClipStartTime, Mathf.Max(0f, clip.length - .05f));
        StartCoroutine(PlayDeathAfterHang(stateHash, startTime, clip.length));
        return true;
    }

    void StopCharacterControl()
    {
        var agent = GetComponent<NavMeshAgent>();
        if (agent && agent.isActiveAndEnabled)
        {
            if (agent.isOnNavMesh) agent.isStopped = true;
            agent.enabled = false;
        }
        var ai = GetComponent<EnemyAI>();
        if (ai) ai.enabled = false;
        var behavior = GetComponent<TVHeadEnemyBehavior>();
        if (behavior) behavior.StopForDeath();
        var grounding = GetComponent<TVHeadGrounding>();
        if (grounding) grounding.enabled = false;
        var tuning = GetComponent<TVHeadAnimationTuning>();
        if (tuning) tuning.enabled = false;
        var collider = GetComponent<Collider>();
        if (collider) collider.enabled = false;
    }

    static bool HasIntParameter(Animator target, string parameterName)
    {
        foreach (var parameter in target.parameters)
            if (parameter.name == parameterName && parameter.type == AnimatorControllerParameterType.Int)
                return true;
        return false;
    }

    IEnumerator PlayDeathAfterHang(int stateHash, float startTime, float clipLength)
    {
        if (deathHangTime > 0f) yield return new WaitForSeconds(deathHangTime);
        if (!animator) yield break;
        animator.CrossFadeInFixedTime(stateHash, deathBlendDuration, 0, startTime);
        yield return new WaitForSeconds(Mathf.Max(.1f, clipLength - startTime));
        if (health) health.FinishDeathAnimation();
        else Destroy(gameObject);
    }
}
