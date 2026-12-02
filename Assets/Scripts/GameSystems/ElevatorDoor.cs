using UnityEngine;

public class ElevatorDoor : MonoBehaviour, IGameInteractable
{
    [SerializeField] Transform leftDoor;
    [SerializeField] Transform rightDoor;
    [SerializeField] BoxCollider doorwayBarrier;
    [SerializeField, Tooltip("Place this empty at floor level. Its blue axis sets the player's arrival direction.")]
    Transform teleportDestination;
    [SerializeField, Min(0.01f)] float slideDuration = 0.55f;
    [SerializeField, Min(0f)] float teleportDelay = 2f;

    enum State { Ready, Opening, Open, Closing, Waiting, Used }
    State state;
    SimpleFpsMotor passenger;
    Vector3 leftClosed;
    Vector3 rightClosed;
    float openAmount;
    float remainingDelay;

    public string Prompt => "Open elevator doors";

    void Awake()
    {
        leftClosed = leftDoor.localPosition;
        rightClosed = rightDoor.localPosition;
    }

    public bool CanInteract(GameInventory inventory)
    {
        return state == State.Ready && inventory && teleportDestination
            && inventory.GetComponentInParent<SimpleFpsMotor>();
    }

    public void Interact(GameInventory inventory)
    {
        if (!CanInteract(inventory)) return;
        passenger = inventory.GetComponentInParent<SimpleFpsMotor>();
        state = State.Opening;
    }

    void LateUpdate()
    {
        switch (state)
        {
            case State.Opening:
                if (SlideTo(1f)) state = State.Open;
                break;
            case State.Open:
                if (!passenger)
                {
                    state = State.Closing;
                    break;
                }
                break;
            case State.Closing:
                if (SlideTo(0f))
                {
                    remainingDelay = teleportDelay;
                    state = passenger ? State.Waiting : State.Ready;
                }
                break;
            case State.Waiting:
                remainingDelay -= Time.deltaTime;
                if (remainingDelay <= 0f)
                {
                    if (passenger && teleportDestination)
                    {
                        Quaternion facing = Quaternion.Euler(0f, teleportDestination.eulerAngles.y, 0f);
                        passenger.Teleport(teleportDestination.position, facing);
                        state = State.Used;
                    }
                    else
                    {
                        doorwayBarrier.enabled = false;
                        state = State.Ready;
                    }
                }
                break;
        }
    }

    public bool CanClose(GameInventory inventory)
    {
        if (state != State.Open || !passenger || !inventory ||
            inventory.GetComponentInParent<SimpleFpsMotor>() != passenger) return false;

        Vector3 feet = transform.InverseTransformPoint(passenger.transform.position);
        return Mathf.Abs(feet.x) <= 1.2f && feet.z >= .8f && feet.z <= 3f
            && feet.y >= -.25f && feet.y <= 2.5f;
    }

    public void CloseFromCabin(GameInventory inventory)
    {
        if (!CanClose(inventory)) return;
        doorwayBarrier.enabled = true;
        state = State.Closing;
    }

    bool SlideTo(float target)
    {
        openAmount = Mathf.MoveTowards(openAmount, target, Time.deltaTime / Mathf.Max(0.01f, slideDuration));
        float travel = Mathf.SmoothStep(0f, 1.3f, openAmount);
        leftDoor.localPosition = leftClosed + Vector3.left * travel;
        rightDoor.localPosition = rightClosed + Vector3.right * travel;
        return openAmount == target;
    }
}
