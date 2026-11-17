using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Plays one of the authored TV head falls based on the direction of the lethal hit.</summary>
[DisallowMultipleComponent]
public sealed class TVHeadDeathAnimation : MonoBehaviour
{
    [SerializeField] AnimationClip hitFromFrontClip;
    [SerializeField] AnimationClip hitFromBackClip;
    [SerializeField] string fallForwardState = "DeathForward";
    [SerializeField] string fallBackwardState = "DeathBackward";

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
        // A hit to the front makes the enemy fall backward; a hit from behind makes it fall forward.
        string state = hitFromFront ? fallBackwardState : fallForwardState;
        AnimationClip clip = hitFromFront ? hitFromFrontClip : hitFromBackClip;
        int stateHash = Animator.StringToHash("Base Layer." + state);
        if (!clip || !animator.HasState(0, stateHash)) return false;

        var agent = GetComponent<NavMeshAgent>();
        if (agent && agent.isActiveAndEnabled)
        {
            if (agent.isOnNavMesh) agent.isStopped = true;
            agent.enabled = false;
        }
        var ai = GetComponent<EnemyAI>();
        if (ai) ai.enabled = false;
        var behavior = GetComponent<TVHeadEnemyBehavior>();
        if (behavior) behavior.enabled = false;
        // TVHeadAnimationTuning continuously writes animator parameters and restarts
        // shortened loops. It must be stopped before the one-shot death pose begins.
        var tuning = GetComponent<TVHeadAnimationTuning>();
        if (tuning) tuning.enabled = false;
        var collider = GetComponent<Collider>();
        if (collider) collider.enabled = false;

        // The locomotion controller has Any State transitions keyed by behaviorMode.
        // Move it outside those values so none can interrupt this death state.
        if (HasIntParameter(animator, "behaviorMode")) animator.SetInteger("behaviorMode", -1);
        // Death states use parameterized state speed. The locomotion tuning component
        // never writes these two parameters, so their controller defaults are zero.
        animator.SetFloat("deathForwardPlaybackSpeed", 1f);
        animator.SetFloat("deathBackwardPlaybackSpeed", 1f);
        animator.speed = 1f;
        animator.Play(stateHash, 0, 0f);
        animator.Update(0f);
        StartCoroutine(FinishAfter(clip.length / Mathf.Max(0.01f, animator.speed)));
        return true;
    }

    static bool HasIntParameter(Animator target, string parameterName)
    {
        foreach (var parameter in target.parameters)
            if (parameter.name == parameterName && parameter.type == AnimatorControllerParameterType.Int)
                return true;
        return false;
    }

    IEnumerator FinishAfter(float duration)
    {
        yield return new WaitForSeconds(Mathf.Max(0.1f, duration));
        if (health) health.FinishDeathAnimation();
        else Destroy(gameObject);
    }
}
