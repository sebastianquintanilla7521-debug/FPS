using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Small standalone graybox movement controller for the generated systems player prefab.</summary>
[RequireComponent(typeof(CharacterController))]
public class SimpleFpsMotor : MonoBehaviour
{
    [SerializeField] Transform cameraPivot;
    [SerializeField] float walkSpeed=4f, sprintSpeed=6f, crouchSpeed=2f, lookSensitivity=.12f, jumpSpeed=5f, gravity=-18f, crouchHeight=1.1f, crouchSmooth=10f;
    CharacterController controller; float pitch, vertical, standingHeight, standingCameraY; Vector3 standingCenter;
    void Awake() { controller=GetComponent<CharacterController>();standingHeight=controller.height;standingCenter=controller.center;if(!cameraPivot && Camera.main) cameraPivot=Camera.main.transform;if(cameraPivot)standingCameraY=cameraPivot.localPosition.y; Cursor.lockState=CursorLockMode.Locked; }
    void Update()
    {
        if(Time.timeScale==0 || Keyboard.current==null || Mouse.current==null) return;
        Vector2 look=Mouse.current.delta.ReadValue()*lookSensitivity; transform.Rotate(Vector3.up*look.x); pitch=Mathf.Clamp(pitch-look.y,-85,85); if(cameraPivot) cameraPivot.localRotation=Quaternion.Euler(pitch,0,0);
        Vector2 move=Vector2.zero; if(GameBindings.Held(GameBindings.Forward))move.y++;if(GameBindings.Held(GameBindings.Backward))move.y--;if(GameBindings.Held(GameBindings.Right))move.x++;if(GameBindings.Held(GameBindings.Left))move.x--;
        bool crouch=GameBindings.Held(GameBindings.Crouch);float targetHeight=crouch?crouchHeight:standingHeight;controller.height=Mathf.Lerp(controller.height,targetHeight,Time.deltaTime*crouchSmooth);controller.center=Vector3.Lerp(controller.center,crouch?new Vector3(standingCenter.x,crouchHeight*.5f,standingCenter.z):standingCenter,Time.deltaTime*crouchSmooth);if(cameraPivot){var p=cameraPivot.localPosition;p.y=Mathf.Lerp(p.y,crouch?standingCameraY-(standingHeight-crouchHeight)*.5f:standingCameraY,Time.deltaTime*crouchSmooth);cameraPivot.localPosition=p;}
        float speed=crouch?crouchSpeed:GameBindings.Held(GameBindings.Sprint)?sprintSpeed:walkSpeed;
        if(controller.isGrounded){if(vertical<0)vertical=-2;if(GameBindings.Pressed(GameBindings.Jump))vertical=jumpSpeed;} vertical+=gravity*Time.deltaTime;
        Vector3 velocity=(transform.right*move.x+transform.forward*move.y).normalized*speed; velocity.y=vertical; controller.Move(velocity*Time.deltaTime);
    }
    public void Teleport(Vector3 position,Quaternion rotation){vertical=0;transform.SetPositionAndRotation(position,rotation);Physics.SyncTransforms();if(controller)controller.Move(Vector3.zero);}
}
