using UnityEngine;
using UnityEngine.Rendering.Universal;

public class FlashlightSystem : MonoBehaviour
{
    [SerializeField] Light beam;
    [SerializeField] float drainPerSecond = 1f;
    [SerializeField] float maxChargeSeconds = 120f;
    [SerializeField, Min(0f)] float muzzleClearance = .12f;
    Camera playerCamera;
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
    void Update() { if(Time.timeScale<=0)return;if (GameBindings.Pressed(GameBindings.Flashlight)) Toggle(); if (beam && beam.enabled) { Charge = Mathf.Max(0, Charge - drainPerSecond * Time.deltaTime); if (Charge <= 0) beam.enabled = false; } }
    public void Acquire() { IsOwned = true; }
    public void TurnOff() { if (beam) beam.enabled = false; }
    public void ResetForNewGame() { HasBeenUsed = false; IsOwned = true; Charge = maxChargeSeconds; if (beam) beam.enabled = false; }
    public void RestoreUsage(bool used) { TurnOff(); HasBeenUsed = used; }
    public void SetOwned(bool owned) { IsOwned = owned; if (beam && !owned) beam.enabled = false; }
    public void Toggle() { if (!IsOwned || !beam) return; if (beam.enabled) beam.enabled = false; else if (Charge > 0) { beam.enabled = true; HasBeenUsed = true; } }
    public void Recharge(float amount) => Charge = Mathf.Clamp(Charge + amount, 0, maxChargeSeconds);
    public void SetCharge(float value){Charge=Mathf.Clamp(value,0,maxChargeSeconds);if(beam&&Charge<=0)beam.enabled=false;}
}
