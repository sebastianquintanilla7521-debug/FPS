using UnityEngine;
using UnityEngine.UI;

public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] Camera viewCamera;
    [SerializeField] GameInventory inventory;
    [SerializeField] float distance = 3f;
    [SerializeField] Text promptText;
    IGameInteractable focused;
    readonly RaycastHit[] interactionHits = new RaycastHit[32];
    void Update()
    {
        if (!viewCamera) viewCamera = Camera.main;
        if (!inventory) inventory = GetComponentInParent<GameInventory>();
        focused = null;
        if (Time.timeScale == 0 || GameHUDVisibility.RoofShotActive) { if (promptText) promptText.enabled = false; return; }
        if (viewCamera)
        {
            int hitCount = Physics.RaycastNonAlloc(viewCamera.transform.position, viewCamera.transform.forward, interactionHits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < hitCount; i++)
            {
                var candidate = interactionHits[i].collider.GetComponentInParent<IGameInteractable>();
                if (candidate is Behaviour behaviour && !behaviour.isActiveAndEnabled) continue;
                if (candidate == null || interactionHits[i].distance >= nearest) continue;
                focused = candidate;
                nearest = interactionHits[i].distance;
            }
        }
        if (promptText)
        {
            promptText.enabled = GameHUDVisibility.Visible;
            if (!GameHUDVisibility.Visible || focused == null) promptText.text = "";
            else if (!focused.CanInteract(inventory) && focused is IBlockedGameInteractable blocked) promptText.text = $"[{GameBindings.InteractLabel}] {blocked.BlockedPrompt}";
            else if (!focused.CanInteract(inventory)) promptText.text = "";
            else promptText.text = $"[{GameBindings.InteractLabel}] {focused.Prompt}";
        }
        if (focused != null && GameBindings.Pressed(GameBindings.Interact))
        {
            if (focused.CanInteract(inventory)) focused.Interact(inventory);
            else if (focused is IBlockedGameInteractable blocked) blocked.OnBlockedInteract(inventory);
        }
    }
}
