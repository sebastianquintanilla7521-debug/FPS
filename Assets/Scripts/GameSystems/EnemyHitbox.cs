using UnityEngine;

/// <summary>Marks a damage collider as a headshot target or an ordinary body hit.</summary>
[DisallowMultipleComponent]
public sealed class EnemyHitbox : MonoBehaviour
{
    [SerializeField] bool headshot;
    public bool IsHeadshot => headshot;
}
