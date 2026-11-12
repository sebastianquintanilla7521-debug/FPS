using UnityEngine;
using UnityEngine.UI;

public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] Camera viewCamera;
    [SerializeField] GameInventory inventory;
    [SerializeField] float distance = 3f;
    [SerializeField] Text promptText;
    IGameInteractable focused;
    void Update()
    {
        if (!viewCamera) viewCamera = Camera.main;
        if (!inventory) inventory = GetComponentInParent<GameInventory>();
        focused = null;
        if (viewCamera && Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward, out var hit, distance)) focused = hit.collider.GetComponentInParent<IGameInteractable>();
        if (promptText) promptText.text = focused != null ? $"[{GameBindings.InteractLabel}] {focused.Prompt}" : "";
        if (focused != null && GameBindings.Pressed(GameBindings.Interact) && focused.CanInteract(inventory)) focused.Interact(inventory);
    }
}
