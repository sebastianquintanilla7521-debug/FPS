using UnityEngine;

/// <summary>Optional named room volume visible in the Scene view for level organization.</summary>
public class RoomDesignerMarker : MonoBehaviour
{
    [SerializeField] string roomId = "Room_01";
    [SerializeField] Color gizmoColor = new Color(.2f, .8f, .85f, .8f);
    [SerializeField] Vector3 boundsSize = new Vector3(10, 3, 10);
    public string RoomId => roomId;
    void OnDrawGizmos() { Gizmos.color = gizmoColor; Gizmos.DrawWireCube(transform.position + Vector3.up * boundsSize.y * .5f, boundsSize); Gizmos.DrawIcon(transform.position, "d_Favorite", true); }
}
