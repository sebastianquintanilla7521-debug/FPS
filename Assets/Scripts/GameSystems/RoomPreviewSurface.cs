using UnityEngine;
using UnityEngine.Serialization;
public class RoomPreviewSurface : MonoBehaviour
{
    [SerializeField] Camera playerCamera; [SerializeField] Camera previewCamera; [SerializeField] Renderer screen;
    [SerializeField] Transform sourcePortal; [SerializeField] Transform destinationView;
    Quaternion sourceFrameRotation = Quaternion.identity;
    Quaternion destinationFrameRotation = Quaternion.identity;
    [Header("Live Preview Tuning")]
    [SerializeField, FormerlySerializedAs("cameraOffset"), Tooltip("Moves the preview camera in the linked doorway's local space. Adjust this live in Play mode.")] Vector3 previewPositionOffset;
    [SerializeField, Tooltip("Rotates the preview camera relative to the linked doorway. Use this to point the view into the room.")] Vector3 previewRotationOffset;
    [SerializeField, Tooltip("When enabled, use Manual Field Of View below. Otherwise the preview matches the player's camera unless Auto Fit To Opening is enabled.")] bool useManualFov;
    [SerializeField, Range(20f, 140f)] float manualFieldOfView = 60f;
    [SerializeField, Tooltip("Automatically calculate FOV from the doorway opening and the player's distance to it.")] bool matchFovToOpening;
    [SerializeField, Range(.75f, 1.5f)] float openingFovScale = .85f;
    [SerializeField, Min(128)] int previewLongSideResolution = 1024;
    RenderTexture texture;
    float openingAspect = 16f / 9f;
    float openingWidth = 1.25f;
    float openingHeight = 2.25f;
    public Camera PlayerCamera => playerCamera ? playerCamera : Camera.main;
    void OnEnable()
    {
        if(!playerCamera)playerCamera=Camera.main;
        if(!previewCamera)previewCamera=GetComponentInChildren<Camera>();
        if(!screen)screen=GetComponentInChildren<Renderer>();
        if(previewCamera)
        {
            float aspect = 16f / 9f;
            if (screen)
            {
                var mesh = screen.GetComponent<MeshFilter>() ? screen.GetComponent<MeshFilter>().sharedMesh : null;
                var meshSize = mesh ? mesh.bounds.size : Vector3.one;
                var scale = screen.transform.lossyScale;
                openingWidth = meshSize.x * Mathf.Abs(scale.x);
                openingHeight = meshSize.y * Mathf.Abs(scale.y);
                if (openingHeight > .001f) aspect = openingWidth / openingHeight;
            }
            openingAspect = aspect;
            int longSide = Mathf.Max(128, previewLongSideResolution);
            int width = aspect >= 1f ? longSide : Mathf.Max(128, Mathf.RoundToInt(longSide * aspect));
            int height = aspect >= 1f ? Mathf.Max(128, Mathf.RoundToInt(longSide / aspect)) : longSide;
            texture=new RenderTexture(width,height,16,RenderTextureFormat.ARGB32);
            texture.name="Doorway Preview - "+name;
            texture.Create();
            previewCamera.targetTexture=texture;
            previewCamera.aspect=aspect;
            if(screen){var material=screen.material;if(material.HasProperty("_BaseMap"))material.SetTexture("_BaseMap",texture);else material.mainTexture=texture;}
        }
    }
    public void SetPortalMapping(Transform source, Transform destination, Quaternion sourceFrame, Quaternion destinationFrame)
    {
        sourcePortal=source;
        destinationView=destination;
        sourceFrameRotation=sourceFrame;
        destinationFrameRotation=destinationFrame;
    }
    public void SetPortalMapping(Transform source,Transform destination){sourcePortal=source;destinationView=destination;}
    void LateUpdate()
    {
        if(!playerCamera)playerCamera=Camera.main;
        if(!playerCamera||!previewCamera)return;
        if(sourcePortal&&destinationView)
        {
            var flip=Quaternion.Euler(0,180,0);
            var destinationFrame=destinationFrameRotation*Quaternion.Euler(previewRotationOffset);
            var mapping=destinationFrame*flip*Quaternion.Inverse(sourceFrameRotation);
            var mapped=destinationView.position+mapping*(playerCamera.transform.position-sourcePortal.position);
            var rotation=mapping*playerCamera.transform.rotation;
            previewCamera.transform.SetPositionAndRotation(mapped+destinationFrame*previewPositionOffset,rotation);
        }
        else previewCamera.transform.SetPositionAndRotation(playerCamera.transform.position+previewPositionOffset,playerCamera.transform.rotation*Quaternion.Euler(previewRotationOffset));

        previewCamera.aspect=openingAspect;
        if(useManualFov) previewCamera.fieldOfView=manualFieldOfView;
        else if(matchFovToOpening&&screen)
        {
            float distance=Mathf.Abs(Vector3.Dot(playerCamera.transform.position-screen.transform.position,screen.transform.forward));
            distance=Mathf.Max(.05f,distance);
            float verticalFov=2f*Mathf.Atan((openingHeight*.5f*openingFovScale)/distance)*Mathf.Rad2Deg;
            previewCamera.fieldOfView=Mathf.Clamp(verticalFov,15f,110f);
        }
        else previewCamera.fieldOfView=playerCamera.fieldOfView;
    }
    void OnDisable(){if(previewCamera)previewCamera.targetTexture=null;if(texture){texture.Release();Destroy(texture);}}
}
