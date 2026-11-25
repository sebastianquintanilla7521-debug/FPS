using UnityEditor;
using UnityEngine;

/// <summary>Builds the motel bedroom and hallway endpoints for the illusion doorway transition.</summary>
[InitializeOnLoad]
public static class MotelMirageDoorwayPrefabBuilder
{
    const string Root = "Assets/PreFabs/GameSystems";
    const string BasePath = Root + "/LinkedRoomDoorway.prefab";
    const string BedroomPath = Root + "/MotelBedroomMirageDoorway.prefab";
    const string HallwayPath = Root + "/MotelHallwayMirageDoorway.prefab";

    static MotelMirageDoorwayPrefabBuilder() => EditorApplication.delayCall += EnsurePrefabs;

    static void EnsurePrefabs()
    {
        // Existing doorway prefabs may contain designer-authored portal side and
        // camera tuning. Never rewrite those values automatically on script reload.
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(BasePath)) return;
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(BedroomPath)) BuildEndpoint(BedroomPath, true);
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(HallwayPath)) BuildEndpoint(HallwayPath, false);
    }

    [MenuItem("Tools/Level Design/Build Motel Mirage Doorway Prefabs")]
    public static void BuildBoth()
    {
        UpdateBasePortalScreen();
        BuildEndpoint(BedroomPath, true);
        BuildEndpoint(HallwayPath, false);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Built the motel bedroom and hallway mirage doorway prefabs. Pair them with Auto Align Selected Door Pair.");
    }

    static void UpdateEndpointScreen(string path)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var screen = root.transform.Find("PreviewScreen");
            if (!screen) return;
            SetPreviewScreenAperture(screen);
            screen.gameObject.layer = 2;
            var collider = screen.GetComponent<Collider>();
            if (collider) Object.DestroyImmediate(collider);
            var renderer = screen.GetComponent<Renderer>();
            if (renderer) renderer.sharedMaterial = GetPortalScreenMaterial();
            foreach (var camera in root.GetComponentsInChildren<Camera>(true)) camera.cullingMask &= ~(1 << 2);
            var preview = root.GetComponent<RoomPreviewSurface>();
            if (preview)
            {
                var previewData = new SerializedObject(preview);
                previewData.FindProperty("previewRotationOffset").vector3Value = Vector3.zero;
                previewData.FindProperty("previewPositionOffset").vector3Value = Vector3.zero;
                previewData.FindProperty("useManualFov").boolValue = false;
                previewData.FindProperty("manualFieldOfView").floatValue = 60f;
                previewData.FindProperty("matchFovToOpening").boolValue = false;
                previewData.FindProperty("openingFovScale").floatValue = .85f;
                previewData.ApplyModifiedPropertiesWithoutUndo();
            }
            var doorway = root.GetComponent<LinkedRoomDoorway>();
            if (doorway)
            {
                var data = new SerializedObject(doorway);
                data.FindProperty("landAtArrivalAnchor").boolValue = false;
                data.FindProperty("alignToArrivalRotation").boolValue = false;
                bool bedroom = path == BedroomPath;
                data.FindProperty("previewSourceSide").enumValueIndex = (int)(bedroom ? PortalSide.A : PortalSide.B);
                data.FindProperty("previewDestinationSide").enumValueIndex = (int)(bedroom ? PortalSide.B : PortalSide.A);
                data.FindProperty("teleportEntrySide").enumValueIndex = (int)(bedroom ? PortalSide.A : PortalSide.B);
                data.FindProperty("teleportDestinationSide").enumValueIndex = (int)(bedroom ? PortalSide.B : PortalSide.A);
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void UpdateBasePortalScreen()
    {
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(BasePath)) return;
        var portalMaterial = GetPortalScreenMaterial();
        var root = PrefabUtility.LoadPrefabContents(BasePath);
        try
        {
            var screen = root.transform.Find("PreviewScreen") ?? root.transform.Find("Hinge/Door/PreviewScreen");
            if (!screen) return;
            screen.SetParent(root.transform, false);
            SetPreviewScreenAperture(screen);
            screen.gameObject.layer = 2; // Ignore Raycast and exclude from the portal camera to avoid recursive previews.
            var collider = screen.GetComponent<Collider>();
            if (collider) Object.DestroyImmediate(collider);
            var renderer = screen.GetComponent<Renderer>();
            if (renderer && portalMaterial) renderer.sharedMaterial = portalMaterial;
            foreach (var camera in root.GetComponentsInChildren<Camera>(true)) camera.cullingMask &= ~(1 << 2);
            PrefabUtility.SaveAsPrefabAsset(root, BasePath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    // Match the clear opening inside the generated frame. Centering the surface
    // through the frame depth lets the trim hide its edges from either room side.
    static void SetPreviewScreenAperture(Transform screen)
    {
        screen.localPosition = new Vector3(0f, 1.3f, 0f);
        screen.localRotation = Quaternion.Euler(0f, 180f, 0f);
        screen.localScale = new Vector3(1.42f, 2.6f, 1f);
    }

    static Material GetPortalScreenMaterial()
    {
        const string path = Root + "/Materials/PortalScreen_Unlit.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture");
        if (!material && shader)
        {
            material = new Material(shader) { name = "PortalScreen_Unlit", color = Color.white };
            AssetDatabase.CreateAsset(material, path);
        }
        else if (material && shader) material.shader = shader;
        if (material && material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
        if (material && material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
        if (material && material.HasProperty("_Cull")) material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
        if (material) EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return material;
    }

    static void BuildEndpoint(string path, bool bedroom)
    {
        var root = PrefabUtility.LoadPrefabContents(BasePath);
        try
        {
            root.name = bedroom ? "MotelBedroomMirageDoorway" : "MotelHallwayMirageDoorway";
            var doorway = root.GetComponent<LinkedRoomDoorway>();
            var doorwayData = new SerializedObject(doorway);
            doorwayData.FindProperty("linkedDoorway").objectReferenceValue = null;
            doorwayData.FindProperty("requiresKey").boolValue = bedroom;
            doorwayData.FindProperty("requiredKeyId").stringValue = "RoomKey";
            doorwayData.FindProperty("requiredObjectiveForPortal").stringValue = "Sleep";
            doorwayData.FindProperty("startOpen").boolValue = !bedroom;
            doorwayData.FindProperty("landAtArrivalAnchor").boolValue = false;
            doorwayData.FindProperty("alignToArrivalRotation").boolValue = false;
            doorwayData.FindProperty("previewSourceSide").enumValueIndex = (int)(bedroom ? PortalSide.A : PortalSide.B);
            doorwayData.FindProperty("previewDestinationSide").enumValueIndex = (int)(bedroom ? PortalSide.B : PortalSide.A);
            doorwayData.FindProperty("teleportEntrySide").enumValueIndex = (int)(bedroom ? PortalSide.A : PortalSide.B);
            doorwayData.FindProperty("teleportDestinationSide").enumValueIndex = (int)(bedroom ? PortalSide.B : PortalSide.A);
            doorwayData.FindProperty("pushPlayerThroughOnOpen").boolValue = bedroom;
            doorwayData.FindProperty("forcedPushDistance").floatValue = 3f;
            doorwayData.FindProperty("forcedPushDuration").floatValue = .85f;
            doorwayData.FindProperty("lockLinkedPairAfterPush").boolValue = bedroom;
            doorwayData.FindProperty("forcedTransitionLockResponse").stringValue = "The door locked behind me.";
            doorwayData.ApplyModifiedPropertiesWithoutUndo();

            if (bedroom)
            {
                root.AddComponent<MotelRoomNightDoor>();
                var entry = new GameObject("RoomEntryObjectiveTrigger");
                entry.transform.SetParent(root.transform, false);
                entry.transform.localPosition = new Vector3(0f, 1f, 1.6f);
                var trigger = entry.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.size = new Vector3(2.4f, 2f, 1.2f);
                var objective = entry.AddComponent<ObjectiveTrigger>();
                var objectiveData = new SerializedObject(objective);
                objectiveData.FindProperty("completeId").stringValue = "FindRoom";
                objectiveData.FindProperty("nextId").stringValue = "WashFace";
                objectiveData.FindProperty("nextText").stringValue = "Wash your face and get ready for bed.";
                objectiveData.FindProperty("oneShot").boolValue = true;
                objectiveData.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
