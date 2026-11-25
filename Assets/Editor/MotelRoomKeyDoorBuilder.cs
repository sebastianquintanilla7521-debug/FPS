using UnityEditor;
using UnityEngine;

/// <summary>Builds the first story room door as a reusable, key-locked prefab.</summary>
[InitializeOnLoad]
public static class MotelRoomKeyDoorBuilder
{
    const string Root = "Assets/PreFabs/GameSystems";
    const string PrefabPath = Root + "/MotelRoomKeyDoor.prefab";
    const string FreeDoorPath = Root + "/Door_FreeOpen.prefab";

    static MotelRoomKeyDoorBuilder() { EditorApplication.delayCall += EnsurePrefabs; }

    static void EnsurePrefabs()
    {
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)) CreatePrefab(false);
        EnsureNightDoorComponent();
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(FreeDoorPath)) CreateFreeDoorPrefab(false);
    }

    static void EnsureNightDoorComponent()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (!prefab || prefab.GetComponent<MotelRoomNightDoor>()) return;
        var contents = PrefabUtility.LoadPrefabContents(PrefabPath);
        contents.AddComponent<MotelRoomNightDoor>();
        PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
        PrefabUtility.UnloadPrefabContents(contents);
    }

    [MenuItem("Tools/Level Design/Build Motel Room Key Door Prefab")]
    public static void Build() => CreatePrefab(true);

    static void CreatePrefab(bool selectAsset)
    {
        var root = new GameObject("MotelRoomKeyDoor");
        var hinge = new GameObject("Hinge").transform;
        hinge.SetParent(root.transform, false);

        var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
        slab.name = "DoorPlaceholder - warm motel wood";
        slab.transform.SetParent(hinge, false);
        slab.transform.localPosition = new Vector3(.6f, 1.1f, 0f);
        slab.transform.localScale = new Vector3(1.2f, 2.2f, .12f);
        AssignMaterial(slab.GetComponent<Renderer>(), "DoorPlaceholder");

        var door = root.AddComponent<DoorInteractable>();
        var doorData = new SerializedObject(door);
        doorData.FindProperty("requiredKeyId").stringValue = "RoomKey";
        doorData.FindProperty("hinge").objectReferenceValue = hinge;
        doorData.FindProperty("openAngle").floatValue = 95f;
        doorData.FindProperty("animationSpeed").floatValue = 5f;
        doorData.FindProperty("locked").boolValue = true;
        doorData.ApplyModifiedPropertiesWithoutUndo();
        root.AddComponent<MotelRoomNightDoor>();

        var entry = new GameObject("RoomEntryObjectiveTrigger");
        entry.transform.SetParent(root.transform, false);
        entry.transform.localPosition = new Vector3(0f, 1f, 1.6f);
        var volume = entry.AddComponent<BoxCollider>();
        volume.isTrigger = true;
        volume.size = new Vector3(2.4f, 2f, 1.2f);
        var objective = entry.AddComponent<ObjectiveTrigger>();
        var objectiveData = new SerializedObject(objective);
        objectiveData.FindProperty("completeId").stringValue = "FindRoom";
        objectiveData.FindProperty("nextId").stringValue = "WashFace";
        objectiveData.FindProperty("nextText").stringValue = "Wash your face and get ready for bed.";
        objectiveData.FindProperty("oneShot").boolValue = true;
        objectiveData.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (selectAsset) { Selection.activeObject = prefab; EditorGUIUtility.PingObject(prefab); }
        Debug.Log("Built MotelRoomKeyDoor. Put it in the player's room doorway; it opens with RoomKey and advances the objective when the player steps inside.", prefab);
    }

    [MenuItem("Tools/Level Design/Build Free Swing Door Prefab")]
    public static void BuildFreeDoor() => CreateFreeDoorPrefab(true);

    static void CreateFreeDoorPrefab(bool selectAsset)
    {
        var root = new GameObject("Door_FreeOpen");
        var hinge = new GameObject("Hinge").transform;
        hinge.SetParent(root.transform, false);

        var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
        slab.name = "DoorPlaceholder - freely opening";
        slab.transform.SetParent(hinge, false);
        slab.transform.localPosition = new Vector3(.6f, 1.1f, 0f);
        slab.transform.localScale = new Vector3(1.2f, 2.2f, .12f);
        AssignMaterial(slab.GetComponent<Renderer>(), "DoorPlaceholder");

        var door = root.AddComponent<DoorInteractable>();
        var doorData = new SerializedObject(door);
        doorData.FindProperty("requiredKeyId").stringValue = string.Empty;
        doorData.FindProperty("hinge").objectReferenceValue = hinge;
        doorData.FindProperty("openAngle").floatValue = 95f;
        doorData.FindProperty("animationSpeed").floatValue = 5f;
        doorData.FindProperty("locked").boolValue = false;
        doorData.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, FreeDoorPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FreeDoorPath);
        if (selectAsset) { Selection.activeObject = prefab; EditorGUIUtility.PingObject(prefab); }
        Debug.Log("Built Door_FreeOpen. Put it in a doorway for an animated door that opens and closes without a key.", prefab);
    }

    static void AssignMaterial(Renderer renderer, string materialName)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/{materialName}.mat");
        if (renderer && material) renderer.sharedMaterial = material;
    }
}
