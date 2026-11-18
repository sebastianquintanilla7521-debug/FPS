using UnityEngine;

public class FlashlightSystem : MonoBehaviour
{
    [SerializeField] Light beam;
    [SerializeField] float drainPerSecond = 1f;
    [SerializeField] float maxChargeSeconds = 120f;
    [SerializeField] bool startOwned = true;
    public float Charge { get; private set; }
    public float MaxCharge => maxChargeSeconds;
    public bool IsOwned { get; private set; }
    void Awake() { Charge = maxChargeSeconds; IsOwned = startOwned; if (!beam) beam = GetComponentInChildren<Light>(); if (beam && !IsOwned) beam.enabled = false; }
    void Update() { if(Time.timeScale<=0)return;if (GameBindings.Pressed(GameBindings.Flashlight)) Toggle(); if (beam && beam.enabled) { Charge = Mathf.Max(0, Charge - drainPerSecond * Time.deltaTime); if (Charge <= 0) beam.enabled = false; } }
    public void Acquire() { IsOwned = true; }
    public void ResetForNewGame() { IsOwned = false; Charge = maxChargeSeconds; if (beam) beam.enabled = false; }
    public void SetOwned(bool owned) { IsOwned = owned; if (beam && !owned) beam.enabled = false; }
    public void Toggle() { if (!IsOwned || !beam) return; if (beam.enabled) beam.enabled = false; else if (Charge > 0) beam.enabled = true; }
    public void Recharge(float amount) => Charge = Mathf.Clamp(Charge + amount, 0, maxChargeSeconds);
    public void SetCharge(float value){Charge=Mathf.Clamp(value,0,maxChargeSeconds);if(beam&&Charge<=0)beam.enabled=false;}
}
