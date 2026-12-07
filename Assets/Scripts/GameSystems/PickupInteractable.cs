using UnityEngine;
public class PickupInteractable : MonoBehaviour, IGameInteractable
{
    public event System.Action Collected;
    public enum Kind { Key = 0, Screwdriver = 1, Battery = 2, ShotgunAmmo = 3, Shotgun = 4, Flashlight = 5, Pistol = 6 }
    [SerializeField] Kind kind; [SerializeField] string keyId="RoomKey";
    public string Prompt => kind==Kind.ShotgunAmmo?"Take shotgun magazine":kind==Kind.Shotgun?"Pick up shotgun":kind==Kind.Pistol?"Pick up pistol":kind==Kind.Flashlight?"Pick up flashlight":"Pick up " + kind;
    public bool CanInteract(GameInventory inventory) => inventory;
    public void Interact(GameInventory inventory) { if(!inventory)return; if(kind==Kind.Key)inventory.AddKey(keyId); if(kind==Kind.Screwdriver)inventory.AddScrewdriver(); if(kind==Kind.Battery){inventory.AddBattery();var light=inventory.GetComponentInChildren<FlashlightSystem>();if(light)light.Recharge(35f);} if(kind==Kind.Pistol){var weapon=inventory.GetComponent<WeaponSystem>();if(weapon)weapon.AcquirePistol();} if(kind==Kind.ShotgunAmmo){var weapon=inventory.GetComponent<WeaponSystem>();if(weapon)weapon.AddShotgunAmmo(8);} if(kind==Kind.Shotgun){var weapon=inventory.GetComponent<WeaponSystem>();if(weapon)weapon.AcquireShotgun();} if(kind==Kind.Flashlight){var light=inventory.GetComponentInChildren<FlashlightSystem>(true);if(light)light.Acquire();} GameAudioDirector.Play(GameAudioCue.ItemPickup,transform.position);var relay=GetComponent<ObjectiveRelay>();if(relay)relay.Fire(); Collected?.Invoke(); Destroy(gameObject); }
}
