using UnityEngine;

/// <summary>
/// Small RayFire-style placeholder: converts a mesh renderer's bounds into tossable
/// material-matched blocks when its health reaches zero. This is not mesh slicing.
/// </summary>
public sealed class GeneratedDestructible : MonoBehaviour
{
    [SerializeField, Min(1)] int hitPoints = 100;
    [SerializeField, Range(4, 64)] int fragmentCount = 18;
    [SerializeField, Min(0f)] float blastForce = 4f;
    [SerializeField, Min(0f)] float upwardBias = 1.2f;
    [SerializeField, Min(.1f)] float fragmentLifetime = 8f;
    [SerializeField] GameObject spawnOnBreak;
    [SerializeField] bool useSharedMaterial = true;
    int currentHealth;
    bool broken;
    public int CurrentHealth => currentHealth;
    void Awake() => currentHealth = hitPoints;

    public void Damage(int amount, Vector3 impactPoint)
    {
        if (broken || amount <= 0) return;
        currentHealth = Mathf.Max(0, currentHealth - amount);
        if (currentHealth == 0) Break(impactPoint);
    }

    public void Break(Vector3 impactPoint)
    {
        if (broken) return;
        broken = true;
        var renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) { Destroy(gameObject); return; }
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        Material material = useSharedMaterial ? renderers[0].sharedMaterial : null;
        int count = Mathf.Clamp(fragmentCount, 4, 64);
        for (int i = 0; i < count; i++)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = name + "_GeneratedFragment";
            piece.transform.position = new Vector3(
                Random.Range(bounds.min.x, bounds.max.x),
                Random.Range(bounds.min.y, bounds.max.y),
                Random.Range(bounds.min.z, bounds.max.z));
            piece.transform.rotation = Random.rotation;
            piece.transform.localScale = new Vector3(
                Mathf.Max(.06f, bounds.size.x / 4f * Random.Range(.55f, 1.15f)),
                Mathf.Max(.06f, bounds.size.y / 4f * Random.Range(.55f, 1.15f)),
                Mathf.Max(.06f, bounds.size.z / 4f * Random.Range(.55f, 1.15f)));
            if (material) piece.GetComponent<Renderer>().sharedMaterial = material;
            var body = piece.AddComponent<Rigidbody>();
            body.mass = Mathf.Max(.05f, bounds.size.magnitude / count);
            body.AddExplosionForce(blastForce, impactPoint, Mathf.Max(1f, bounds.extents.magnitude * 2f), upwardBias, ForceMode.Impulse);
            body.AddTorque(Random.insideUnitSphere * blastForce, ForceMode.Impulse);
            Destroy(piece, fragmentLifetime);
        }
        if (spawnOnBreak) Instantiate(spawnOnBreak, bounds.center, Quaternion.identity);
        GameAudioDirector.Play(GameAudioCue.DebrisBreak, bounds.center);
        Destroy(gameObject);
    }
}
