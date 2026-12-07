using UnityEngine;

public sealed class SpiderVent : MonoBehaviour
{
    [SerializeField] RotaryStalker spiderPrefab;
    [SerializeField, Min(.25f)] float activationRadius = 20f;
    [Tooltip("Optional defeat flag from an earlier version of the encounter.")]
    [SerializeField] string saveId;
    Transform player;
    CharacterController controller;
    RotaryStalker spider;
    string defeatedKey;
    bool armed, spawned;

    void Awake()
    {
        // A placed vent keeps a separate encounter record from its neighbors.
        Vector3 p = transform.position * 100f;
        defeatedKey =
            $"Vent:{gameObject.scene.path}:{Mathf.RoundToInt(p.x)},{Mathf.RoundToInt(p.y)},{Mathf.RoundToInt(p.z)}";
    }

    void OnEnable()
    {
        MorningPhoneEncounter.RoomExited += Arm;
        GameSaveSystem.SaveStateRestored += Restore;
        if (GameSaveSystem.HasStoryFlag(MorningPhoneEncounter.ExitFlag)) Arm();
    }

    void OnDisable()
    {
        MorningPhoneEncounter.RoomExited -= Arm;
        GameSaveSystem.SaveStateRestored -= Restore;
    }

    void Restore()
    {
        if (spider) { spider.gameObject.SetActive(false); Destroy(spider.gameObject); }
        armed = spawned = false;
        if (GameSaveSystem.HasStoryFlag(MorningPhoneEncounter.ExitFlag)) Arm();
    }

    void Arm()
    {
        armed = !GameSaveSystem.HasStoryFlag(defeatedKey) && !GameSaveSystem.HasStoryFlag(saveId);
    }

    bool LocatePlayer()
    {
        if (player) return true;
        var actor = GameObject.FindGameObjectWithTag("Player");
        if (!actor) return false;
        player = actor.transform;
        controller = actor.GetComponent<CharacterController>();
        return true;
    }

    bool TryLanding(out Vector3 landing, out Vector3 crawlDirection)
    {
        landing = default;
        crawlDirection = transform.right;
        Vector3 center = controller ? controller.bounds.center : player.position + Vector3.up;
        Vector3 velocity = controller ? Vector3.ProjectOnPlane(controller.velocity, Vector3.up) : Vector3.zero;
        float speed = velocity.magnitude;
        Vector3 heading = speed > .4f ? velocity / speed : Vector3.ProjectOnPlane(player.forward, Vector3.up).normalized;
        Vector3 toVent = transform.position - center;
        float ahead = Vector3.Dot(toVent, heading);
        if (toVent.sqrMagnitude > activationRadius * activationRadius || ahead < 1f) return false;

        // The player must approach from the hall side and be able to see the opening.
        Vector3 lip = transform.position + transform.forward * .45f;
        if (Vector3.Dot(center - transform.position, transform.forward) < .1f ||
            Physics.Linecast(center, lip, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;

        float lead = speed * RotaryStalker.VentDropSeconds + 2f;
        Vector3 intercept = center + heading * Mathf.Max(lead, ahead);
        Vector3 reach = Vector3.ProjectOnPlane(intercept - lip, Vector3.up);
        Vector3 above = lip + Vector3.ClampMagnitude(reach, 3.4f);
        if (Vector3.Dot(above - center, heading) < lead - .4f) return false;

        Vector3 dropOrigin = above - Vector3.up * .4f;
        if (Physics.Linecast(lip, dropOrigin, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
            !Physics.Raycast(dropOrigin, Vector3.down, out var floor, 7f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
            floor.normal.y < .65f || Mathf.Abs(floor.point.y - player.position.y) > 1.5f) return false;
        landing = floor.point + Vector3.up * .03f;
        if (Vector3.Dot(reach, crawlDirection) < 0f) crawlDirection = -crawlDirection;
        return true;
    }

    void Update()
    {
        if (!armed || spawned || !spiderPrefab || Time.timeScale <= 0f || !LocatePlayer()) return;
        if (EnemyPopulationBudget.ActiveCount >= EnemyPopulationBudget.GlobalLimit ||
            !TryLanding(out var landing, out var crawlDirection)) return;
        Vector3 inward = transform.forward;
        spider = Instantiate(spiderPrefab, transform.position - inward * .28f, Quaternion.identity);
        if (!spider.gameObject.activeSelf) { Destroy(spider.gameObject); return; }
        spawned = true;
        spider.GetComponent<EnemyHealth>().Died += () => GameSaveSystem.MarkStoryFlag(defeatedKey);
        spider.EnterFromVent(transform.position, inward, crawlDirection, landing);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, activationRadius);
        Gizmos.DrawRay(transform.position, transform.forward);
    }
}
