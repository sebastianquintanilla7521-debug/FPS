using UnityEditor;
using UnityEngine;

/// <summary>Builds editable wash-up, sleep and cabinet placeholders for the motel room.</summary>
[InitializeOnLoad]
public static class MotelRoomInteractionPrefabBuilder
{
    const string Root = "Assets/PreFabs/GameSystems";
    const string Materials = Root + "/Materials";
    const string SinkPath = Root + "/Sink_WashFace.prefab";
    const string BedPath = Root + "/Bed_SleepObjective.prefab";
    const string CabinetPath = Root + "/CabinetDoors_Placeholder.prefab";

    static MotelRoomInteractionPrefabBuilder() { EditorApplication.delayCall += EnsurePrefabs; }

    static void EnsurePrefabs()
    {
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(SinkPath)) BuildSink(false);
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(BedPath)) BuildBed(false);
        else EnsureSleepSequence();
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(CabinetPath)) BuildCabinet(false);
    }

    [MenuItem("Tools/Level Design/Build Motel Room Interaction Prefabs")]
    public static void BuildAll()
    {
        BuildSink(false);
        BuildBed(false);
        BuildCabinet(false);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        var sink = AssetDatabase.LoadAssetAtPath<GameObject>(SinkPath);
        Selection.activeObject = sink;
        EditorGUIUtility.PingObject(sink);
        Debug.Log("Built motel room sink, bed, and cabinet-door placeholders. Drawer_Cabinet.prefab is already available in the same folder.");
    }

    static void BuildSink(bool selectAsset)
    {
        var root = new GameObject("Sink_WashFace");
        MakeCube(root.transform, "Vanity", new Vector3(0f, .42f, 0f), new Vector3(1.4f, .84f, .62f), new Color(.47f, .34f, .24f));
        MakeCube(root.transform, "Porcelain Counter", new Vector3(0f, .88f, 0f), new Vector3(1.52f, .12f, .7f), new Color(.78f, .76f, .69f));
        MakeCube(root.transform, "Basin", new Vector3(0f, .96f, .04f), new Vector3(.62f, .055f, .38f), new Color(.36f, .42f, .43f));
        MakeCube(root.transform, "Faucet Stem", new Vector3(0f, 1.12f, .24f), new Vector3(.08f, .32f, .08f), new Color(.55f, .58f, .57f));
        MakeCube(root.transform, "Faucet Spout", new Vector3(0f, 1.23f, .12f), new Vector3(.08f, .07f, .24f), new Color(.55f, .58f, .57f));

        var interact = root.AddComponent<BoxCollider>();
        interact.isTrigger = true;
        interact.center = new Vector3(0f, .95f, 0f);
        interact.size = new Vector3(1.65f, 1.55f, .85f);
        var action = root.AddComponent<StoryActionTrigger>();
        SetStoryAction(action, "FindRoom", "WashFace", "Sleep", "Go to bed.", "You wash your face and get ready for bed.", "RoomSinkUsed", "Wash face");
        Save(root, SinkPath, selectAsset);
    }

    static void BuildBed(bool selectAsset)
    {
        var root = new GameObject("Bed_SleepObjective");
        MakeCube(root.transform, "Walnut Bed Frame", new Vector3(0f, .26f, .05f), new Vector3(1.72f, .45f, 2.05f), new Color(.36f, .24f, .17f));
        MakeCube(root.transform, "Mattress", new Vector3(0f, .58f, .05f), new Vector3(1.62f, .32f, 1.96f), new Color(.68f, .66f, .59f));
        MakeCube(root.transform, "Blanket", new Vector3(0f, .78f, -.18f), new Vector3(1.54f, .12f, 1.25f), new Color(.35f, .39f, .37f));
        MakeCube(root.transform, "Pillow", new Vector3(0f, .79f, .72f), new Vector3(.7f, .16f, .42f), new Color(.83f, .8f, .72f));
        MakeCube(root.transform, "Headboard", new Vector3(0f, .8f, 1.04f), new Vector3(1.75f, 1.15f, .14f), new Color(.39f, .27f, .19f));

        var interact = root.AddComponent<BoxCollider>();
        interact.isTrigger = true;
        interact.center = new Vector3(0f, .8f, .05f);
        interact.size = new Vector3(1.9f, 1.7f, 2.2f);
        AddSleepInteraction(root);
        Save(root, BedPath, selectAsset);
    }

    static void EnsureSleepSequence()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BedPath);
        if (!prefab || prefab.GetComponent<MotelSleepSequence>()) return;
        var contents = PrefabUtility.LoadPrefabContents(BedPath);
        var oldAction = contents.GetComponent<StoryActionTrigger>();
        if (oldAction) Object.DestroyImmediate(oldAction);
        AddSleepInteraction(contents);
        PrefabUtility.SaveAsPrefabAsset(contents, BedPath);
        PrefabUtility.UnloadPrefabContents(contents);
    }

    static void AddSleepInteraction(GameObject root)
    {
        var sleepTarget = new GameObject("SleepCameraTarget").transform;
        sleepTarget.SetParent(root.transform, false);
        sleepTarget.localPosition = new Vector3(0f, 1.12f, .2f);
        sleepTarget.localRotation = Quaternion.Euler(12f, 0f, 0f);
        var wakePoint = new GameObject("WakeUpPoint").transform;
        wakePoint.SetParent(root.transform, false);
        wakePoint.localPosition = new Vector3(0f, 0f, -1.55f);
        wakePoint.localRotation = Quaternion.identity;
        var sleep = root.AddComponent<MotelSleepSequence>();
        var data = new SerializedObject(sleep);
        data.FindProperty("sleepCameraTarget").objectReferenceValue = sleepTarget;
        data.FindProperty("wakeUpPoint").objectReferenceValue = wakePoint;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    static void BuildCabinet(bool selectAsset)
    {
        var root = new GameObject("CabinetDoors_Placeholder");
        MakeCube(root.transform, "Walnut Cabinet Body", new Vector3(0f, .55f, 0f), new Vector3(1.05f, 1.1f, .52f), new Color(.34f, .24f, .17f));
        CreateCabinetDoor(root.transform, "Left Cabinet Door", -.26f, false);
        CreateCabinetDoor(root.transform, "Right Cabinet Door", .26f, true);
        Save(root, CabinetPath, selectAsset);
    }

    static void CreateCabinetDoor(Transform parent, string name, float x, bool right)
    {
        var hingeObject = new GameObject(name + " Hinge");
        var hinge = hingeObject.transform;
        hinge.SetParent(parent, false);
        hinge.localPosition = new Vector3(x, .55f, -.3f);

        var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = name;
        panel.transform.SetParent(hinge, false);
        panel.transform.localPosition = new Vector3(right ? -.24f : .24f, 0f, 0f);
        panel.transform.localScale = new Vector3(.48f, 1.04f, .08f);
        SetMaterial(panel.GetComponent<Renderer>(), "Cabinet_Walnut", new Color(.34f, .24f, .17f));

        var handle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        handle.name = "Brass Knob";
        handle.transform.SetParent(hinge, false);
        handle.transform.localPosition = new Vector3(right ? -.4f : .4f, 0f, -.07f);
        handle.transform.localScale = Vector3.one * .075f;
        Object.DestroyImmediate(handle.GetComponent<Collider>());
        SetMaterial(handle.GetComponent<Renderer>(), "Cabinet_Brass", new Color(.68f, .48f, .2f));

        var door = hingeObject.AddComponent<DoorInteractable>();
        var serializedDoor = new SerializedObject(door);
        serializedDoor.FindProperty("requiredKeyId").stringValue = string.Empty;
        serializedDoor.FindProperty("hinge").objectReferenceValue = hinge;
        serializedDoor.FindProperty("openAngle").floatValue = right ? -95f : 95f;
        serializedDoor.FindProperty("animationSpeed").floatValue = 6f;
        serializedDoor.FindProperty("locked").boolValue = false;
        serializedDoor.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetStoryAction(StoryActionTrigger action, string requiredObjective, string completesObjective, string startsObjective, string objectiveText, string subtitle, string saveFlag, string prompt)
    {
        var serialized = new SerializedObject(action);
        serialized.FindProperty("activation").enumValueIndex = (int)StoryActionTrigger.Activation.PlayerInteracts;
        serialized.FindProperty("requiredCompletedObjective").stringValue = requiredObjective;
        serialized.FindProperty("completesObjective").stringValue = completesObjective;
        serialized.FindProperty("startsObjective").stringValue = startsObjective;
        serialized.FindProperty("objectiveText").stringValue = objectiveText;
        serialized.FindProperty("subtitle").stringValue = subtitle;
        serialized.FindProperty("subtitleSeconds").floatValue = 2f;
        serialized.FindProperty("interactionPrompt").stringValue = prompt;
        serialized.FindProperty("onlyOnce").boolValue = true;
        serialized.FindProperty("saveFlagId").stringValue = saveFlag;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    static void MakeCube(Transform parent, string name, Vector3 position, Vector3 scale, Color color)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = position;
        cube.transform.localScale = scale;
        SetMaterial(cube.GetComponent<Renderer>(), name.Replace(' ', '_'), color);
    }

    static void SetMaterial(Renderer renderer, string name, Color color)
    {
        string path = Materials + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader) { name = name, color = color };
            AssetDatabase.CreateAsset(material, path);
        }
        if (renderer) renderer.sharedMaterial = material;
    }

    static void Save(GameObject root, string path, bool selectAsset)
    {
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (selectAsset) { Selection.activeObject = prefab; EditorGUIUtility.PingObject(prefab); }
    }
}
