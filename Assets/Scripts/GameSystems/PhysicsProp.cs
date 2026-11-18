using UnityEngine;

/// <summary>Inspector-friendly Rigidbody settings and impact response for movable props.</summary>
[RequireComponent(typeof(Rigidbody))]
public sealed class PhysicsProp : MonoBehaviour
{
    [SerializeField, Min(.01f)] float mass = 2f;
    [SerializeField, Min(0f)] float linearDamping = .15f;
    [SerializeField, Min(0f)] float angularDamping = .08f;
    [SerializeField] bool startKinematic;
    [SerializeField, Min(0f)] float soundImpactSpeed = 1.5f;
    Rigidbody body;
    void Awake() => ApplySettings();
    void OnValidate() { if (Application.isPlaying) ApplySettings(); }
    public void ApplySettings()
    {
        body = GetComponent<Rigidbody>();
        if (!body) return;
        body.mass = mass;
        body.linearDamping = linearDamping;
        body.angularDamping = angularDamping;
        body.isKinematic = startKinematic;
    }
    public void Push(Vector3 impulse)
    {
        if (!body) body = GetComponent<Rigidbody>();
        if (body && !body.isKinematic) body.AddForce(impulse, ForceMode.Impulse);
    }
    void OnCollisionEnter(Collision collision)
    {
        if (collision.relativeVelocity.magnitude >= soundImpactSpeed)
            GameAudioDirector.Play(GameAudioCue.DebrisBreak, collision.GetContact(0).point, .35f);
    }
}
