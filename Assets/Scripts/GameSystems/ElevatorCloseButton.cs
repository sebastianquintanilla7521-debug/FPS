using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class ElevatorCloseButton : MonoBehaviour, IGameInteractable
{
    ElevatorDoor elevator;

    void Awake() => elevator = GetComponentInParent<ElevatorDoor>();

    public string Prompt => "Close elevator doors";
    public bool CanInteract(GameInventory inventory) => elevator && elevator.CanClose(inventory);
    public void Interact(GameInventory inventory) => elevator.CloseFromCabin(inventory);
}
