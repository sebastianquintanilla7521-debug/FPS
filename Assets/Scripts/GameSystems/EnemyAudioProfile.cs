using UnityEngine;
using UnityEngine.AI;

/// <summary>Local editable enemy movement loop and idle/attack/death sound slots.</summary>
[RequireComponent(typeof(AudioSource))]
public sealed class EnemyAudioProfile : MonoBehaviour
{
    [SerializeField] AudioClip movementLoop;
    [SerializeField] AudioClip[] idleClips;
    [SerializeField] AudioClip[] attackClips;
    [SerializeField] AudioClip deathClip;
    [SerializeField, Min(1f)] float idleIntervalMin = 5f;
    [SerializeField, Min(1f)] float idleIntervalMax = 11f;
    [SerializeField, Range(0f,1f)] float volume = .75f;
    AudioSource source;
    NavMeshAgent agent;
    bool moving;
    float nextIdleAt;

    void Awake()
    {
        source=GetComponent<AudioSource>();agent=GetComponent<NavMeshAgent>();
        source.playOnAwake=false;source.spatialBlend=1f;source.volume=volume;
        ScheduleIdle();
    }
    void Update()
    {
        bool shouldMove=agent&&agent.isActiveAndEnabled&&agent.velocity.sqrMagnitude>.04f;
        if(shouldMove!=moving)SetMoving(shouldMove);
        if(!moving&&Time.time>=nextIdleAt)
        {
            var clip=Pick(idleClips);
            if(clip)source.PlayOneShot(clip,volume);else GameAudioDirector.Play(GameAudioCue.EnemyIdle,transform.position);
            ScheduleIdle();
        }
    }
    public void SetMoving(bool value)
    {
        moving=value;
        if(value&&movementLoop)
        {
            source.Stop();source.clip=movementLoop;source.loop=true;source.Play();
        }
        else
        {
            if(source.loop)source.Stop();source.loop=false;source.clip=null;
            if(value)GameAudioDirector.Play(GameAudioCue.EnemyMove,transform.position);
        }
    }
    public void PlayAttack()
    {
        var clip=Pick(attackClips);if(clip)source.PlayOneShot(clip,volume);else GameAudioDirector.Play(GameAudioCue.EnemyAttack,transform.position);
    }
    public void PlayDeath()
    {
        SetMoving(false);if(deathClip)source.PlayOneShot(deathClip,volume);else GameAudioDirector.Play(GameAudioCue.EnemyDeath,transform.position);
    }
    AudioClip Pick(AudioClip[] clips)=>clips==null||clips.Length==0?null:clips[Random.Range(0,clips.Length)];
    void ScheduleIdle()=>nextIdleAt=Time.time+Random.Range(Mathf.Max(1f,idleIntervalMin),Mathf.Max(idleIntervalMin,idleIntervalMax));
}
