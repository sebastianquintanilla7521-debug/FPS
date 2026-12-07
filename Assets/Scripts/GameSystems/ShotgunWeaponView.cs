using System.Collections;
using UnityEngine;

/// <summary>Animator driver and designer-adjustable anchors for the first-person shotgun.</summary>
public class ShotgunWeaponView : MonoBehaviour
{
    [SerializeField] Transform muzzlePoint;
    [SerializeField] Transform shellEjectPoint;
    [SerializeField] GameObject shellPrefab;
    [SerializeField] ShotgunAmmoScreen ammoScreen;
    [SerializeField] float shellImpulse = 1.1f;
    [Header("Shot Feedback")]
    [SerializeField, Min(1f)] float pelletVisualSpeed = 95f;
    [SerializeField, Min(.005f)] float pelletVisualDiameter = .045f;
    [SerializeField, Min(.01f)] float pelletTrailLength = .14f;
    [SerializeField, Min(0f)] float muzzleFlashIntensity = 7f;
    [SerializeField, Min(.1f)] float muzzleFlashRange = 2.8f;
    [SerializeField, Min(.01f)] float muzzleFlashDuration = .065f;
    [SerializeField] Color muzzleFlashColor = new Color(1f, .66f, .32f);
    [Header("Animator")]
    [SerializeField] Animator animator;
    [SerializeField] CharacterController playerController;
    [SerializeField] string moveSpeedParameter = "MoveSpeed";
    [SerializeField] string fireTrigger = "Fire";
    [SerializeField] string reloadTrigger = "Reload";
    [SerializeField] string reloadCompleteTrigger = "ReloadComplete";
    [SerializeField] string scopeBlendParameter = "ScopeBlend";
    [SerializeField, Min(0.1f)] float walkSpeedForFullBlend = 4f;
    [SerializeField, Min(0.1f)] float animatorDampTime = 0.12f;

    int moveSpeedHash, fireHash, reloadHash, reloadCompleteHash, scopeBlendHash;
    bool hasMoveSpeedParameter, hasFireTrigger, hasReloadTrigger, hasReloadCompleteTrigger, hasScopeBlendParameter;
    Light muzzleFlashLight;
    Coroutine muzzleFlashRoutine;

    public Transform MuzzlePoint => muzzlePoint ? muzzlePoint : transform;
    public ShotgunAmmoScreen AmmoScreen => ammoScreen;
    public Animator WeaponAnimator => animator;

    void Awake()
    {
        if (!animator) animator = GetComponent<Animator>();
        if (!playerController) playerController = GetComponentInParent<CharacterController>();
        if (!muzzlePoint) muzzlePoint = transform.Find("ShotgunMuzzlePoint");
        CreateMuzzleFlashLight();
        CacheAnimatorParameters();
    }

    void CreateMuzzleFlashLight()
    {
        var flashObject = new GameObject("Shotgun Muzzle Flash Light");
        flashObject.transform.SetParent(transform, false);
        muzzleFlashLight = flashObject.AddComponent<Light>();
        muzzleFlashLight.type = LightType.Point;
        muzzleFlashLight.color = muzzleFlashColor;
        muzzleFlashLight.range = muzzleFlashRange;
        muzzleFlashLight.intensity = muzzleFlashIntensity;
        muzzleFlashLight.shadows = LightShadows.None;
        muzzleFlashLight.enabled = false;
    }

    void LateUpdate()
    {
        if (!animator || !playerController || !hasMoveSpeedParameter) return;
        Vector3 velocity = playerController.velocity;
        velocity.y = 0f;
        float speed = Mathf.Clamp01(velocity.magnitude / walkSpeedForFullBlend);
        animator.SetFloat(moveSpeedHash, speed, animatorDampTime, Time.deltaTime);
    }

    void CacheAnimatorParameters()
    {
        if (!animator || !animator.runtimeAnimatorController) return;
        moveSpeedHash = Animator.StringToHash(moveSpeedParameter);
        fireHash = Animator.StringToHash(fireTrigger);
        reloadHash = Animator.StringToHash(reloadTrigger);
        reloadCompleteHash = Animator.StringToHash(reloadCompleteTrigger);
        scopeBlendHash = Animator.StringToHash(scopeBlendParameter);
        foreach (var parameter in animator.parameters)
        {
            if (parameter.nameHash == moveSpeedHash && parameter.type == AnimatorControllerParameterType.Float) hasMoveSpeedParameter = true;
            if (parameter.nameHash == fireHash && parameter.type == AnimatorControllerParameterType.Trigger) hasFireTrigger = true;
            if (parameter.nameHash == reloadHash && parameter.type == AnimatorControllerParameterType.Trigger) hasReloadTrigger = true;
            if (parameter.nameHash == reloadCompleteHash && parameter.type == AnimatorControllerParameterType.Trigger) hasReloadCompleteTrigger = true;
            if (parameter.nameHash == scopeBlendHash && parameter.type == AnimatorControllerParameterType.Float) hasScopeBlendParameter = true;
        }
    }

    public void UpdateAmmo(int loaded, int reserve) { if (ammoScreen) ammoScreen.SetAmmo(loaded, reserve); }
    public void SetScopeBlend(float blend)
    {
        if (animator && hasScopeBlendParameter)
            animator.SetFloat(scopeBlendHash, Mathf.Clamp01(blend), animatorDampTime, Time.deltaTime);
    }
    public void PlayFireRecoil() { if (animator && hasFireTrigger) animator.SetTrigger(fireHash); }
    public void PlayMuzzleFlash()
    {
        if (!muzzlePoint || !muzzleFlashLight) return;
        for (int i = 0; i < 5; i++)
        {
            Vector3 direction = (muzzlePoint.forward + Random.insideUnitSphere * .65f).normalized;
            Vector3 end = muzzlePoint.position + direction * Random.Range(.22f, .52f);
            ShotgunPelletVisual.Spawn(muzzlePoint.position, end, 3.8f, .012f, .085f);
        }
        muzzleFlashLight.transform.position = muzzlePoint.position;
        muzzleFlashLight.transform.rotation = muzzlePoint.rotation;
        muzzleFlashLight.color = muzzleFlashColor;
        muzzleFlashLight.range = muzzleFlashRange;
        muzzleFlashLight.intensity = muzzleFlashIntensity;
        if (muzzleFlashRoutine != null) StopCoroutine(muzzleFlashRoutine);
        muzzleFlashRoutine = StartCoroutine(MuzzleFlashPulse());
    }

    IEnumerator MuzzleFlashPulse()
    {
        muzzleFlashLight.enabled = true;
        yield return new WaitForSeconds(muzzleFlashDuration);
        if (muzzleFlashLight) muzzleFlashLight.enabled = false;
        muzzleFlashRoutine = null;
    }

    public void ShowPelletVisual(Vector3 destination)
    {
        if (muzzlePoint)
            ShotgunPelletVisual.Spawn(muzzlePoint.position, destination, pelletVisualSpeed, pelletVisualDiameter, pelletTrailLength);
    }

    public void BeginReload()
    {
        if (!animator) return;
        if (hasReloadCompleteTrigger) animator.ResetTrigger(reloadCompleteHash);
        if (hasReloadTrigger) animator.SetTrigger(reloadHash);
    }
    public void EndReload() { if (animator && hasReloadCompleteTrigger) animator.SetTrigger(reloadCompleteHash); }

    public void EjectShell()
    {
        if (!shellPrefab || !shellEjectPoint) return;
        var shell = Instantiate(shellPrefab, shellEjectPoint.position, shellEjectPoint.rotation);
        var body = shell.GetComponent<Rigidbody>();
        if (body) body.AddForce((shellEjectPoint.right + Vector3.up * .35f) * shellImpulse, ForceMode.Impulse);
        Destroy(shell, 4f);
    }
}
