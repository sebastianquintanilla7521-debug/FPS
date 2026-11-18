using UnityEngine;

/// <summary>Optional scene marker used as the new-game spawn and restart position.</summary>
public sealed class PlayerStartMarker : MonoBehaviour
{
    [SerializeField] Color markerColor = new Color(1f,.67f,.24f,.9f);
    void OnDrawGizmos()
    {
        Gizmos.color=markerColor;Gizmos.DrawWireSphere(transform.position,.25f);
        Gizmos.DrawLine(transform.position,transform.position+transform.forward*.8f);
    }
}
