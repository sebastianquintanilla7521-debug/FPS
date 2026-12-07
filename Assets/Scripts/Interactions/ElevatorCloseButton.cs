using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class ElevatorCloseButton : MonoBehaviour, IGameInteractable
{
    ElevatorDoor elevator;

    void Awake() => elevator = GetComponentInParent<ElevatorDoor>();

    public string Prompt => elevator && elevator.AcceptsCall ? "Call elevator" : "Close elevator doors";
    public bool CanInteract(GameInventory inventory) => elevator && (elevator.CanInteract(inventory) || elevator.CanClose(inventory));
    public void Interact(GameInventory inventory) { if (elevator.CanInteract(inventory)) elevator.Interact(inventory); else elevator.CloseFromCabin(inventory); }
}
