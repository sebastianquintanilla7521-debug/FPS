using UnityEditor;
using UnityEngine;

/// <summary>Small editor helpers for repeatable graybox layout and linked doorway setup.</summary>
public static class LevelDesignerTools
{
    [MenuItem("Tools/Level Design/Create Encounter Volume")]
    static void CreateEncounter()
    {
        var go = new GameObject("EncounterVolume"); var box = go.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(8, 3, 8); go.AddComponent<EnemySpawnDirector>(); Undo.RegisterCreatedObjectUndo(go, "Create encounter volume"); Selection.activeGameObject = go;
    }
    [MenuItem("Tools/Level Design/Create 10x10 Graybox Room")]
    static void CreateRoom()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PreFabs/GameSystems/RoomBlockout_10x10.prefab");
        if (!prefab) { EditorUtility.DisplayDialog("Room prefab missing", "Run Tools > Game Systems > Build Placeholder Prefabs first.", "OK"); return; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab); Undo.RegisterCreatedObjectUndo(go, "Create graybox room");
        if (SceneView.lastActiveSceneView) go.transform.position = SceneView.lastActiveSceneView.pivot;
        Selection.activeGameObject = go;
    }
    [MenuItem("Tools/Level Design/Create Room Marker")]
    static void CreateRoomMarker()
    {
        var go = new GameObject("RoomMarker"); go.AddComponent<RoomDesignerMarker>(); Undo.RegisterCreatedObjectUndo(go, "Create room marker"); Selection.activeGameObject = go;
    }
    [MenuItem("Tools/Level Design/Auto Align Selected Door Pair")]
    static void AlignDoors()
    {
        var doors = Selection.gameObjects;
        if (doors.Length != 2 || !doors[0].GetComponent<LinkedRoomDoorway>() || !doors[1].GetComponent<LinkedRoomDoorway>()) { EditorUtility.DisplayDialog("Select two linked doorways", "Select exactly two LinkedRoomDoorway objects in the Hierarchy, then run this command.", "OK"); return; }
        Undo.RecordObjects(new Object[] { doors[0].transform, doors[1].transform }, "Align doorway pair");
        var a = doors[0].transform; var b = doors[1].transform;
        b.rotation = Quaternion.LookRotation(-a.forward, Vector3.up);
        SetupAnchor(doors[0], b); SetupAnchor(doors[1], a);
        var aDoor = doors[0].GetComponent<LinkedRoomDoorway>(); var bDoor = doors[1].GetComponent<LinkedRoomDoorway>();
        aDoor.LinkedDoorway = bDoor; bDoor.LinkedDoorway = aDoor;
        SetPortalSides(aDoor, PortalSide.A, PortalSide.B);
        SetPortalSides(bDoor, PortalSide.B, PortalSide.A);
        EditorUtility.SetDirty(aDoor); EditorUtility.SetDirty(bDoor);
    }
    static void SetPortalSides(LinkedRoomDoorway doorway, PortalSide from, PortalSide to)
    {
        var so = new SerializedObject(doorway);
        so.FindProperty("previewSourceSide").enumValueIndex = (int)from;
        so.FindProperty("previewDestinationSide").enumValueIndex = (int)to;
        so.FindProperty("teleportEntrySide").enumValueIndex = (int)from;
        so.FindProperty("teleportDestinationSide").enumValueIndex = (int)to;
        so.ApplyModifiedProperties();
    }
    static void SetupAnchor(GameObject source, Transform destination)
    {
        var root = source.transform; var anchor = root.Find("ArrivalAndViewAnchor");
        if (!anchor) { var go = new GameObject("ArrivalAndViewAnchor"); Undo.RegisterCreatedObjectUndo(go, "Create arrival anchor"); anchor = go.transform; anchor.SetParent(root); }
        anchor.position = destination.position - destination.forward * 1.5f; anchor.rotation = Quaternion.LookRotation(-destination.forward, Vector3.up);
        var so = new SerializedObject(source.GetComponent<LinkedRoomDoorway>());
        var anchorProp = so.FindProperty("arrivalAnchor"); if (anchorProp != null) anchorProp.objectReferenceValue = anchor;
        // Use the same continuous mapping for preview and travel. An explicit landing
        // anchor can be re-enabled by designers who deliberately want a room-side snap.
        so.FindProperty("landAtArrivalAnchor").boolValue = false; so.FindProperty("alignToArrivalRotation").boolValue = false; so.ApplyModifiedProperties();
    }
    [MenuItem("Tools/Level Design/Validate Selected Scene")]
    static void ValidateScene()
    {
        int missing = 0; foreach (var door in Object.FindObjectsByType<LinkedRoomDoorway>(FindObjectsSortMode.None)) if (!door.LinkedDoorway) { Debug.LogWarning($"{door.name} has no Linked Doorway assigned.", door); missing++; }
        foreach (var volume in Object.FindObjectsByType<EnemySpawnDirector>(FindObjectsSortMode.None)) if (!volume.GetComponent<Collider>().isTrigger) { Debug.LogWarning($"{volume.name} needs a trigger collider.", volume); missing++; }
        Debug.Log(missing == 0 ? "Level validation: no missing links or trigger setup issues found." : $"Level validation found {missing} setup issue(s). See warnings.");
    }
}
