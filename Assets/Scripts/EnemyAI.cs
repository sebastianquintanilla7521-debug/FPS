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

    void Start()
    {
        nma = GetComponent<NavMeshAgent>();
        tvHeadBehavior = GetComponent<TVHeadEnemyBehavior>();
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

        // Temporary attack check from the tutorial; uncomment when debugging.
        // print(name + " is attacking " + target.name);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, chaseRange);
    }
}
