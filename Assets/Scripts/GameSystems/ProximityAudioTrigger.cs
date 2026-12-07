using UnityEngine;

/// <summary>Plays a local phone, radio or prop loop while the player is nearby.</summary>
[RequireComponent(typeof(Collider), typeof(AudioSource))]
public sealed class ProximityAudioTrigger : MonoBehaviour
{
    [SerializeField] bool loopWhileInside = true;
    [SerializeField, Range(0f, 1f)] float quietVolume = .08f, closeVolume = .85f;
    [SerializeField, Min(0.1f)] float distanceForFullVolume = 4.5f;
    [SerializeField, Min(0.1f)] float loudnessCurve = 1.5f;
    [SerializeField] StorySequenceTrigger phoneCall;
    AudioSource source;
    Transform listener;

    void Awake() { source = GetComponent<AudioSource>(); source.loop = loopWhileInside; source.playOnAwake = false; }
    void Update()
    {
        if (phoneCall)
        {
            if (!listener && Camera.main) listener = Camera.main.transform;
            bool inRange = listener && Vector3.Distance(listener.position, transform.position) <= source.maxDistance;
            if (!phoneCall.CanAnswerPhone || !inRange)
            {
                if (source.isPlaying) source.Stop();
                return;
            }
            if (!source.isPlaying && source.clip) source.Play();
        }
        if (!source || !source.isPlaying || !listener) return;
        float distance = Vector3.Distance(transform.position, listener.position);
        float closeness = Mathf.Pow(1f - Mathf.Clamp01(distance / distanceForFullVolume), loudnessCurve);
        source.volume = Mathf.Lerp(quietVolume, closeVolume, closeness);
    }
    void OnTriggerEnter(Collider other) { if (!phoneCall && other.CompareTag("Player")) { listener = other.transform; if (source.clip) source.Play(); } }
    void OnTriggerExit(Collider other) { if (!phoneCall && other.CompareTag("Player")) { listener = null; if (loopWhileInside) source.Stop(); } }
    void OnValidate() { var col = GetComponent<Collider>(); if (col) col.isTrigger = true; }
}
