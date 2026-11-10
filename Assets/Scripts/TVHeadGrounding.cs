using UnityEngine;

// Compensates for NavMesh voxel height above/below the rendered floor.
// Animation foot contact is baked into the extracted clips; navigation remains untouched.
[DefaultExecutionOrder(100)]
public class TVHeadGrounding : MonoBehaviour
{
    [SerializeField] Transform visual;
    [SerializeField, Min(0f)] float maximumAdjustment = 0.5f;
    [SerializeField] LayerMask groundLayers = ~0;
    public Vector3 HandoffOffset { get; set; }
    Vector3 visualBasePosition;
    readonly RaycastHit[] hits = new RaycastHit[32];

    void Awake()
    {
        if (visual == null) visual = transform.Find("Visual");
        if (visual != null) visualBasePosition = visual.localPosition;
    }

    void LateUpdate()
    {
        if (visual == null) return;
        int count = Physics.RaycastNonAlloc(transform.position + Vector3.up * 0.6f,
            Vector3.down, hits, 1.8f, groundLayers, QueryTriggerInteraction.Ignore);
        float nearest = float.PositiveInfinity;
        float correction = 0f;
        for (int i = 0; i < count; i++)
        {
            var hit = hits[i];
            if (hit.transform.IsChildOf(transform) || hit.collider is CharacterController ||
                hit.collider.attachedRigidbody != null || Vector3.Dot(hit.normal, Vector3.up) < 0.5f)
                continue;
            if (hit.distance >= nearest) continue;
            nearest = hit.distance;
            correction = Mathf.Clamp(hit.point.y - transform.position.y, -maximumAdjustment, maximumAdjustment);
        }
        visual.localPosition = visualBasePosition + transform.InverseTransformVector(Vector3.up * correction) + HandoffOffset;
    }

    void OnDisable()
    {
        HandoffOffset = Vector3.zero;
        if (visual != null) visual.localPosition = visualBasePosition;
    }
}
