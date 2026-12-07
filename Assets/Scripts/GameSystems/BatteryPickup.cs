using UnityEngine;
public class BatteryPickup : MonoBehaviour, IGameInteractable
{
    [SerializeField] float recharge = 35f;
    public string Prompt => "Collect battery";
    public bool CanInteract(GameInventory inventory) => inventory;
    public void Interact(GameInventory inventory) { var light = inventory.GetComponentInChildren<FlashlightSystem>(); if (light) light.Recharge(recharge); inventory.AddBattery(); GameAudioDirector.Play(GameAudioCue.ItemPickup, transform.position); Destroy(gameObject); }
}
