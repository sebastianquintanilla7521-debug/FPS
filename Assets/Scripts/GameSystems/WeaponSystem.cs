using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class WeaponSystem : MonoBehaviour
{
    [SerializeField] Camera playerCamera;
    [SerializeField] int damage = 25;
    [SerializeField] float range = 80f;
    [SerializeField] int magazineSize = 12;
    [SerializeField] int reserveAmmo = 48;
    [SerializeField] float fireDelay = .22f;
    [SerializeField] float scopedFov = 25f;
    [SerializeField] Text ammoText;
    [SerializeField] Transform muzzle;
    [SerializeField] Light muzzleFlash;
    [SerializeField] Transform weaponVisual;
    [SerializeField] float scopeTransitionSpeed=8f;
    int ammo;
    float nextShot;
    float baseFov = 60f;
    bool scoped;
    float scopeBlend;Vector3 weaponHipPosition;
    void Awake() { ammo = magazineSize; if (!playerCamera) playerCamera = Camera.main; if (playerCamera) baseFov = playerCamera.fieldOfView;if(!muzzleFlash&&playerCamera)muzzleFlash=playerCamera.GetComponentInChildren<Light>();if(!weaponVisual&&playerCamera)weaponVisual=playerCamera.transform.Find("Placeholder_Pistol");if(weaponVisual)weaponHipPosition=weaponVisual.localPosition; }
    void Update()
    {
        if(Time.timeScale<=0)return;
        if (!playerCamera) playerCamera = Camera.main;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) Fire();
        if (GameBindings.Pressed(GameBindings.Reload)) Reload();
        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) SetScope(!scoped);
        scopeBlend=Mathf.MoveTowards(scopeBlend,scoped?1:0,Time.deltaTime*scopeTransitionSpeed);if(playerCamera)playerCamera.fieldOfView=Mathf.Lerp(baseFov,scopedFov,Mathf.SmoothStep(0,1,scopeBlend));if(weaponVisual)weaponVisual.localPosition=weaponHipPosition+new Vector3(0,Mathf.Lerp(0,.08f,scopeBlend),Mathf.Lerp(0,-.16f,scopeBlend));
        if (ammoText) ammoText.text = $"{ammo} / {reserveAmmo}";
    }
    void Fire() { if (Time.time < nextShot || ammo <= 0 || !playerCamera) return; nextShot = Time.time + fireDelay; ammo--; Vector3 origin=muzzle?muzzle.position:playerCamera.transform.position+playerCamera.transform.forward*.45f;Vector3 direction=playerCamera.transform.forward;Vector3 end=origin+direction*range;if (Physics.Raycast(playerCamera.transform.position, direction, out var hit, range)) {end=hit.point;var enemy=hit.collider.GetComponentInParent<EnemyHealth>();if(enemy)enemy.Damage(damage);}DrawTracer(origin,end);if(muzzleFlash)StartCoroutine(FlashMuzzle()); }
    void DrawTracer(Vector3 from,Vector3 to){var go=new GameObject("ShotTracer");var line=go.AddComponent<LineRenderer>();line.positionCount=2;line.SetPosition(0,from);line.SetPosition(1,to);line.startWidth=.018f;line.endWidth=.003f;line.useWorldSpace=true;var mat=new Material(Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Sprites/Default"));line.material=mat;line.startColor=new Color(1f,.72f,.34f,.9f);line.endColor=new Color(1f,.25f,.05f,.05f);Destroy(mat,.12f);Destroy(go,.09f);}
    System.Collections.IEnumerator FlashMuzzle(){muzzleFlash.enabled=true;yield return new WaitForSeconds(.045f);if(muzzleFlash)muzzleFlash.enabled=false;}
    void Reload() { int n = Mathf.Min(magazineSize - ammo, reserveAmmo); ammo += n; reserveAmmo -= n; }
    void SetScope(bool value) { scoped = value; if (playerCamera) playerCamera.fieldOfView = scoped ? scopedFov : baseFov; }
    void OnGUI() { if(Time.timeScale<=0)return; var style=new GUIStyle(GUI.skin.label){fontSize=scoped?30:22,alignment=TextAnchor.MiddleCenter};GUI.Label(new Rect(Screen.width/2-24,Screen.height/2-24,48,48),scoped?"⊕":"+",style);GUI.Label(new Rect(Screen.width-150,Screen.height-55,130,35),$"{ammo} / {reserveAmmo}",style);if(scoped)GUI.Label(new Rect(Screen.width/2-120,25,240,32),"SCOPED VIEW",style); }
}
