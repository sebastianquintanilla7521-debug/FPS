using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Small standalone graybox movement controller for the generated systems player prefab.</summary>
[RequireComponent(typeof(CharacterController))]
public class SimpleFpsMotor : MonoBehaviour
{
    [SerializeField] Transform cameraPivot;
    [SerializeField] float walkSpeed=4f, sprintSpeed=6f, crouchSpeed=2f, lookSensitivity=.12f, jumpSpeed=5f, gravity=-18f, crouchHeight=1.1f, crouchSmooth=10f;
    [Header("Optional Water Volume")][SerializeField] float swimSpeed=2.5f, swimRiseSpeed=3.2f, waterBuoyancy=4f;
    CharacterController controller; float pitch, vertical, standingHeight, standingCameraY, waterSurfaceY, nextFootstepAt; Vector3 standingCenter; bool swimming;
    RotaryStalker revealFocus, bedroomMimic;
    Transform bedsidePhone;
    float shotStart, shotEnd;
    public float PhoneZoom => GameHUDVisibility.PhoneShotActive
        ? Mathf.SmoothStep(0f, 1f, Mathf.Min((Time.time - shotStart) / .28f, (shotEnd - Time.time) / .2f)) : 0f;

    public void BeginPhoneShot(Transform phone, float duration)
    {
        if (!cameraPivot || !isActiveAndEnabled) return;
        bedsidePhone = phone;
        bedroomMimic = null;
        shotStart = Time.time;
        shotEnd = shotStart + duration;
        GameHUDVisibility.PhoneShotActive = true;
    }

    public void FollowPhoneShot(RotaryStalker mimic) => bedroomMimic = mimic;
    public void EndPhoneShot()
    {
        bedsidePhone = null;
        bedroomMimic = null;
        GameHUDVisibility.PhoneShotActive = false;
    }
    void OnDisable() => EndPhoneShot();
    public void WatchReveal(RotaryStalker mimic) => revealFocus = mimic;
    public Vector3? RoofFocus { get; set; }
    public bool RidingElevator { get; set; }
    public bool IsSwimming => swimming;
    void Awake() { controller=GetComponent<CharacterController>();standingHeight=controller.height;standingCenter=controller.center;if(!cameraPivot && Camera.main) cameraPivot=Camera.main.transform;if(cameraPivot)standingCameraY=cameraPivot.localPosition.y; Cursor.lockState=CursorLockMode.Locked; }
    void Update()
    {
        if(Time.timeScale==0 || Keyboard.current==null || Mouse.current==null) return;
        if (RoofFocus.HasValue && cameraPivot)
        {
            Vector3 aim = RoofFocus.Value - cameraPivot.position;
            float yaw = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
            float targetPitch = -Mathf.Atan2(aim.y, new Vector2(aim.x, aim.z).magnitude) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, yaw, 0f), 165f * Time.deltaTime);
            pitch = Mathf.MoveTowards(pitch, Mathf.Clamp(targetPitch, -85f, 85f), 120f * Time.deltaTime);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            return;
        }
        if (GameHUDVisibility.PhoneShotActive && (Time.time >= shotEnd || !bedsidePhone)) EndPhoneShot();
        bool phoneShot = GameHUDVisibility.PhoneShotActive;
        if (cameraPivot && (phoneShot || (revealFocus && revealFocus.IsRevealing)))
        {
            Vector3 focus = phoneShot
                ? (bedroomMimic ? bedroomMimic.FocusPoint : bedsidePhone.position + Vector3.up * .12f)
                : revealFocus.FocusPoint;
            Vector3 aim = focus - cameraPivot.position;
            float horizontal = new Vector2(aim.x, aim.z).magnitude;
            float step = 540f * Time.deltaTime;
            if (horizontal > .001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.Euler(0f, Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg, 0f), step);
            float targetPitch = -Mathf.Atan2(aim.y, horizontal) * Mathf.Rad2Deg;
            pitch = Mathf.MoveTowards(pitch, Mathf.Clamp(targetPitch, -85f, 85f), step);
            float t = phoneShot ? Time.time - shotStart : revealFocus.RevealTime;
            float tremor = Mathf.Sin(t * 52f) * Mathf.Exp(-5f * t);
            cameraPivot.localRotation = Quaternion.Euler(pitch + tremor * .65f, 0f, tremor * .9f);
        }
        else
        {
            Vector2 look = Mouse.current.delta.ReadValue() * lookSensitivity * GamePreferences.LookSensitivity;
            transform.Rotate(Vector3.up * look.x);
            pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
            if (cameraPivot) cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
        if (RidingElevator) { vertical = 0f; return; }
        Vector2 move=Vector2.zero; if(GameBindings.Held(GameBindings.Forward))move.y++;if(GameBindings.Held(GameBindings.Backward))move.y--;if(GameBindings.Held(GameBindings.Right))move.x++;if(GameBindings.Held(GameBindings.Left))move.x--;
        bool crouch=GameBindings.Held(GameBindings.Crouch);float targetHeight=crouch?crouchHeight:standingHeight;controller.height=Mathf.Lerp(controller.height,targetHeight,Time.deltaTime*crouchSmooth);controller.center=Vector3.Lerp(controller.center,crouch?new Vector3(standingCenter.x,crouchHeight*.5f,standingCenter.z):standingCenter,Time.deltaTime*crouchSmooth);if(cameraPivot){var p=cameraPivot.localPosition;p.y=Mathf.Lerp(p.y,crouch?standingCameraY-(standingHeight-crouchHeight)*.5f:standingCameraY,Time.deltaTime*crouchSmooth);cameraPivot.localPosition=p;}
        float speed=swimming?swimSpeed:crouch?crouchSpeed:GameBindings.Held(GameBindings.Sprint)?sprintSpeed:walkSpeed;
        if(swimming)
        {
            if(GameBindings.Pressed(GameBindings.Jump))vertical=swimRiseSpeed;
            else if(crouch)vertical=-swimRiseSpeed*.75f;
            else vertical=Mathf.MoveTowards(vertical,0f,waterBuoyancy*Time.deltaTime)+gravity*.12f*Time.deltaTime;
            float centerY=transform.position.y+controller.center.y;
            if(centerY<waterSurfaceY-.35f)vertical=Mathf.Max(vertical,.8f);
            if(centerY>waterSurfaceY+.2f&&vertical>0f)vertical=0f;
        }
        else
        {
            if(controller.isGrounded){if(vertical<0)vertical=-2;if(GameBindings.Pressed(GameBindings.Jump)){vertical=jumpSpeed;GameAudioDirector.Play(GameAudioCue.PlayerJump,transform.position);}}
            vertical+=gravity*Time.deltaTime;
        }
        Vector3 velocity=(transform.right*move.x+transform.forward*move.y).normalized*speed; velocity.y=vertical; controller.Move(velocity*Time.deltaTime);
        if (!swimming && controller.isGrounded && controller.velocity.sqrMagnitude > .1f && move.sqrMagnitude > .05f &&
            GameAudioDirector.Instance && GameAudioDirector.Instance.Sounds)
            GameAudioDirector.Instance.Step(GameBindings.Held(GameBindings.Sprint));
        if(move.sqrMagnitude>.05f && (swimming || controller.isGrounded) && Time.time>=nextFootstepAt)
        {
            GameAudioDirector.Play(swimming?GameAudioCue.SwimStroke:GameBindings.Held(GameBindings.Sprint)?GameAudioCue.PlayerSprint:GameAudioCue.PlayerFootstep,transform.position);
            nextFootstepAt=Time.time+(swimming ? .9f : (GameBindings.Held(GameBindings.Sprint) ? .29f : .42f));
        }
    }
    public void SetSwimming(bool value,float surfaceY)
    {
        if(swimming==value){waterSurfaceY=surfaceY;return;}
        swimming=value;waterSurfaceY=surfaceY;vertical=0f;
        GameAudioDirector.Play(value?GameAudioCue.WaterEntry:GameAudioCue.WaterExit,transform.position);
    }
    public void Teleport(Vector3 position, Quaternion rotation)
    {
        vertical = 0f;
        bool reenable = controller && controller.enabled;
        if (reenable) controller.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        if (reenable) controller.enabled = true;
        Physics.SyncTransforms();
    }
}
