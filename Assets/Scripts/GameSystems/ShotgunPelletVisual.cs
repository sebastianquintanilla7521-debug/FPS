using System.Collections.Generic;
using UnityEngine;

/// <summary>Brief, non-interactive visual pellet and streak; shotgun damage remains hitscan.</summary>
public sealed class ShotgunPelletVisual : MonoBehaviour
{
    static readonly List<ShotgunPelletVisual> Active = new List<ShotgunPelletVisual>();
    static Material sharedMaterial;
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");

    LineRenderer trail;
    Vector3 destination;
    float speed;
    float trailLength;
    float diameter;
    float aliveFor;
    Color tint;

    public static void Spawn(Vector3 origin, Vector3 destination, float speed, float diameter, float trailLength, int maximumActive = 48)
    {
        EnsureMaterial();
        if (!sharedMaterial) return;

        for (int i = Active.Count - 1; i >= 0; i--)
            if (!Active[i]) Active.RemoveAt(i);
        while (Active.Count >= Mathf.Max(6, maximumActive))
        {
            var oldest = Active[0];
            Active.RemoveAt(0);
            if (oldest) Destroy(oldest.gameObject);
        }

        var pellet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        pellet.name = "Shotgun Pellet Visual";
        var collider = pellet.GetComponent<Collider>();
        if (collider) { collider.enabled = false; Destroy(collider); }
        pellet.transform.position = origin;
        pellet.transform.localScale = Vector3.one * diameter;
        var renderer = pellet.GetComponent<Renderer>();
        renderer.sharedMaterial = sharedMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        Color tint = Color.Lerp(new Color(1f, .74f, .35f), new Color(1f, .94f, .72f), Random.value * .65f);
        var block = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(block);
        if (sharedMaterial.HasProperty(BaseColorId)) block.SetColor(BaseColorId, tint);
        if (sharedMaterial.HasProperty(ColorId)) block.SetColor(ColorId, tint);
        renderer.SetPropertyBlock(block);

        var line = pellet.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.sharedMaterial = sharedMaterial;
        line.startWidth = diameter * .28f;
        line.endWidth = diameter * .08f;
        line.startColor = tint;
        line.endColor = new Color(tint.r, tint.g * .75f, tint.b * .42f, .22f);
        line.numCapVertices = 2;
        line.SetPosition(0, origin);
        line.SetPosition(1, origin);

        var visual = pellet.AddComponent<ShotgunPelletVisual>();
        visual.destination = destination;
        visual.speed = Mathf.Max(1f, speed);
        visual.trailLength = Mathf.Max(.01f, trailLength);
        visual.diameter = diameter;
        visual.tint = tint;
        visual.trail = line;
        Active.Add(visual);
    }

    internal static Material StreakMaterial { get { EnsureMaterial(); return sharedMaterial; } }

    static void EnsureMaterial()
    {
        if (sharedMaterial) return;
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default");
        if (!shader) return;
        sharedMaterial = new Material(shader) { name = "Shotgun Pellet Visual (Runtime)", hideFlags = HideFlags.HideAndDontSave };
        sharedMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        sharedMaterial.SetOverrideTag("RenderType", "Transparent");
        sharedMaterial.SetFloat("_Surface", 1f);
        sharedMaterial.SetFloat("_Blend", 0f);
        sharedMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        sharedMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        sharedMaterial.SetInt("_ZWrite", 0);
        sharedMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        if (sharedMaterial.HasProperty(BaseColorId)) sharedMaterial.SetColor(BaseColorId, Color.white);
        if (sharedMaterial.HasProperty(ColorId)) sharedMaterial.SetColor(ColorId, Color.white);
    }

    void Update()
    {
        aliveFor += Time.deltaTime;
        Vector3 previous = transform.position;
        transform.position = Vector3.MoveTowards(previous, destination, speed * Time.deltaTime);

        if (trail)
        {
            Vector3 travel = transform.position - previous;
            if (travel.sqrMagnitude < .000001f) travel = destination - transform.position;
            Vector3 direction = travel.sqrMagnitude > .000001f ? travel.normalized : Vector3.forward;
            Vector3 tail = transform.position - direction * trailLength;
            trail.SetPosition(0, transform.position);
            trail.SetPosition(1, tail);
            float fade = Mathf.Clamp01(1f - aliveFor * 5f);
            trail.startColor = new Color(tint.r, tint.g, tint.b, fade);
        }

        if ((transform.position - destination).sqrMagnitude < .0025f || aliveFor > .35f)
            Destroy(gameObject);
    }

    void OnDestroy() => Active.Remove(this);
}
