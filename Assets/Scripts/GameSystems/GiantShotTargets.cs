using System.Collections.Generic;
using UnityEngine;

// Hit volumes follow the animated joints. Only the shotgun queries these trigger colliders.
public sealed class GiantShotTargets : MonoBehaviour
{
    readonly List<Collider> volumes = new List<Collider>();

    public void Build(Transform actor, Transform face)
    {
        var joints = new Dictionary<string, Transform>();
        foreach (var joint in actor.GetComponentsInChildren<Transform>(true))
            joints[joint.name] = joint;
        foreach (string side in new[] { "Left", "Right" })
        {
            Segment(joints["G_" + side + "Shoulder"], joints["G_" + side + "Elbow"], .55f);
            Segment(joints["G_" + side + "Elbow"], joints["G_" + side + "Wrist"], .45f);
            Sphere(joints["G_" + side + "Wrist"], 1f);
        }
        foreach (var joint in joints.Values)
        {
            if (joint.name.Contains("loop_CTRL") && joint.parent)
                Segment(joint.parent, joint, .25f);
        }
        Segment(joints["G_Body"], joints["G_Chest"], 2.3f);
        Segment(joints["G_Chest"], joints["G_NeckBase"], 1.45f);
        Segment(joints["G_NeckBase"], joints["G_Head"], .8f);
        Segment(joints["G_Head"], face, 1.65f);
        Segment(joints["G_Body"], joints["G_TailBase"], 1.3f);
        Segment(joints["G_TailBase"], joints["G_TailMid"], 1f);
        Segment(joints["G_TailMid"], joints["G_TailTip"], .75f);
    }

    GameObject Holder(Transform parent)
    {
        var holder = new GameObject("Shotgun hit volume");
        holder.layer = 2;
        holder.transform.SetParent(parent, false);
        return holder;
    }

    void Sphere(Transform joint, float radius)
    {
        var sphere = Holder(joint).AddComponent<SphereCollider>();
        sphere.isTrigger = true;
        sphere.radius = radius / Mathf.Abs(joint.lossyScale.x);
        volumes.Add(sphere);
    }

    void Segment(Transform from, Transform to, float radius)
    {
        var holder = Holder(from);
        Vector3 delta = to.position - from.position;
        holder.transform.position = from.position + delta * .5f;
        holder.transform.rotation = Quaternion.FromToRotation(Vector3.up, delta.normalized);
        var capsule = holder.AddComponent<CapsuleCollider>();
        float scale = Mathf.Abs(holder.transform.lossyScale.x);
        capsule.radius = radius / scale;
        capsule.height = (delta.magnitude + radius) / scale;
        capsule.isTrigger = true;
        volumes.Add(capsule);
    }

    public bool Trace(Ray ray, float distance, out RaycastHit hit)
    {
        hit = default;
        foreach (var volume in volumes)
        {
            if (!volume.Raycast(ray, out var contact, distance)) continue;
            hit = contact;
            distance = contact.distance;
        }
        return hit.collider != null;
    }
}
