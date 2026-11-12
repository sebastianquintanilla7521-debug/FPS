using UnityEngine;
public class RoomPreviewSurface : MonoBehaviour
{
    [SerializeField] Camera playerCamera; [SerializeField] Camera previewCamera; [SerializeField] Renderer screen;
    [SerializeField] Transform sourcePortal; [SerializeField] Transform destinationView; [SerializeField] Vector3 cameraOffset; RenderTexture texture;
    void OnEnable() { if(!playerCamera)playerCamera=Camera.main;if(!previewCamera)previewCamera=GetComponentInChildren<Camera>();if(!screen)screen=GetComponent<Renderer>();if(previewCamera){texture=new RenderTexture(512,512,16);previewCamera.targetTexture=texture;if(screen)screen.material.mainTexture=texture;} }
    public void SetPortalMapping(Transform source,Transform destination){sourcePortal=source;destinationView=destination;}
    void LateUpdate() { if(!playerCamera)playerCamera=Camera.main;if(!playerCamera||!previewCamera)return;if(sourcePortal&&destinationView){var flip=Quaternion.Euler(0,180,0);var local=sourcePortal.InverseTransformPoint(playerCamera.transform.position);var mapped=destinationView.TransformPoint(flip*local);var rotation=destinationView.rotation*flip*Quaternion.Inverse(sourcePortal.rotation)*playerCamera.transform.rotation;previewCamera.transform.SetPositionAndRotation(mapped+cameraOffset,rotation);}else previewCamera.transform.SetPositionAndRotation(playerCamera.transform.position+cameraOffset,playerCamera.transform.rotation);previewCamera.fieldOfView=playerCamera.fieldOfView; }
    void OnDisable(){if(previewCamera)previewCamera.targetTexture=null;if(texture){texture.Release();Destroy(texture);}}
}
