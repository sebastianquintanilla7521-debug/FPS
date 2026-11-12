using UnityEngine;
using UnityEngine.AI;

// Foundation: Week 12 EnemyAI tutorial; animation calls: Week 13 tutorial.
public class EnemyAI : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] float chaseRange = 5.0f;

    float distanceToTarget = Mathf.Infinity;
    private bool isProvoked = false;
    NavMeshAgent nma;
    TVHeadEnemyBehavior tvHeadBehavior;
    PlayerHealth playerHealth;
    [SerializeField] int attackDamage = 15;
    [SerializeField] float attackCooldown = 1.25f;
    float nextAttackTime;

    void Start()
    {
        nma = GetComponent<NavMeshAgent>();
        tvHeadBehavior = GetComponent<TVHeadEnemyBehavior>();
        if (target) playerHealth = target.GetComponent<PlayerHealth>();
    }

    void Update()
    {
        // Small setup safeguard; the tracking logic below follows the class example.
        if (target == null || nma == null || !nma.isActiveAndEnabled || !nma.isOnNavMesh)
            return;

        distanceToTarget = Vector3.Distance(target.position, transform.position);

        // Optional TVHead extension: the class example keeps its original behavior.
        if (tvHeadBehavior != null && tvHeadBehavior.isActiveAndEnabled)
        {
            bool engage = tvHeadBehavior.Tick(target, chaseRange, distanceToTarget, nma);
            isProvoked = tvHeadBehavior.IsProvoked;
            if (engage) EngageTarget();
            return;
        }

        if (isProvoked)
        {
            EngageTarget();
        }
        else if (distanceToTarget <= chaseRange)
        {
            isProvoked = true;
        }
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
        GetComponent<Animator>().SetBool("attack", false);
        GetComponent<Animator>().SetTrigger("run");
        nma.SetDestination(target.position);
    }

    private void AttackTarget()
    {
        GetComponent<Animator>().SetBool("attack", true);
        if (playerHealth && Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackCooldown;
            playerHealth.Damage(attackDamage);
        }

        // Temporary attack check from the tutorial; uncomment when debugging.
        // print(name + " is attacking " + target.name);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, chaseRange);
    }
}
