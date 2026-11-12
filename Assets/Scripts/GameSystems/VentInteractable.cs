using UnityEngine;
public class VentInteractable : MonoBehaviour, IGameInteractable
{
    [SerializeField] Transform cover; [SerializeField] float coverOpenAngle=95f; [SerializeField] float animationSpeed=7f;bool open; Collider[] ventColliders;Quaternion closedRotation,openRotation;
    void Awake(){ventColliders=GetComponentsInChildren<Collider>(true);if(cover){closedRotation=cover.localRotation;openRotation=closedRotation*Quaternion.Euler(coverOpenAngle,0,0);}}
    void Update(){if(cover)cover.localRotation=Quaternion.Slerp(cover.localRotation,open?openRotation:closedRotation,Time.deltaTime*animationSpeed);}
    public string Prompt => open ? "Close vent" : "Open vent";
    public bool CanInteract(GameInventory inventory) => inventory && inventory.HasScrewdriver;
    public void Interact(GameInventory inventory) { open=!open;if(ventColliders==null)ventColliders=GetComponentsInChildren<Collider>(true);foreach(var col in ventColliders)if(col)col.enabled=!open; }
}
