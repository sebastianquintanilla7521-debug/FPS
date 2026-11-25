using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>Builds optional, designer-editable narrative, audio and level-prop prefabs.</summary>
[InitializeOnLoad]
public static class GameFrameworkPrefabBuilder
{
    const string Root = "Assets/PreFabs/GameSystems";
    const string Materials = Root + "/Materials";
    const string ManagerPath = Root + "/GameSessionManager.prefab";
    const int BuilderVersion = 3;

    static GameFrameworkPrefabBuilder()
    {
        EditorApplication.delayCall += BuildOnceAfterImport;
    }

    static void BuildOnceAfterImport()
    {
        if (EditorPrefs.GetInt("LastVacancyAdditionalPrefabsVersion", 0) >= BuilderVersion) return;
        try
        {
            UpdateManagerPrefab();
            EditorPrefs.SetInt("LastVacancyAdditionalPrefabsVersion", BuilderVersion);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    [MenuItem("Tools/Game Framework/Build Additional Prefabs")]
    public static void BuildPrefabs()
    {
        EnsureFolder("Assets/PreFabs", "GameSystems");
        EnsureFolder(Root, "Materials");
        UpdateManagerPrefab();
        UpdateEnemyPrefabs();
        BuildObjectiveTrigger();
        BuildStoryActionTrigger();
        BuildEndTrigger();
        BuildDeathBoundary();
        BuildPlayerCollisionBoundary();
        BuildWaterVolume();
        BuildDrawer();
        BuildPhysicsCrate();
        BuildDestructibleCrate();
        BuildRadio();
        BuildPistolFallbackTrigger();
        BuildMimicEncounterTriggers();
        BuildRobotPlaceholder();
        BuildRoomLightSwitch();
        BuildIntroSequenceMarker();
        BuildOpeningKit();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Game framework prefabs built. Drag them from Assets/PreFabs/GameSystems and assign audio clips in the Inspector.");
    }

    [MenuItem("Tools/Level Design/Add Generated Destructible to Selected")]
    static void AddDestructibleToSelection()
    {
        foreach (var go in Selection.gameObjects)
        {
            Undo.RegisterCompleteObjectUndo(go, "Add generated destructible");
            if (!go.GetComponent<Collider>()) Undo.AddComponent<BoxCollider>(go);
            if (!go.GetComponent<GeneratedDestructible>()) Undo.AddComponent<GeneratedDestructible>(go);
            EditorUtility.SetDirty(go);
        }
    }

    [MenuItem("Tools/Level Design/Add Generated Physics to Selected")]
    static void AddPhysicsToSelection()
    {
        foreach (var go in Selection.gameObjects)
        {
            Undo.RegisterCompleteObjectUndo(go, "Add generated physics prop");
            if (!go.GetComponent<Collider>()) Undo.AddComponent<BoxCollider>(go);
            if (!go.GetComponent<Rigidbody>()) Undo.AddComponent<Rigidbody>(go);
            if (!go.GetComponent<PhysicsProp>()) Undo.AddComponent<PhysicsProp>(go);
            EditorUtility.SetDirty(go);
        }
    }

    [MenuItem("Tools/Level Design/Create Player Death Boundary")]
    static void CreateDeathBoundaryInScene()
    {
        var go = new GameObject("Death Boundary - adjust BoxCollider size");
        var box = go.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(30f, 2f, 30f);
        go.AddComponent<DeathBoundaryVolume>();
        PlaceAtScenePivot(go);
    }

    [MenuItem("Tools/Level Design/Create Player Collision Boundary")]
    static void CreateCollisionBoundaryInScene()
    {
        var go = new GameObject("Player Bounds - adjust BoxCollider size");
        var box = go.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(60f, 20f, 60f);
        go.AddComponent<PlayerCollisionBoundary>();
        PlaceAtScenePivot(go);
    }

    [MenuItem("Tools/Level Design/Create Motel Opening Kit")]
    static void CreateOpeningKitInScene()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/MotelOpeningKit.prefab");
        if (!prefab) { EditorUtility.DisplayDialog("Run the builder first", "Use Tools > Game Framework > Build Additional Prefabs, then place the opening kit.", "OK"); return; }
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        Undo.RegisterCreatedObjectUndo(instance, "Create motel opening kit");
        PlaceAtScenePivot(instance);
    }

    static void UpdateManagerPrefab()
    {
        var root = PrefabUtility.LoadPrefabContents(ManagerPath);
        try
        {
            if (!root.GetComponent<GameObjectiveSystem>()) root.AddComponent<GameObjectiveSystem>();
            if (!root.GetComponent<MotelDayNightCycle>()) root.AddComponent<MotelDayNightCycle>();
            var audio = root.GetComponent<GameAudioDirector>();
            if (!audio) audio = root.AddComponent<GameAudioDirector>();
            var so = new SerializedObject(audio);
            var cues = so.FindProperty("cues");
            int count = Enum.GetValues(typeof(GameAudioCue)).Length;
            cues.arraySize = count;
            for (int i = 0; i < count; i++)
            {
                var entry = cues.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("cue").enumValueIndex = i;
                entry.FindPropertyRelative("volume").floatValue = .8f;
                entry.FindPropertyRelative("minimumPitch").floatValue = .95f;
                entry.FindPropertyRelative("maximumPitch").floatValue = 1.05f;
                entry.FindPropertyRelative("spatialBlend").floatValue = i <= (int)GameAudioCue.UIConfirm ? 0f : 1f;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, ManagerPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void UpdateEnemyPrefabs()
    {
        string[] paths = { "Assets/PreFabs/TVHead_enemy.prefab", Root+"/Enemy_Graybox.prefab", Root+"/Enemy_RotaryStalker.prefab", Root+"/Enemy_WallSpider.prefab", Root+"/Enemy_Spiderling.prefab" };
        foreach (var path in paths)
        {
            if (!File.Exists(path)) continue;
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (!root.GetComponent<EnemyAudioProfile>()) root.AddComponent<EnemyAudioProfile>();
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }

    static void BuildObjectiveTrigger()
    {
        var root = new GameObject("ObjectiveTrigger");
        var box = root.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(5f, 3f, 5f);
        root.AddComponent<ObjectiveTrigger>(); SavePrefab(root, "ObjectiveTrigger");
    }

    static void BuildEndTrigger()
    {
        var root = new GameObject("EndingTrigger");
        var box = root.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(4f, 3f, 2f);
        root.AddComponent<EndScreenTrigger>(); SavePrefab(root, "EndingTrigger");
    }

    static void BuildStoryActionTrigger()
    {
        var root = new GameObject("StoryActionTrigger");
        var box = root.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(4f, 3f, 4f);
        root.AddComponent<StoryActionTrigger>(); SavePrefab(root, "StoryActionTrigger");
    }

    static void BuildPistolFallbackTrigger()
    {
        var root = new GameObject("PistolFallbackTrigger");
        var box = root.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(5f, 3f, 5f);
        root.AddComponent<ConditionalPistolPickupSpawner>(); SavePrefab(root, "PistolFallbackTrigger");
    }

    static void BuildMimicEncounterTriggers()
    {
        var root = new GameObject("MotelTVMimicEncounter");
        var box = root.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(8f, 3f, 8f);
        root.AddComponent<MotelMimicDirector>(); SavePrefab(root, "MotelMimicEncounter");

        var safe = new GameObject("MotelMimicSafeRoomTrigger");
        var safeBox = safe.AddComponent<BoxCollider>(); safeBox.isTrigger = true; safeBox.size = new Vector3(4f, 3f, 4f);
        safe.AddComponent<MotelMimicSafeRoomTrigger>(); SavePrefab(safe, "MotelMimicSafeRoomTrigger");

        var robot = new GameObject("MotelRoofRobotTrigger");
        var robotBox = robot.AddComponent<BoxCollider>(); robotBox.isTrigger = true; robotBox.size = new Vector3(8f, 4f, 8f);
        robot.AddComponent<MotelRoofRobotEncounter>(); SavePrefab(robot, "MotelRoofRobotTrigger");
    }

    static void BuildIntroSequenceMarker()
    {
        var root = new GameObject("MotelIntroSequence");
        root.AddComponent<MotelIntroSequence>(); SavePrefab(root, "MotelIntroSequence");
    }

    static void BuildRobotPlaceholder()
    {
        var root = new GameObject("Enemy_MotelRoofRobot");
        Cube("RobotBody", new Vector3(1.5f, 2.3f, .9f), new Color(.28f, .31f, .32f), root.transform, new Vector3(0f, 2.4f, 0f));
        var head = Cube("RobotHead", new Vector3(1.2f, .8f, .85f), new Color(.18f, .2f, .21f), root.transform, new Vector3(0f, 4f, .08f));
        var face = new GameObject("FaceLaserOrigin").transform; face.SetParent(head.transform, false); face.localPosition = new Vector3(0f, 0f, .55f);
        Cube("RobotArm_L", new Vector3(.42f, 2.5f, .46f), new Color(.24f, .26f, .27f), root.transform, new Vector3(-1.05f, 2.7f, 0f));
        Cube("RobotArm_R", new Vector3(.42f, 2.5f, .46f), new Color(.24f, .26f, .27f), root.transform, new Vector3(1.05f, 2.7f, 0f));
        Cube("RobotLeg_L", new Vector3(.48f, 2f, .55f), new Color(.14f, .16f, .17f), root.transform, new Vector3(-.48f, 1f, 0f));
        Cube("RobotLeg_R", new Vector3(.48f, 2f, .55f), new Color(.14f, .16f, .17f), root.transform, new Vector3(.48f, 1f, 0f));
        var screen = head.GetComponent<Renderer>().sharedMaterial; if (screen && screen.HasProperty("_EmissionColor")) { screen.EnableKeyword("_EMISSION"); screen.SetColor("_EmissionColor", new Color(1f,.22f,.08f)*2f); }
        var health = root.AddComponent<EnemyHealth>(); health.ConfigureBatteryDrop(null, 0f);
        var line = root.AddComponent<LineRenderer>(); line.useWorldSpace = true; line.positionCount = 2; line.enabled = false; line.startWidth = .12f; line.endWidth = .06f; line.material = GetMaterial("Robot_Laser", new Color(1f,.12f,.04f));
        var laser = root.AddComponent<RobotFaceLaser>(); var so = new SerializedObject(laser); so.FindProperty("faceOrigin").objectReferenceValue = face; so.FindProperty("beam").objectReferenceValue = line; so.FindProperty("health").objectReferenceValue = health; so.ApplyModifiedPropertiesWithoutUndo();
        SavePrefab(root, "Enemy_MotelRoofRobot");
    }

    static void BuildRoomLightSwitch()
    {
        var root = GameObject.CreatePrimitive(PrimitiveType.Cube); root.name = "RoomLightSwitch"; root.transform.localScale = new Vector3(.15f,.22f,.06f);
        root.GetComponent<Renderer>().sharedMaterial = GetMaterial("LightSwitch", new Color(.76f,.69f,.48f));
        root.AddComponent<LightSwitchInteractable>(); SavePrefab(root, "RoomLightSwitch");
    }

    static void BuildDeathBoundary()
    {
        var root = new GameObject("DeathBoundary");
        var box = root.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(30f, 2f, 30f);
        root.AddComponent<DeathBoundaryVolume>(); SavePrefab(root, "DeathBoundary");
    }

    static void BuildPlayerCollisionBoundary()
    {
        var root = new GameObject("PlayerCollisionBoundary");
        var box = root.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(60f, 20f, 60f);
        root.AddComponent<PlayerCollisionBoundary>(); SavePrefab(root, "PlayerCollisionBoundary");
    }

    static void BuildWaterVolume()
    {
        var root = new GameObject("Optional_WaterVolume");
        var box = root.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(12f, 2f, 12f);
        var water = root.AddComponent<PlayerWaterVolume>();
        var surface = new GameObject("WaterSurfaceReference").transform; surface.SetParent(root.transform, false); surface.localPosition = Vector3.up;
        var so = new SerializedObject(water); so.FindProperty("waterSurface").objectReferenceValue = surface; so.ApplyModifiedPropertiesWithoutUndo();
        SavePrefab(root, "Optional_WaterVolume");
    }

    static void BuildDrawer()
    {
        var root = GameObject.CreatePrimitive(PrimitiveType.Cube); root.name = "Drawer_Cabinet";
        root.transform.localScale = new Vector3(1.15f, .95f, .65f); root.GetComponent<Renderer>().sharedMaterial = GetMaterial("Cabinet_Walnut", new Color(.25f,.15f,.1f));
        var tray = Cube("Drawer_Tray", new Vector3(.85f,.18f,.38f), new Color(.35f,.23f,.15f), root.transform, new Vector3(0f,.16f,.25f)); RemoveCollider(tray);
        var front = Cube("Drawer_Front", new Vector3(.92f,.28f,.08f), new Color(.38f,.24f,.14f), root.transform, new Vector3(0f,.16f,.32f)); RemoveCollider(front);
        var handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder); handle.name="Brass_Handle";handle.transform.SetParent(front.transform,false);handle.transform.localScale=new Vector3(.025f,.11f,.025f);handle.transform.localRotation=Quaternion.Euler(90f,0f,0f);handle.GetComponent<Renderer>().sharedMaterial=GetMaterial("Cabinet_Brass",new Color(.75f,.56f,.24f));RemoveCollider(handle);
        var drawer = root.AddComponent<DrawerInteractable>();
        var so = new SerializedObject(drawer); so.FindProperty("movingPart").objectReferenceValue=front.transform; so.FindProperty("openOffset").vector3Value=new Vector3(0f,0f,.36f); so.FindProperty("moveSpeed").floatValue=3.5f;
        var battery = AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/BatteryPickup.prefab");
        if(battery){var loot=(GameObject)PrefabUtility.InstantiatePrefab(battery);loot.name="Hidden_Battery_Loot";loot.transform.SetParent(front.transform,false);loot.transform.localPosition=new Vector3(0f,.14f,0f);so.FindProperty("revealWhenOpened").arraySize=1;so.FindProperty("revealWhenOpened").GetArrayElementAtIndex(0).objectReferenceValue=loot;}
        so.ApplyModifiedPropertiesWithoutUndo(); SavePrefab(root,"Drawer_Cabinet");
    }

    static void BuildPhysicsCrate()
    {
        var root=GameObject.CreatePrimitive(PrimitiveType.Cube);root.name="PhysicsProp_Crate";root.transform.localScale=new Vector3(.7f,.7f,.7f);root.GetComponent<Renderer>().sharedMaterial=GetMaterial("Physics_Crate",new Color(.34f,.22f,.12f));
        var body=root.AddComponent<Rigidbody>();body.mass=4f;root.AddComponent<PhysicsProp>();SavePrefab(root,"PhysicsProp_Crate");
    }

    static void BuildDestructibleCrate()
    {
        var root=GameObject.CreatePrimitive(PrimitiveType.Cube);root.name="Destructible_Crate";root.transform.localScale=new Vector3(1f,1f,1f);root.GetComponent<Renderer>().sharedMaterial=GetMaterial("Destructible_Crate",new Color(.46f,.28f,.12f));
        root.AddComponent<GeneratedDestructible>();SavePrefab(root,"Destructible_Crate");
    }

    static void BuildRadio()
    {
        var root=GameObject.CreatePrimitive(PrimitiveType.Cube);root.name="Radio_Interactable";root.transform.localScale=new Vector3(.38f,.18f,.24f);root.GetComponent<Renderer>().sharedMaterial=GetMaterial("Radio_Case",new Color(.22f,.23f,.21f));
        var speaker=GameObject.CreatePrimitive(PrimitiveType.Cylinder);speaker.name="Speaker";speaker.transform.SetParent(root.transform,false);speaker.transform.localScale=new Vector3(.12f,.018f,.12f);speaker.transform.localPosition=new Vector3(-.08f,.52f,0f);RemoveCollider(speaker);
        root.AddComponent<AudioSource>();root.AddComponent<RadioInteractable>();SavePrefab(root,"Radio_Interactable");
    }

    static void BuildOpeningKit()
    {
        var root = new GameObject("MotelOpeningKit");
        var car = new GameObject("StalledCarPlaceholder"); car.transform.SetParent(root.transform,false);
        Cube("Car_Body",new Vector3(2f,.55f,4f),new Color(.35f,.31f,.23f),car.transform,new Vector3(0f,.55f,0f));
        Cube("Car_Cabin",new Vector3(1.55f,.65f,1.7f),new Color(.18f,.22f,.22f),car.transform,new Vector3(0f,1.12f,-.18f));
        Cube("Car_Hood",new Vector3(1.8f,.18f,1f),new Color(.42f,.38f,.27f),car.transform,new Vector3(0f,.87f,1.28f));
        var spawn = new GameObject("PlayerStartPoint"); spawn.transform.SetParent(root.transform,false); spawn.transform.localPosition=new Vector3(0f,0f,-.35f); spawn.AddComponent<PlayerStartMarker>();

        var reception = new GameObject("ReceptionCounterAndPhone"); reception.transform.SetParent(root.transform,false); reception.transform.localPosition=new Vector3(0f,0f,9f);
        Cube("Counter",new Vector3(3.5f,1.15f,.8f),new Color(.25f,.16f,.12f),reception.transform,new Vector3(0f,.58f,0f));
        var phone=GameObject.CreatePrimitive(PrimitiveType.Cube);phone.name="RingingRotaryPhone";phone.transform.SetParent(reception.transform,false);phone.transform.localScale=new Vector3(.32f,.2f,.27f);phone.transform.localPosition=new Vector3(-.65f,1.28f,0f);phone.GetComponent<Renderer>().sharedMaterial=GetMaterial("Phone_Black",new Color(.08f,.075f,.07f));
        var source=phone.AddComponent<AudioSource>();source.spatialBlend=1f;source.maxDistance=12f;source.loop=true;
        var proximity=phone.AddComponent<SphereCollider>();proximity.isTrigger=true;proximity.radius=4.5f;phone.AddComponent<ProximityAudioTrigger>();
        var storySource=phone.AddComponent<AudioSource>();storySource.spatialBlend=.85f;storySource.maxDistance=16f;storySource.playOnAwake=false;
        var radio=phone.AddComponent<RadioInteractable>();

        var keyPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/KeyPickup.prefab");
        GameObject key=null;
        if(keyPrefab){key=(GameObject)PrefabUtility.InstantiatePrefab(keyPrefab);key.name="ReceptionRoomKey_WaitsForVoiceLine";key.transform.SetParent(root.transform,false);key.SetActive(false);}
        var keySpot=new GameObject("KeyCounterSpawn").transform;keySpot.SetParent(reception.transform,false);keySpot.localPosition=new Vector3(.72f,1.24f,.05f);
        var story=new GameObject("ReceptionStoryTrigger");story.transform.SetParent(root.transform,false);story.transform.localPosition=new Vector3(0f,1f,6.8f);
        var trigger=story.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.size=new Vector3(5f,3f,4f);
        var sequence=story.AddComponent<StorySequenceTrigger>();
        var seq=new SerializedObject(sequence);seq.FindProperty("objectiveOnEnterId").stringValue="InvestigatePhone";seq.FindProperty("voiceSource").objectReferenceValue=storySource;seq.FindProperty("subtitle").stringValue="I'm sorry, I had a bit of an emergency. You're free to go to your room.";seq.FindProperty("subtitleSeconds").floatValue=4.5f;seq.FindProperty("keyReward").objectReferenceValue=key;seq.FindProperty("keySpawnPoint").objectReferenceValue=keySpot;seq.FindProperty("nextObjectiveId").stringValue="CollectRoomKey";seq.FindProperty("nextObjective").stringValue="Pick up the glowing room key.";seq.ApplyModifiedPropertiesWithoutUndo();
        var radioSo=new SerializedObject(radio);radioSo.FindProperty("recording").objectReferenceValue=null;radioSo.FindProperty("transcript").stringValue="They stepped out, but left your room key for you.";radioSo.FindProperty("subtitleSeconds").floatValue=5f;radioSo.FindProperty("audioOutput").objectReferenceValue=storySource;radioSo.ApplyModifiedPropertiesWithoutUndo();
        if(key)
        {
            var relay=key.GetComponent<ObjectiveRelay>();if(!relay)relay=key.AddComponent<ObjectiveRelay>();
            var rso=new SerializedObject(relay);rso.FindProperty("completeId").stringValue="CollectRoomKey";rso.FindProperty("nextId").stringValue="FindRoom";rso.FindProperty("nextText").stringValue="Find your room.";rso.ApplyModifiedPropertiesWithoutUndo();
        }
        SavePrefab(root,"MotelOpeningKit");
    }

    static GameObject Cube(string name, Vector3 scale, Color color, Transform parent, Vector3 localPosition)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);go.transform.localScale=scale;go.transform.localPosition=localPosition;go.GetComponent<Renderer>().sharedMaterial=GetMaterial(name,color);return go;
    }
    static void RemoveCollider(GameObject go){var col=go.GetComponent<Collider>();if(col)UnityEngine.Object.DestroyImmediate(col);}
    static Material GetMaterial(string name,Color color)
    {
        string safe=name.Replace(" ","_");string path=Materials+"/"+safe+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");mat=new Material(shader);AssetDatabase.CreateAsset(mat,path);}
        mat.color=color;EditorUtility.SetDirty(mat);return mat;
    }
    static void SavePrefab(GameObject root,string name){PrefabUtility.SaveAsPrefabAsset(root,Root+"/"+name+".prefab");UnityEngine.Object.DestroyImmediate(root);}
    static void EnsureFolder(string parent,string name){if(!AssetDatabase.IsValidFolder(parent+"/"+name))AssetDatabase.CreateFolder(parent,name);}
    static void PlaceAtScenePivot(GameObject go){if(SceneView.lastActiveSceneView)go.transform.position=SceneView.lastActiveSceneView.pivot;Selection.activeGameObject=go;}
}
