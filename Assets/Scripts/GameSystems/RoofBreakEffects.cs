using UnityEngine;

// Animation events in Peel Motel Roof mark the hand contact, timber breaks and falling rubble.
public sealed class RoofBreakEffects : MonoBehaviour
{
    public Transform tear;
    public Material dustMaterial, timberMaterial;
    public Mesh splinterMesh;
    public AudioClip strain, snap, fall, earthquake;
    ParticleSystem dust, splinters;
    Transform sounds;
    RooftopGiant encounter;

    void Awake()
    {
        encounter = GetComponent<RooftopGiant>();
        dust = MakeEmitter("Plaster dust", dustMaterial, false);
        splinters = MakeEmitter("Timber splinters", timberMaterial, true);
        sounds = new GameObject("Roof break sounds").transform;
        sounds.SetParent(transform, false);
    }

    ParticleSystem MakeEmitter(string label, Material material, bool solid)
    {
        var go = new GameObject(label);
        go.transform.SetParent(transform, false);
        go.transform.position = tear.position;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        main.maxParticles = solid ? 200 : 220;
        main.gravityModifier = solid ? 1f : -.025f;
        main.startSize3D = solid;
        main.startRotation3D = solid;
        var emission = ps.emission;
        emission.enabled = false;
        var shape = ps.shape;
        shape.enabled = false;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        if (solid)
        {
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = splinterMesh;
            var spin = ps.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            spin.x = new ParticleSystem.MinMaxCurve(-5f, 5f);
            spin.y = new ParticleSystem.MinMaxCurve(-3f, 3f);
            spin.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
            var collision = ps.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.collidesWith = Physics.DefaultRaycastLayers;
            collision.bounce = .2f;
            collision.dampen = .55f;
            collision.radiusScale = .25f;
        }
        else
        {
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = .45f;
            noise.frequency = .65f;
            noise.scrollSpeed = .24f;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, .38f, 1, 1.8f));
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.72f, .09f), new GradientAlphaKey(.4f, .48f), new GradientAlphaKey(0, 1) });
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            fade.color = gradient;
        }
        return ps;
    }

    public void RoofDropImpact()
    {
        if (!Application.isPlaying || !encounter || !encounter.IsClimbing) return;
        EmitBreak(2);
        EmitBreak(3);
    }

    public void ShedRoofDebris(int beat)
    {
        if (!Application.isPlaying || !encounter || !encounter.IsPeeling) return;
        EmitBreak(beat);
    }

    void EmitBreak(int beat)
    {
        float spread = beat == 0 ? .45f : 1.8f;
        Vector3 origin = tear.position + Vector3.down * .44f;
        int chips = beat == 0 ? 12 : beat == 2 ? 52 : 30;
        dust.Play();
        splinters.Play();
        for (int i = 0; i < chips; i++)
        {
            Vector2 offset = Random.insideUnitCircle * spread;
            Vector3 point = origin + new Vector3(offset.x + (beat > 1 ? 1.4f : 0f), 0, offset.y * 1.5f);
            var particle = new ParticleSystem.EmitParams();
            particle.position = point;
            particle.velocity = new Vector3(Random.Range(-2f, 2f), Random.Range(-2.8f, -.4f), Random.Range(-2f, 2f));
            particle.startSize3D = new Vector3(Random.Range(.025f, .11f), Random.Range(.03f, .14f), Random.Range(.14f, .62f));
            particle.rotation3D = Random.insideUnitSphere * 180f;
            particle.startLifetime = Random.Range(1.2f, 2.8f);
            splinters.Emit(particle, 1);

            var puff = new ParticleSystem.EmitParams();
            puff.position = point;
            puff.velocity = particle.velocity * .4f;
            puff.rotation = Random.Range(-180f, 180f);
            puff.startSize = Random.Range(.65f, 1.75f);
            puff.startLifetime = Random.Range(1.3f, 3.1f);
            puff.startColor = Color.Lerp(new Color(.34f,.30f,.26f,.5f), new Color(.71f,.66f,.56f,.72f), Random.value);
            dust.Emit(puff, 1);
        }
        if (encounter.IsPeeling && earthquake && beat != 0) return;
        var clip = encounter.IsPeeling && earthquake ? earthquake : beat == 0 ? strain : beat == 3 ? fall : snap;
        var voice = new GameObject("Timber break").AddComponent<AudioSource>();
        voice.transform.SetParent(sounds, false);
        voice.transform.position = origin;
        voice.spatialBlend = .78f;
        voice.minDistance = 5f;
        voice.maxDistance = 35f;
        voice.pitch = beat == 2 ? .83f : 1f;
        voice.PlayOneShot(clip, beat == 0 ? .7f : .9f);
        Destroy(voice.gameObject, clip.length / voice.pitch + .1f);
    }

    public void ClearEffects()
    {
        if (dust) dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (splinters) splinters.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (sounds) foreach (Transform voice in sounds) { voice.gameObject.SetActive(false); Destroy(voice.gameObject); }
    }
}
