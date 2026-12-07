using UnityEngine;
public class DoorInteractable : MonoBehaviour, IGameInteractable, IBlockedGameInteractable
{
    [SerializeField] string requiredKeyId="RoomKey"; [SerializeField] Transform hinge; [SerializeField] float openAngle=95f; [SerializeField] float animationSpeed=5f;[SerializeField]bool locked=true; bool open,nightLocked; string nightLockResponse;Quaternion closedRotation,openRotation;
    void Awake(){if(hinge){closedRotation=hinge.localRotation;openRotation=closedRotation*Quaternion.Euler(0,openAngle,0);}}
    void Update(){if(hinge)hinge.localRotation=Quaternion.Slerp(hinge.localRotation,open?openRotation:closedRotation,Time.deltaTime*animationSpeed);}
    bool encounterLocked;
    public void SetEncounterLocked(bool value)
    {
        encounterLocked = value;
        if (value) open = false;
    }
    public string Prompt => nightLocked ? "Try the door" : locked ? "Unlock door" : open ? "Close door" : "Open door";
    public string BlockedPrompt => encounterLocked || nightLocked ? "Try the door" : "Door is locked";
    public bool CanInteract(GameInventory inventory) => !encounterLocked && !nightLocked && (!locked || (inventory && inventory.HasKey(requiredKeyId)));
    public void Interact(GameInventory inventory) { if(encounterLocked || nightLocked)return;if(locked){locked=false;GameAudioDirector.Play(GameAudioCue.KeyUnlock,transform.position);}open=!open;GameAudioDirector.Play(open?GameAudioCue.DoorOpen:GameAudioCue.DoorClose,transform.position);var relay=GetComponent<ObjectiveRelay>();if(open&&relay)relay.Fire(); }
    public void OnBlockedInteract(GameInventory inventory) { if (encounterLocked) { GameObjectiveSystem.Instance?.ShowSubtitle("The door is jammed.", 2f); return; } if (nightLocked && !string.IsNullOrWhiteSpace(nightLockResponse) && GameObjectiveSystem.Instance) GameObjectiveSystem.Instance.ShowSubtitle(nightLockResponse, 3f); }
    public void LockAndClose() { locked=true;open=false; }
    public void LockForNight(string response) { nightLocked=true;nightLockResponse=response;locked=true;open=false; }
    public void UnlockAfterNight() { nightLocked=false;locked=false;open=false; }
    public void Unlock() { locked=false; }
}
