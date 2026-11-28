using System.Collections.Generic;
using UnityEngine;

/// <summary>Builds a compact bone ragdoll at runtime and enables it when the TVHead dies.</summary>
[DisallowMultipleComponent]
public sealed class TVHeadRagdoll : MonoBehaviour
{
    [SerializeField, Min(2f)] float corpseLifetime = 8f;
    [SerializeField, Min(.1f)] float maxDepenetrationVelocity = .25f;
    [SerializeField, Min(0f)] float impactImpulse = 2.5f;
    [SerializeField, Min(0f)] float downwardImpulse = 4f;
    [SerializeField, Min(0f)] float tumbleImpulse = .7f;

    readonly List<Rigidbody> bodies = new List<Rigidbody>();
    readonly List<Collider> colliders = new List<Collider>();
    readonly List<Collider> originalColliders = new List<Collider>();
    Rigidbody hipsBody;
    Rigidbody upperBody;
    bool isReady;
    bool isActive;

    public bool IsReady => isReady;
    public float CorpseLifetime => corpseLifetime;

    void Awake()
    {
        if (Application.isPlaying) BuildRagdoll();
    }

    void BuildRagdoll()
    {
        // The animated model may already have hit colliders. Keep these separate
        // so they cannot overlap the generated bone shapes when physics takes over.
        originalColliders.AddRange(GetComponentsInChildren<Collider>(true));

        Transform hips = FindBone("Hips");
        Transform spine = FindBone("Spine");
        Transform spine1 = FindBone("Spine1");
        Transform spine2 = FindBone("Spine2");
        Transform neck = FindBone("Neck");
        Transform head = FindBone("Head");
        Transform leftArm = FindBone("LeftArm");
        Transform leftForeArm = FindBone("LeftForeArm");
        Transform leftHand = FindBone("LeftHand");
        Transform rightArm = FindBone("RightArm");
        Transform rightForeArm = FindBone("RightForeArm");
        Transform rightHand = FindBone("RightHand");
        Transform leftUpLeg = FindBone("LeftUpLeg");
        Transform leftLeg = FindBone("LeftLeg");
        Transform leftFoot = FindBone("LeftFoot");
        Transform rightUpLeg = FindBone("RightUpLeg");
        Transform rightLeg = FindBone("RightLeg");
        Transform rightFoot = FindBone("RightFoot");

        if (!hips || !spine || !spine1 || !spine2 || !neck || !head || !leftArm || !leftForeArm ||
            !rightArm || !rightForeArm || !leftUpLeg || !leftLeg || !rightUpLeg || !rightLeg)
            return;

        AddSegment(hips, spine, .15f, 8f);
        AddSegment(spine, spine1, .13f, 5f);
        AddSegment(spine1, spine2, .14f, 5f);
        AddSegment(spine2, neck, .09f, 2f);
        AddSegment(neck, head, .10f, 3f);
        AddSegment(spine2, leftArm, .075f, 2.5f);
        AddSegment(leftArm, leftForeArm, .065f, 2f);
        AddSegment(leftForeArm, leftHand, .05f, 1f);
        AddSegment(spine2, rightArm, .075f, 2.5f);
        AddSegment(rightArm, rightForeArm, .065f, 2f);
        AddSegment(rightForeArm, rightHand, .05f, 1f);
        AddSegment(hips, leftUpLeg, .10f, 5f);
        AddSegment(leftUpLeg, leftLeg, .085f, 4f);
        if (leftFoot) AddSegment(leftLeg, leftFoot, .07f, 1.5f);
        AddSegment(hips, rightUpLeg, .10f, 5f);
        AddSegment(rightUpLeg, rightLeg, .085f, 4f);
        if (rightFoot) AddSegment(rightLeg, rightFoot, .07f, 1.5f);

        hipsBody = hips.GetComponent<Rigidbody>();
        upperBody = spine2.GetComponent<Rigidbody>();
        isReady = hipsBody && bodies.Count >= 10;
        if (!isReady) return;

        foreach (var body in bodies)
        {
            body.isKinematic = true;
            body.useGravity = false;
        }
        foreach (var collider in colliders) collider.enabled = false;
    }

    void AddSegment(Transform start, Transform end, float radius, float mass)
    {
        if (!start || !end) return;
        var body = EnsureBody(start, mass);
        EnsureBody(end, mass * .7f);
        Vector3 localDelta = start.InverseTransformPoint(end.position);
        float length = localDelta.magnitude;
        if (length > .005f)
        {
            var shape = new GameObject("Ragdoll Shape - " + start.name.Replace("mixamorig:", ""));
            shape.transform.SetParent(start, false);
            shape.transform.localPosition = localDelta * .5f;
            shape.transform.localRotation = Quaternion.FromToRotation(Vector3.up, localDelta.normalized);
            var capsule = shape.AddComponent<CapsuleCollider>();
            capsule.direction = 1;
            capsule.radius = radius;
            capsule.height = Mathf.Max(length + radius * .7f, radius * 2f);
            colliders.Add(capsule);
        }

        // Attach the joint to the child bone and connect it to the segment's
        // parent. This preserves each limb link when the animator is disabled.
        var childBody = end.GetComponent<Rigidbody>();
        if (childBody && body && childBody != body && !end.GetComponent<CharacterJoint>())
        {
            var joint = end.gameObject.AddComponent<CharacterJoint>();
            // We calculate the connected anchor from the live pose below. Leave
            // Unity's auto-anchor mode off or it can keep shifting the joint as
            // the nested bone bodies start moving, stretching the torso upward.
            joint.autoConfigureConnectedAnchor = false;
            joint.connectedBody = body;
            joint.anchor = Vector3.zero;
            joint.connectedAnchor = body.transform.InverseTransformPoint(end.position);
            joint.enableCollision = false;
            joint.enablePreprocessing = true;
            joint.lowTwistLimit = new SoftJointLimit { limit = -25f, bounciness = 0f, contactDistance = .5f };
            joint.highTwistLimit = new SoftJointLimit { limit = 25f, bounciness = 0f, contactDistance = .5f };
            joint.swing1Limit = new SoftJointLimit { limit = 35f, bounciness = 0f, contactDistance = .5f };
            joint.swing2Limit = new SoftJointLimit { limit = 35f, bounciness = 0f, contactDistance = .5f };
        }
    }

    Rigidbody EnsureBody(Transform bone, float mass)
    {
        var body = bone.GetComponent<Rigidbody>();
        if (!body) body = bone.gameObject.AddComponent<Rigidbody>();
        body.mass = mass;
        body.linearDamping = .15f;
        body.angularDamping = .65f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.Continuous;
        body.maxAngularVelocity = 18f;
        // Bone colliders can begin slightly inside the floor at the death pose.
        // Cap solver separation speed so that overlap correction cannot launch them.
        body.maxDepenetrationVelocity = maxDepenetrationVelocity;
        body.solverIterations = 12;
        body.solverVelocityIterations = 12;
        if (!bodies.Contains(body)) bodies.Add(body);

        if (bone.name.EndsWith(":Head") && !bone.GetComponent<SphereCollider>())
        {
            var sphere = bone.gameObject.AddComponent<SphereCollider>();
            sphere.radius = .105f;
            colliders.Add(sphere);
        }
        return body;
    }

    Transform FindBone(string shortName)
    {
        string expected = "mixamorig:" + shortName;
        foreach (var candidate in GetComponentsInChildren<Transform>(true))
            if (candidate.name == expected) return candidate;
        return null;
    }

    public bool Activate(Vector3 attackerPosition)
    {
        if (!isReady || isActive) return false;
        isActive = true;
        RebindJointsToCurrentPose();
        foreach (var collider in originalColliders)
            if (collider) collider.enabled = false;

        // Adjacent bone shapes begin overlapped by design. Ignore ragdoll
        // self-collision to prevent the solver from exploding the skeleton apart.
        for (int i = 0; i < colliders.Count; i++)
        {
            if (!colliders[i]) continue;
            for (int j = i + 1; j < colliders.Count; j++)
                if (colliders[j]) Physics.IgnoreCollision(colliders[i], colliders[j], true);
        }

        foreach (var collider in colliders) if (collider) collider.enabled = true;
        IgnoreNearbyCharacters();
        foreach (var body in bodies)
        {
            if (!body) continue;
            body.useGravity = true;
            body.isKinematic = false;
            // Clear any velocity inferred from the last animated frame after the
            // body becomes dynamic; assigning while kinematic can be ignored.
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        Physics.SyncTransforms();

        // Push away from the shot across the ground plane while driving down
        // into the collapse. Keeping the vertical component negative prevents
        // the impact from launching the articulated body upward.
        Vector3 fallDirection = transform.position - attackerPosition;
        fallDirection.y = 0f;
        if (fallDirection.sqrMagnitude < .001f) fallDirection = transform.forward;
        fallDirection.Normalize();
        Vector3 impact = fallDirection * impactImpulse + Vector3.down * downwardImpulse;
        if (hipsBody) hipsBody.AddForce(impact, ForceMode.Impulse);
        if (upperBody && tumbleImpulse > 0f)
            upperBody.AddTorque(Random.insideUnitSphere * tumbleImpulse, ForceMode.Impulse);
        return true;
    }

    void RebindJointsToCurrentPose()
    {
        // The Animator may have moved every bone since Awake. Recalculate the
        // joint anchors from the pose being handed to physics, or the solver
        // will pull the skeleton toward its old bind pose when it wakes up.
        foreach (var joint in GetComponentsInChildren<CharacterJoint>(true))
        {
            if (!joint || !joint.connectedBody) continue;
            joint.autoConfigureConnectedAnchor = false;
            joint.anchor = Vector3.zero;
            Vector3 worldAnchor = joint.transform.TransformPoint(joint.anchor);
            joint.connectedAnchor = joint.connectedBody.transform.InverseTransformPoint(worldAnchor);
        }
        Physics.SyncTransforms();
    }

    void IgnoreNearbyCharacters()
    {
        // A newly enabled corpse can overlap the player or another enemy. Ignore
        // those character colliders for this short-lived corpse; keep world collision.
        var ignored = new HashSet<Collider>();
        foreach (var ragdollCollider in colliders)
        {
            if (!ragdollCollider || !ragdollCollider.enabled) continue;
            var nearby = Physics.OverlapBox(ragdollCollider.bounds.center,
                ragdollCollider.bounds.extents + Vector3.one * .05f,
                ragdollCollider.transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            foreach (var other in nearby)
            {
                if (!other || ignored.Contains(other) || other.transform.IsChildOf(transform)) continue;
                bool isCharacter = other.GetComponentInParent<CharacterController>() ||
                                   other.GetComponentInParent<EnemyHealth>() ||
                                   other.GetComponentInParent<EnemyAI>() ||
                                   other.CompareTag("Player");
                if (!isCharacter) continue;
                ignored.Add(other);
                Physics.IgnoreCollision(ragdollCollider, other, true);
            }
        }
    }
}
