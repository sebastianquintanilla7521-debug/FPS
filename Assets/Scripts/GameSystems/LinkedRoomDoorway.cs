using System.Collections.Generic;
using System.Collections;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public enum PortalSide { A, B }

/// <summary>Pair two doorway prefabs through Linked Doorway in the Inspector for a walk-through room portal.</summary>
public class LinkedRoomDoorway : MonoBehaviour, IGameInteractable, IBlockedGameInteractable
{
    static readonly Dictionary<Transform,float> TeleportCooldown=new Dictionary<Transform,float>();
    readonly Dictionary<Transform,PortalSide> triggerEntrySides=new Dictionary<Transform,PortalSide>();
    [Header("Link")]
    [SerializeField] LinkedRoomDoorway linkedDoorway;
    [SerializeField] Transform arrivalAnchor;
    [SerializeField] bool landAtArrivalAnchor;
    [SerializeField] bool alignToArrivalRotation;
    [SerializeField] bool projectLinkedRoom=true;
    [SerializeField, Tooltip("Optional objective ID that must be complete before this doorway can show or teleport to its linked room.")] string requiredObjectiveForPortal;
    [Header("Portal View: Source Side → Destination Side (A = local +Z, B = local -Z)")]
    [SerializeField, Tooltip("Which face of THIS doorway the preview camera represents. A is the local +Z/front face; B is the local -Z/back face.")] PortalSide previewSourceSide = PortalSide.A;
    [SerializeField, Tooltip("Which face of the LINKED doorway the preview camera appears on. Usually choose the face the player will arrive on.")] PortalSide previewDestinationSide = PortalSide.B;
    [SerializeField, Tooltip("Hide the portal image when viewed from the back of this doorway. This makes each linked doorway show its image only from its configured source side.")] bool onlyShowPreviewFromConfiguredSide = true;
    [Header("Player Travel: Entry Side → Arrival Side")]
    [SerializeField, Tooltip("The player must approach/cross this doorway from this face. A is local +Z; B is local -Z.")] PortalSide teleportEntrySide = PortalSide.A;
    [SerializeField, Tooltip("The face of the linked doorway where the player arrives. Set this independently from the preview if desired.")] PortalSide teleportDestinationSide = PortalSide.B;
    [SerializeField] RoomPreviewSurface previewSurface;
    [Header("Lock")]
    [SerializeField] bool requiresKey;
    [SerializeField] string requiredKeyId="RoomKey";
    [Header("Door motion")]
    [SerializeField] Transform hinge;
    [SerializeField] float openAngle=100f;
    [SerializeField] float animationSpeed=5f;
    [SerializeField] Renderer previewRenderer;
    [SerializeField] bool startOpen;
    [SerializeField, Range(.1f,1f)] float openFractionBeforeTeleport=.75f;
    [Header("Optional Forced Transition")]
    [SerializeField, Tooltip("When opened, smoothly move the player into this doorway and let the linked portal carry them through.")] bool pushPlayerThroughOnOpen;
    [SerializeField, Min(.1f)] float forcedPushDistance=3f;
    [SerializeField, Min(.1f)] float forcedPushDuration=.85f;
    [SerializeField, Tooltip("After a successful forced transition, close and lock both ends so the player cannot go back through.")] bool lockLinkedPairAfterPush;
    [SerializeField, TextArea] string forcedTransitionLockResponse="The door locked behind me.";
    bool unlocked,open,nightLocked;
    bool forcedPushActive,forcedPushTeleported;
    Coroutine forcedPushRoutine;
    string nightLockResponse;
    Quaternion closedRotation,openRotation;

    public LinkedRoomDoorway LinkedDoorway { get=>linkedDoorway;set=>linkedDoorway=value; }
    public Transform PreviewAnchor=>arrivalAnchor?arrivalAnchor:transform;
    public string Prompt=>nightLocked?"Try the door":requiresKey&&!unlocked?"Unlock doorway":open?"Close doorway":"Open doorway";
    public string BlockedPrompt=>nightLocked?"Try the door":"Door is locked";
    public bool CanInteract(GameInventory bag)=>!nightLocked&&(!requiresKey||unlocked||(bag&&bag.HasKey(requiredKeyId)));

    void Awake(){unlocked=!requiresKey;if(!hinge)hinge=transform.Find("Hinge");if(!previewSurface)previewSurface=GetComponent<RoomPreviewSurface>();if(!previewRenderer){var screen=transform.Find("PreviewScreen")??transform.Find("Hinge/Door/PreviewScreen");if(screen)previewRenderer=screen.GetComponent<Renderer>();}if(hinge){closedRotation=hinge.localRotation;openRotation=closedRotation*Quaternion.Euler(0,openAngle,0);}open=startOpen;RefreshLink();}
    void OnValidate(){if(!previewSurface)previewSurface=GetComponent<RoomPreviewSurface>();}
    void LateUpdate(){if(hinge)hinge.localRotation=Quaternion.Slerp(hinge.localRotation,open?openRotation:closedRotation,Time.deltaTime*animationSpeed);bool portalVisible=open&&projectLinkedRoom&&linkedDoorway&&PortalAllowed()&&(!onlyShowPreviewFromConfiguredSide||ViewerOnConfiguredSide());if(previewRenderer)previewRenderer.enabled=portalVisible;RefreshLink();}
    bool ViewerOnConfiguredSide()
    {
        var viewer=previewSurface?previewSurface.PlayerCamera:Camera.main;
        if(!viewer)return true;
        var configuredNormal=FaceRotation(transform,previewSourceSide)*Vector3.forward;
        return Vector3.Dot(viewer.transform.position-transform.position,configuredNormal)>.01f;
    }
    void RefreshLink()
    {
        if(!previewSurface)return;
        if(open&&projectLinkedRoom&&linkedDoorway&&PortalAllowed())
            previewSurface.SetPortalMapping(transform,linkedDoorway.transform,FaceRotation(transform,previewSourceSide),FaceRotation(linkedDoorway.transform,OppositeSide(previewDestinationSide)));
        else previewSurface.SetPortalMapping(transform,null,transform.rotation,transform.rotation);
    }
#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        var a = transform.position + Vector3.up * 1.1f + transform.forward * .45f;
        var b = transform.position + Vector3.up * 1.1f - transform.forward * .45f;
        Handles.color = new Color(.25f, .85f, 1f, 1f);
        Handles.Label(a + transform.forward * .35f, "A  (+Z)");
        Handles.ArrowHandleCap(0, a, transform.rotation, .45f, EventType.Repaint);
        Handles.color = new Color(1f, .65f, .25f, 1f);
        Handles.Label(b - transform.forward * .35f, "B  (-Z)");
        Handles.ArrowHandleCap(0, b, transform.rotation * Quaternion.Euler(0f, 180f, 0f), .45f, EventType.Repaint);
    }
#endif
    static Quaternion FaceRotation(Transform doorway,PortalSide side)=>doorway.rotation*(side==PortalSide.B?Quaternion.Euler(0f,180f,0f):Quaternion.identity);
    static PortalSide OppositeSide(PortalSide side)=>side==PortalSide.A?PortalSide.B:PortalSide.A;
    bool PortalAllowed()=>string.IsNullOrEmpty(requiredObjectiveForPortal)||ObjectiveComplete(requiredObjectiveForPortal);
    static bool ObjectiveComplete(string id){var system=GameObjectiveSystem.Instance;if(!system)return false;foreach(var objective in system.Objectives)if(objective!=null&&objective.id==id)return objective.complete;return false;}
    public void Interact(GameInventory bag)
    {
        if(requiresKey&&!unlocked)unlocked=true;
        open=!open;
        GameAudioDirector.Play(open ? GameAudioCue.DoorOpen : GameAudioCue.DoorClose, transform.position);
        if(open&&pushPlayerThroughOnOpen&&PortalAllowed()&&linkedDoorway&&forcedPushRoutine==null)forcedPushRoutine=StartCoroutine(ForcePlayerThrough());
    }
    public void OnBlockedInteract(GameInventory bag){if(nightLocked&&!string.IsNullOrWhiteSpace(nightLockResponse)&&GameObjectiveSystem.Instance)GameObjectiveSystem.Instance.ShowSubtitle(nightLockResponse,3f);}
    public void LockForNight(string response){nightLocked=true;nightLockResponse=response;open=false;}
    public void UnlockAfterNight(){nightLocked=false;unlocked=true;open=false;}
    IEnumerator ForcePlayerThrough()
    {
        float wait=0f;
        while(open&&hinge&&Quaternion.Angle(closedRotation,hinge.localRotation)<Quaternion.Angle(closedRotation,openRotation)*openFractionBeforeTeleport&&wait<3f)
        { wait+=Time.deltaTime;yield return null; }
        if(!open){forcedPushRoutine=null;yield break;}

        var camera=previewSurface?previewSurface.PlayerCamera:Camera.main;
        var player=camera?camera.transform.root:(GameObject.FindGameObjectWithTag("Player")?.transform);
        if(!player){forcedPushRoutine=null;yield break;}
        var motor=player.GetComponent<SimpleFpsMotor>();
        var controller=player.GetComponent<CharacterController>();
        bool motorWasEnabled=motor&&motor.enabled;
        if(motor)motor.enabled=false;

        var entrySide=GetSide(player.position);
        var pushDirection=Vector3.ProjectOnPlane(-(FaceRotation(transform,entrySide)*Vector3.forward),Vector3.up).normalized;
        if(pushDirection.sqrMagnitude<.01f)pushDirection=Vector3.ProjectOnPlane(-transform.forward,Vector3.up).normalized;
        forcedPushActive=true;
        forcedPushTeleported=false;
        float elapsed=0f;
        while(open&&!forcedPushTeleported&&elapsed<forcedPushDuration)
        {
            float stepTime=Mathf.Min(Time.deltaTime,forcedPushDuration-elapsed);
            Vector3 step=pushDirection*(forcedPushDistance/forcedPushDuration)*stepTime;
            if(controller)controller.Move(step);else player.position+=step;
            elapsed+=stepTime;
            yield return null;
        }
        forcedPushActive=false;
        if(motor)motor.enabled=motorWasEnabled;

        if(forcedPushTeleported&&lockLinkedPairAfterPush)
        {
            LockForNight(forcedTransitionLockResponse);
            if(linkedDoorway)linkedDoorway.LockForNight(forcedTransitionLockResponse);
        }
        forcedPushRoutine=null;
    }
    void OnTriggerEnter(Collider other)
    {
        if(other.CompareTag("Player"))triggerEntrySides[other.transform]=GetSide(other.transform.position);
        TryTeleport(other);
    }
    void OnTriggerStay(Collider other)
    {
        if(other.CompareTag("Player")&&!triggerEntrySides.ContainsKey(other.transform))triggerEntrySides[other.transform]=GetSide(other.transform.position);
        TryTeleport(other);
    }
    void OnTriggerExit(Collider other){if(other.CompareTag("Player"))triggerEntrySides.Remove(other.transform);}
    PortalSide GetSide(Vector3 worldPosition)=>transform.InverseTransformPoint(worldPosition).z>=0f?PortalSide.A:PortalSide.B;
    void TryTeleport(Collider other)
    {
        if(!open||!PortalAllowed()||!linkedDoorway||!other.CompareTag("Player"))return;
        if(hinge&&Quaternion.Angle(closedRotation,hinge.localRotation)<Quaternion.Angle(closedRotation,openRotation)*openFractionBeforeTeleport)return;
        if(!triggerEntrySides.TryGetValue(other.transform,out var enteredSide))
        { enteredSide=GetSide(other.transform.position);triggerEntrySides[other.transform]=enteredSide; }
        if(enteredSide!=teleportEntrySide&&!forcedPushActive)return;
        if(TeleportCooldown.TryGetValue(other.transform,out var until)&&Time.time<until)return;TeleportCooldown[other.transform]=Time.time+.8f;
        var flip=Quaternion.Euler(0,180,0);
        var sourceFrame=FaceRotation(transform,forcedPushActive?enteredSide:teleportEntrySide);
        var destinationFrame=FaceRotation(linkedDoorway.transform,OppositeSide(teleportDestinationSide));
        var mapping=destinationFrame*flip*Quaternion.Inverse(sourceFrame);
        var mappedRotation=mapping*other.transform.rotation;
        Vector3 mappedPosition=linkedDoorway.transform.position+mapping*(other.transform.position-transform.position);
        if(linkedDoorway.landAtArrivalAnchor&&linkedDoorway.arrivalAnchor)mappedPosition=linkedDoorway.arrivalAnchor.position;
        if(linkedDoorway.alignToArrivalRotation&&linkedDoorway.arrivalAnchor)mappedRotation=linkedDoorway.arrivalAnchor.rotation;
        var motor=other.GetComponent<SimpleFpsMotor>();if(motor)motor.Teleport(mappedPosition,mappedRotation);else other.transform.SetPositionAndRotation(mappedPosition,mappedRotation);
        if(forcedPushActive)forcedPushTeleported=true;
    }
}
