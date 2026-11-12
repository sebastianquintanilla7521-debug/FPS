using UnityEngine;
public class DoorInteractable : MonoBehaviour, IGameInteractable
{
    [SerializeField] string requiredKeyId="RoomKey"; [SerializeField] Transform hinge; [SerializeField] float openAngle=95f; [SerializeField] float animationSpeed=5f;[SerializeField]bool locked=true; bool open;Quaternion closedRotation,openRotation;
    void Awake(){if(hinge){closedRotation=hinge.localRotation;openRotation=closedRotation*Quaternion.Euler(0,openAngle,0);}}
    void Update(){if(hinge)hinge.localRotation=Quaternion.Slerp(hinge.localRotation,open?openRotation:closedRotation,Time.deltaTime*animationSpeed);}
    public string Prompt => locked ? "Unlock door" : open ? "Close door" : "Open door";
    public bool CanInteract(GameInventory inventory) => !locked || (inventory && inventory.HasKey(requiredKeyId));
    public void Interact(GameInventory inventory) { if(locked)locked=false; open=!open; }
}
