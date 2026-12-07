using UnityEngine;
public class PickupInteractable : MonoBehaviour, IGameInteractable
{
    public event System.Action Collected;
    public enum Kind { Key = 0, Screwdriver = 1, Battery = 2, ShotgunAmmo = 3, Shotgun = 4, Flashlight = 5 }
    [SerializeField] Kind kind; [SerializeField] string keyId="RoomKey";
    public string Prompt => kind switch
    {
        Kind.ShotgunAmmo => "Take shotgun magazine",
        Kind.Shotgun => "Pick up shotgun",
        Kind.Flashlight => "Pick up flashlight",
        _ => "Pick up " + kind
    };
    bool collected;
    public bool CanInteract(GameInventory inventory) => inventory && !collected;
    void OnTriggerEnter(Collider other)
    {
        if (kind != Kind.Battery && kind != Kind.ShotgunAmmo) return;
        var inventory = other.GetComponentInParent<GameInventory>();
        if (inventory && inventory.CompareTag("Player")) Interact(inventory);
    }
    public void Interact(GameInventory inventory)
    {
        if (!CanInteract(inventory)) return;
        collected = true;
        switch (kind)
        {
            case Kind.Key:
                inventory.AddKey(keyId);
                break;
            case Kind.Screwdriver:
                inventory.AddScrewdriver();
                break;
            case Kind.Battery:
                inventory.AddBattery();
                inventory.GetComponentInChildren<FlashlightSystem>()?.Recharge(35f);
                break;
            case Kind.Flashlight:
                inventory.GetComponentInChildren<FlashlightSystem>(true)?.Acquire();
                break;
            case Kind.ShotgunAmmo:
                inventory.GetComponent<WeaponSystem>()?.AddShotgunAmmo(8);
                break;
            case Kind.Shotgun:
                inventory.GetComponent<WeaponSystem>()?.AcquireShotgun();
                break;
        }
        GameAudioDirector.Play(GameAudioCue.ItemPickup, transform.position);
        GetComponent<ObjectiveRelay>()?.Fire();
        Collected?.Invoke();
        Destroy(gameObject);
    }
}
