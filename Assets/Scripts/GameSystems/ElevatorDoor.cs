using System.Collections.Generic;
using UnityEngine;

public class ElevatorDoor : MonoBehaviour, IGameInteractable
{
    [SerializeField] Transform cabin, leftDoor, rightDoor;
    [SerializeField] BoxCollider doorwayBarrier;
    [Tooltip("Place this empty at the next floor's doorway sill. Its blue axis points into the cabin.")]
    [SerializeField] Transform teleportDestination;
    [SerializeField, Min(.01f)] float slideDuration = .55f;
    [SerializeField, Min(.1f)] float teleportDelay = 2f;
    [SerializeField, Min(0f)] float boardingDelay = 1.25f;
    [SerializeField] AudioClip ding, doorOpen, doorClose, motorLoop;

    enum State { Ready, Opening, Boarding, Closing, Moving, Arriving, Done }
    State state;
    SimpleFpsMotor passenger;
    readonly List<RotaryStalker> spiders = new List<RotaryStalker>();
    AudioSource effects, motor;
    Vector3 leftClosed, rightClosed, departure, destination;
    Quaternion initialRotation, destinationRotation;
    float openAmount, timer;

    public bool AcceptsCall => state == State.Ready;
    public string Prompt => "Open elevator doors";

    void Awake()
    {
        leftClosed = leftDoor.localPosition;
        rightClosed = rightDoor.localPosition;
        effects = MakeSource();
        motor = MakeSource();
        motor.loop = true;
        motor.clip = motorLoop;
    }

    AudioSource MakeSource()
    {
        var source = cabin.gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = .85f;
        source.minDistance = 2f;
        source.maxDistance = 18f;
        return source;
    }

    public bool CanInteract(GameInventory inventory) => state == State.Ready && inventory && teleportDestination
        && inventory.GetComponentInParent<SimpleFpsMotor>();

    public void Interact(GameInventory inventory)
    {
        if (!CanInteract(inventory)) return;
        passenger = inventory.GetComponentInParent<SimpleFpsMotor>();
        Open(State.Opening);
    }

    void Open(State next)
    {
        state = next;
        doorwayBarrier.enabled = false;
        if (ding) effects.PlayOneShot(ding, .7f);
        if (doorOpen) effects.PlayOneShot(doorOpen);
    }

    bool Inside(Transform rider, float depth)
    {
        Vector3 p = cabin.InverseTransformPoint(rider.position);
        return Mathf.Abs(p.x) <= 1.24f && p.z >= depth && p.z <= 3.05f && p.y >= -.25f && p.y < 2.6f;
    }

    void LateUpdate()
    {
        if (Time.deltaTime <= 0f) return;
        switch (state)
        {
            case State.Opening:
                if (SlideTo(1f)) { state = State.Boarding; timer = 0f; }
                break;
            case State.Boarding:
                if (passenger && Inside(passenger.transform, .65f))
                {
                    timer += Time.deltaTime;
                    if (timer >= boardingDelay) Close();
                }
                else timer = 0f;
                break;
            case State.Closing:
                if (!passenger || !Inside(passenger.transform, .25f)) { Open(State.Opening); break; }
                if (SlideTo(0f)) Depart();
                break;
            case State.Moving:
                timer += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, timer / Mathf.Max(.1f, teleportDelay));
                MoveCar(t);
                if (t >= 1f) Arrive();
                break;
            case State.Arriving:
                if (SlideTo(1f)) state = State.Done;
                break;
        }
    }

    void Close()
    {
        state = State.Closing;
        if (doorClose) effects.PlayOneShot(doorClose);
    }

    public bool CanClose(GameInventory inventory) => state == State.Boarding && passenger && inventory
        && inventory.GetComponentInParent<SimpleFpsMotor>() == passenger && Inside(passenger.transform, .65f);

    public void CloseFromCabin(GameInventory inventory) { if (CanClose(inventory)) Close(); }

    void Depart()
    {
        doorwayBarrier.enabled = true;
        // Closed landing doors stay at the hallway after the car departs.
        Instantiate(leftDoor.gameObject, leftDoor.position, leftDoor.rotation, transform);
        Instantiate(rightDoor.gameObject, rightDoor.position, rightDoor.rotation, transform);
        departure = cabin.position;
        initialRotation = cabin.rotation;
        destination = teleportDestination.position;
        destinationRotation = Quaternion.Euler(0f, teleportDestination.eulerAngles.y, 0f);
        foreach (var spider in FindObjectsByType<RotaryStalker>(FindObjectsSortMode.None))
        {
            if (!spider.isActiveAndEnabled || !Inside(spider.transform, .05f)) continue;
            spiders.Add(spider);
            spider.RidingElevator = true;
        }
        passenger.RidingElevator = true;
        if (motorLoop) motor.Play();
        timer = 0f;
        state = State.Moving;
    }

    void MoveCar(float t)
    {
        Vector3 previous = cabin.position;
        Quaternion oldRotation = cabin.rotation;
        cabin.SetPositionAndRotation(Vector3.Lerp(departure, destination, t),
            Quaternion.Slerp(initialRotation, destinationRotation, t));
        Quaternion turn = cabin.rotation * Quaternion.Inverse(oldRotation);
        if (passenger) Carry(passenger.transform, previous, turn);
        foreach (var spider in spiders) if (spider) Carry(spider.transform, previous, turn);
    }

    void Carry(Transform rider, Vector3 previous, Quaternion turn)
    {
        rider.SetPositionAndRotation(cabin.position + turn * (rider.position - previous), turn * rider.rotation);
    }

    void Arrive()
    {
        motor.Stop();
        Physics.SyncTransforms();
        if (passenger) passenger.RidingElevator = false;
        foreach (var spider in spiders) if (spider) spider.RidingElevator = false;
        spiders.Clear();
        Open(State.Arriving);
    }

    void OnDisable()
    {
        if (state == State.Moving) { MoveCar(1f); Arrive(); }
    }

    bool SlideTo(float target)
    {
        openAmount = Mathf.MoveTowards(openAmount, target, Time.deltaTime / Mathf.Max(.01f, slideDuration));
        float travel = Mathf.SmoothStep(0f, 1.3f, openAmount);
        leftDoor.localPosition = leftClosed + Vector3.left * travel;
        rightDoor.localPosition = rightClosed + Vector3.right * travel;
        return openAmount == target;
    }
}
