using UnityEngine;

/// <summary>Optional swim zone. Keep out of required route if following the current dry-pool design.</summary>
[RequireComponent(typeof(Collider))]
public sealed class PlayerWaterVolume : MonoBehaviour
{
    [SerializeField] Transform waterSurface;
    [SerializeField, Tooltip("Used if no surface transform is assigned.")] float localSurfaceHeight = 1f;
    void Reset() { GetComponent<Collider>().isTrigger = true; }
    float SurfaceY => waterSurface ? waterSurface.position.y : transform.TransformPoint(Vector3.up * localSurfaceHeight).y;
    void OnTriggerEnter(Collider other) { var motor=other.GetComponentInParent<SimpleFpsMotor>();if(motor)motor.SetSwimming(true,SurfaceY); }
    void OnTriggerStay(Collider other) { var motor=other.GetComponentInParent<SimpleFpsMotor>();if(motor)motor.SetSwimming(true,SurfaceY); }
    void OnTriggerExit(Collider other) { var motor=other.GetComponentInParent<SimpleFpsMotor>();if(motor)motor.SetSwimming(false,SurfaceY); }
}
