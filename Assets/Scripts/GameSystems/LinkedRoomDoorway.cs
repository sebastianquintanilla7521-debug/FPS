using System.Collections.Generic;
using UnityEngine;

/// <summary>Pair two doorway prefabs through Linked Doorway in the Inspector for a walk-through room portal.</summary>
public class LinkedRoomDoorway : MonoBehaviour, IGameInteractable
{
    static readonly Dictionary<Transform,float> TeleportCooldown=new Dictionary<Transform,float>();
    [Header("Link")]
    [SerializeField] LinkedRoomDoorway linkedDoorway;
    [SerializeField] Transform arrivalAnchor;
    [SerializeField] bool landAtArrivalAnchor;
    [SerializeField] bool alignToArrivalRotation;
    [SerializeField] bool projectLinkedRoom=true;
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
    bool unlocked,open;
    Quaternion closedRotation,openRotation;

    public LinkedRoomDoorway LinkedDoorway { get=>linkedDoorway;set=>linkedDoorway=value; }
    public Transform PreviewAnchor=>arrivalAnchor?arrivalAnchor:transform;
    public string Prompt=>requiresKey&&!unlocked?"Unlock doorway":open?"Close doorway":"Open doorway";
    public bool CanInteract(GameInventory bag)=>!requiresKey||unlocked||(bag&&bag.HasKey(requiredKeyId));

    void Awake(){unlocked=!requiresKey;if(!hinge)hinge=transform.Find("Hinge");if(!previewSurface)previewSurface=GetComponent<RoomPreviewSurface>();if(!previewRenderer){var screen=transform.Find("Hinge/Door/PreviewScreen");if(screen)previewRenderer=screen.GetComponent<Renderer>();}if(hinge){closedRotation=hinge.localRotation;openRotation=closedRotation*Quaternion.Euler(0,openAngle,0);}open=startOpen;RefreshLink();}
    void OnValidate(){if(!previewSurface)previewSurface=GetComponent<RoomPreviewSurface>();}
    void LateUpdate(){if(hinge)hinge.localRotation=Quaternion.Slerp(hinge.localRotation,open?openRotation:closedRotation,Time.deltaTime*animationSpeed);if(previewRenderer)previewRenderer.enabled=!open&&projectLinkedRoom&&linkedDoorway;RefreshLink();}
    void RefreshLink(){if(previewSurface)previewSurface.SetPortalMapping(transform,projectLinkedRoom&&linkedDoorway?linkedDoorway.PreviewAnchor:null);}
    public void Interact(GameInventory bag){if(requiresKey&&!unlocked)unlocked=true;open=!open;}
    void OnTriggerEnter(Collider other)
    {
        if(!open||!linkedDoorway||!other.CompareTag("Player"))return;
        if(TeleportCooldown.TryGetValue(other.transform,out var until)&&Time.time<until)return;TeleportCooldown[other.transform]=Time.time+.8f;
        var flip=Quaternion.Euler(0,180,0);var mappedRotation=linkedDoorway.transform.rotation*flip*Quaternion.Inverse(transform.rotation)*other.transform.rotation;
        Vector3 mappedPosition=linkedDoorway.transform.TransformPoint(flip*transform.InverseTransformPoint(other.transform.position));
        if(linkedDoorway.landAtArrivalAnchor&&linkedDoorway.arrivalAnchor)mappedPosition=linkedDoorway.arrivalAnchor.position;
        if(linkedDoorway.alignToArrivalRotation&&linkedDoorway.arrivalAnchor)mappedRotation=linkedDoorway.arrivalAnchor.rotation;
        var motor=other.GetComponent<SimpleFpsMotor>();if(motor)motor.Teleport(mappedPosition,mappedRotation);else other.transform.SetPositionAndRotation(mappedPosition,mappedRotation);
    }
}
