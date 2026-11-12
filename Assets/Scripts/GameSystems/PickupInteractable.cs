using UnityEngine;
public class PickupInteractable : MonoBehaviour, IGameInteractable
{
    public enum Kind { Key, Screwdriver, Battery }
    [SerializeField] Kind kind; [SerializeField] string keyId="RoomKey";
    public string Prompt => "Pick up " + kind;
    public bool CanInteract(GameInventory inventory) => inventory;
    public void Interact(GameInventory inventory) { if(!inventory)return; if(kind==Kind.Key)inventory.AddKey(keyId); if(kind==Kind.Screwdriver)inventory.AddScrewdriver(); if(kind==Kind.Battery){inventory.AddBattery();var light=inventory.GetComponentInChildren<FlashlightSystem>();if(light)light.Recharge(35f);} Destroy(gameObject); }
}
