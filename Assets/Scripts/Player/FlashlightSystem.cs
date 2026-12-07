using UnityEngine;
using UnityEngine.Rendering.Universal;

public class FlashlightSystem : MonoBehaviour
{
    [SerializeField] Light beam;
    [SerializeField] float drainPerSecond = 1f;
    [SerializeField] float maxChargeSeconds = 120f;
    [SerializeField, Min(0f)] float angleDecay = 1f;
    [SerializeField, Min(0f)] float muzzleClearance = .12f;
    Camera playerCamera;
    float fullIntensity, fullAngle;
    ShotgunWeaponView shotgun;
    public float Charge { get; private set; }
    public float MaxCharge => maxChargeSeconds;
    public bool IsOn => beam && beam.enabled;
    public bool HasBeenUsed { get; private set; }
    public bool IsOwned { get; private set; }
    void Awake()
    {
        playerCamera = GetComponentInChildren<Camera>(true);
        if (playerCamera)
        {
            playerCamera.allowHDR = true;
            playerCamera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var view = playerCamera.transform;
            if (!beam) beam = view.Find("Flashlight")?.GetComponent<Light>();
            shotgun = view.GetComponentInChildren<ShotgunWeaponView>(true);
        }
        if (beam)
        {
            fullIntensity = beam.intensity;
            fullAngle = beam.spotAngle;
        }
        ResetForNewGame();
    }

    void LateUpdate()
    {
        if (!beam || !playerCamera || !beam.enabled) return;
        var view = playerCamera.transform;
        float distance = playerCamera.nearClipPlane;
        if (shotgun && shotgun.gameObject.activeInHierarchy)
            distance = Mathf.Max(distance, Vector3.Dot(shotgun.MuzzlePoint.position - view.position, view.forward));
        float offset = distance + muzzleClearance;
        if (Physics.Raycast(view.position, view.forward, out var nearby, offset + 1.5f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && nearby.collider.GetComponentInParent<EnemyHealth>())
            offset = Mathf.Min(offset, playerCamera.nearClipPlane);
        beam.transform.SetPositionAndRotation(view.position + view.forward * offset, view.rotation);
    }
    void Update()
    {
        if (Time.timeScale <= 0f) return;
        if (GameBindings.Pressed(GameBindings.Flashlight)) Toggle();
        if (!IsOn) return;
        beam.spotAngle = Mathf.Max(Mathf.Min(40f, fullAngle), beam.spotAngle - angleDecay * Time.deltaTime);
        SetCharge(Charge - drainPerSecond * Time.deltaTime);
    }
    public void Acquire() { IsOwned = true; }
    public void TurnOff() { if (beam) beam.enabled = false; }
    public void ResetForNewGame() { HasBeenUsed = false; IsOwned = true; Recharge(maxChargeSeconds); TurnOff(); }
    public void Toggle() { if (!IsOwned || !beam) return; if (beam.enabled) beam.enabled = false; else if (Charge > 0) { beam.enabled = true; HasBeenUsed = true; } }
    public void Recharge(float amount)
    {
        if (beam) beam.spotAngle = fullAngle;
        SetCharge(Charge + amount);
    }
    public void SetCharge(float value)
    {
        Charge = Mathf.Clamp(value, 0f, maxChargeSeconds);
        if (beam)
        {
            float fraction = maxChargeSeconds > 0f ? Charge / maxChargeSeconds : 0f;
            beam.intensity = fullIntensity * fraction;
        }
        if (Charge <= 0f) TurnOff();
    }
}
