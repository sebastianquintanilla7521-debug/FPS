using UnityEngine;

/// <summary>Classifies hits near the animated head bone as headshots.</summary>
[DisallowMultipleComponent]
public sealed class TVHeadHitboxSetup : MonoBehaviour
{
    [SerializeField, Min(0.05f), Tooltip("World-space radius around the animated head bone that counts as a headshot, multiplied by the model scale.")]
    float headshotRadius = 0.32f;
    [SerializeField, Range(0.5f, 0.9f), Tooltip("Fallback threshold, measured up the body capsule, when the animated head bone is unavailable.")]
    float headshotHeightFraction = 0.62f;

    Transform head;

    void Awake()
    {
        foreach (var bone in GetComponentsInChildren<Transform>(true))
            if (bone.name == "mixamorig:Head") { head = bone; break; }
    }

    public bool IsHeadshotPoint(Vector3 point)
    {
        if (head)
        {
            Vector3 scale = head.lossyScale;
            float worldRadius = headshotRadius * Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z));
            return (point - head.position).sqrMagnitude <= worldRadius * worldRadius;
        }
        var capsule = GetComponent<CapsuleCollider>();
        if (!capsule) return false;
        Bounds bounds = capsule.bounds;
        return point.y >= Mathf.Lerp(bounds.min.y, bounds.max.y, headshotHeightFraction);
    }
}
