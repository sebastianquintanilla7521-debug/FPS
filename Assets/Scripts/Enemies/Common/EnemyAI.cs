using UnityEngine;
using UnityEngine.AI;

public class EnemyAI : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] float chaseRange = 5.0f;

    float distanceToTarget = Mathf.Infinity;
    private bool isProvoked = false;
    NavMeshAgent nma;
    Animator animator;
    TVHeadEnemyBehavior tvHeadBehavior;
    PlayerHealth playerHealth;
    EnemyAudioProfile audioProfile;
    [SerializeField] int attackDamage = 15;
    [SerializeField] float attackCooldown = 1.25f;
    float nextAttackTime;

    void Start()
    {
        nma = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        tvHeadBehavior = GetComponent<TVHeadEnemyBehavior>();
        audioProfile = GetComponent<EnemyAudioProfile>();
        ResolvePlayerHealth();
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        ResolvePlayerHealth();
    }

    void ResolvePlayerHealth()
    {
        playerHealth = target ? target.GetComponentInParent<PlayerHealth>() : null;
        if (!playerHealth && target) playerHealth = target.GetComponentInChildren<PlayerHealth>(true);
    }

    void Update()
    {
        if (Time.timeScale == 0f || !target || !nma || !nma.isActiveAndEnabled)
            return;

        distanceToTarget = Vector3.Distance(target.position, transform.position);

        if (tvHeadBehavior != null && tvHeadBehavior.isActiveAndEnabled)
        {
            if (!tvHeadBehavior.EnsureNavigation())
            {
                if (tvHeadBehavior.TickOffMesh(target, chaseRange, distanceToTarget)) AttackTarget();
                return;
            }
            bool readyToEngage = tvHeadBehavior.Tick(target, chaseRange, distanceToTarget);
            isProvoked = tvHeadBehavior.IsProvoked;
            if (!readyToEngage) return;
            if (tvHeadBehavior.State == TVHeadEnemyBehavior.BehaviorState.Attacking) AttackTarget();
            else ChaseTarget();
            return;
        }
        else
        {
            if (!nma.isOnNavMesh) return;
            if (!isProvoked)
            {
                isProvoked = distanceToTarget <= chaseRange;
                return;
            }
        }
        EngageTarget();
    }

    private void EngageTarget()
    {
        if (distanceToTarget >= nma.stoppingDistance)
        {
            ChaseTarget();
        }
        if (distanceToTarget <= nma.stoppingDistance)
        {
            AttackTarget();
        }
    }

    private void ChaseTarget()
    {
        animator.SetBool("attack", false);
        animator.SetTrigger("run");
        nma.SetDestination(target.position);
    }

    private void AttackTarget()
    {
        animator.SetBool("attack", true);
        if (playerHealth && Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackCooldown;
            playerHealth.TakeDamage(attackDamage);
            if (audioProfile) audioProfile.PlayAttack();
            else GameAudioDirector.Play(GameAudioCue.EnemyAttack, transform.position);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, chaseRange);
    }
}
