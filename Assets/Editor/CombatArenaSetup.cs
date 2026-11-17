#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Creates a ready-to-play loadout and TVHead combat test scene.</summary>
public static class CombatArenaSetup
{
    const string ScenePath = "Assets/Scenes/CombatArena.unity";
    const string PlayerPath = "Assets/PreFabs/GameSystems/FPS_PlayerSystems.prefab";
    const string SessionPath = "Assets/PreFabs/GameSystems/GameSessionManager.prefab";
    const string EnemyPath = "Assets/PreFabs/TVHead_enemy.prefab";
    const string MagazinePath = "Assets/PreFabs/GameSystems/ShotgunAmmoPickup.prefab";
    const string BatteryPath = "Assets/PreFabs/GameSystems/BatteryPickup.prefab";
    const string MaterialFolder = "Assets/PreFabs/GameSystems/Materials";

    [MenuItem("Tools/FPS/Create Combat Arena Test Scene")]
    public static void Create()
    {
        var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath);
        var enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPath);
        if (!playerPrefab || !enemyPrefab) throw new InvalidOperationException("Create FPS_PlayerSystems and TVHead_enemy prefabs first.");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "CombatArena";
        var floor = MakeMaterial("Arena_Floor", new Color(.16f, .19f, .22f));
        var wall = MakeMaterial("Arena_Wall", new Color(.22f, .25f, .28f));
        var accent = MakeMaterial("Arena_Accent", new Color(.67f, .23f, .13f));
        var metal = MakeMaterial("Arena_Metal", new Color(.12f, .15f, .17f));
        var wood = MakeMaterial("Arena_Wood", new Color(.26f, .12f, .065f));
        var lamp = MakeMaterial("Arena_Lamp", new Color(1f, .72f, .28f));
        var pickupsRoot = new GameObject("Starting Loadout - Table");

        // One continuous walkable floor runs from the entry room through the arena.
        Cube("Arena Floor", new Vector3(0, -.25f, 12), new Vector3(38, .5f, 40), floor);
        BuildStartRoom(wall, accent, wood, metal, pickupsRoot.transform);
        BuildArena(wall, accent, metal, wood);
        MakePrimitive("Ceiling Light - Start", PrimitiveType.Cube, new Vector3(0, 4.25f, 0), new Vector3(2.1f, .12f, .35f), lamp);
        MakePrimitive("Arena Light - Center", PrimitiveType.Cube, new Vector3(0, 6.5f, 20), new Vector3(4f, .14f, .35f), lamp);
        var lightGo = new GameObject("Directional Light");
        var sun = lightGo.AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.0f;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
        player.name = "Player - Combat Test (No Starting Gear)";
        player.transform.SetPositionAndRotation(new Vector3(0, 0, -2.2f), Quaternion.identity);
        var weapons = player.GetComponent<WeaponSystem>();
        if (weapons)
        {
            var so = new SerializedObject(weapons);
            so.FindProperty("startWithPistol").boolValue = false;
            so.FindProperty("startWithShotgun").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(weapons);
        }
        var flashlight = player.GetComponentInChildren<FlashlightSystem>(true);
        if (flashlight)
        {
            var so = new SerializedObject(flashlight);
            so.FindProperty("startOwned").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(flashlight);
        }

        var sessionPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SessionPath);
        if (sessionPrefab)
        {
            var session = (GameObject)PrefabUtility.InstantiatePrefab(sessionPrefab);
            session.name = "Game Session - Combat Test";
            var manager = session.GetComponent<GameSessionManager>();
            if (manager)
            {
                var so = new SerializedObject(manager);
                so.FindProperty("player").objectReferenceValue = player.transform;
                so.FindProperty("showTitleOnStart").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(manager);
            }
        }

        AddMagazinePickups(pickupsRoot.transform);
        BuildFlashlightPickup(pickupsRoot.transform, metal, lamp, wood);
        CreateWaveSpawner(enemyPrefab);
        BakeNavMesh();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Debug.Log("COMBAT_ARENA_READY: room-to-arena test scene saved. Starting player has no pistol, shotgun, or flashlight. Eight magazine pickups provide 64 reserve shells. TVHeads spawn in groups of five and wait until the active group is eliminated.");
        EditorUtility.DisplayDialog("Combat Arena Ready", "Created and opened Scenes/CombatArena.unity. The player starts empty in the supply room; pick up the shotgun and flashlight and take the eight magazines before entering the TVHead arena. Waves are capped at five and wait for the full group to be defeated.", "OK");
    }

    static void BuildStartRoom(Material wall, Material accent, Material wood, Material metal, Transform loadoutRoot)
    {
        // 8 x 8 supply room; a centered doorway opens into the combat corridor.
        Cube("Supply Room - Left Wall", new Vector3(-4, 2, 0), new Vector3(.35f, 4, 8), wall);
        Cube("Supply Room - Right Wall", new Vector3(4, 2, 0), new Vector3(.35f, 4, 8), wall);
        Cube("Supply Room - Back Wall", new Vector3(0, 2, -4), new Vector3(8, 4, .35f), wall);
        Cube("Supply Room - Front Left", new Vector3(-2.65f, 2, 4), new Vector3(2.7f, 4, .35f), wall);
        Cube("Supply Room - Front Right", new Vector3(2.65f, 2, 4), new Vector3(2.7f, 4, .35f), wall);
        Cube("Supply Room - Door Header", new Vector3(0, 3.55f, 4), new Vector3(2.6f, .9f, .35f), accent);
        Cube("Supply Room - Ceiling", new Vector3(0, 4.15f, 0), new Vector3(8.3f, .3f, 8.3f), wall);

        Cube("Supply Table Top", new Vector3(0, 1f, .65f), new Vector3(3.5f, .18f, 1.65f), wood);
        foreach (float x in new[] { -1.5f, 1.5f })
            foreach (float z in new[] { .05f, 1.25f })
                Cube("Supply Table Leg", new Vector3(x, .48f, z), new Vector3(.16f, .95f, .16f), metal);

        // A readable placeholder shotgun pickup sits in the middle of the table.
        var shotgun = new GameObject("Pickup - Shotgun"); shotgun.transform.SetParent(loadoutRoot, false);
        shotgun.transform.position = new Vector3(0, 1.22f, .55f); shotgun.transform.rotation = Quaternion.Euler(0, 0, 90);
        shotgun.AddComponent<BoxCollider>().size = new Vector3(.38f, .5f, 1.35f);
        SetPickupKind(shotgun.AddComponent<PickupInteractable>(), 4);
        MakeChildCube(shotgun.transform, "Wood Stock", new Vector3(0, 0, -.42f), new Vector3(.24f, .29f, .58f), wood);
        MakeChildCube(shotgun.transform, "Receiver", new Vector3(0, 0, .02f), new Vector3(.25f, .31f, .34f), metal);
        MakeChildCube(shotgun.transform, "Pump Grip", new Vector3(0, 0, .29f), new Vector3(.28f, .2f, .3f), wood);
        MakeChildCube(shotgun.transform, "Barrel", new Vector3(0, 0, .66f), new Vector3(.13f, .13f, .72f), metal);
        MakeChildCube(shotgun.transform, "Sight", new Vector3(0, .13f, .65f), new Vector3(.07f, .08f, .09f), accent);

        var entry = new GameObject("SUPPLY ROOM  /  PICK UP YOUR KIT");
        var label = entry.AddComponent<TextMesh>(); label.text = "SUPPLY ROOM\nPICK UP YOUR KIT"; label.anchor = TextAnchor.MiddleCenter; label.alignment = TextAlignment.Center; label.fontSize = 44; label.characterSize = .085f; label.color = new Color(.92f, .78f, .49f);
        entry.transform.position = new Vector3(0, 2.55f, 3.78f); entry.transform.rotation = Quaternion.identity;
    }

    static void BuildArena(Material wall, Material accent, Material metal, Material wood)
    {
        // Corridor is open at the far end and widens into an arena.
        Cube("Corridor Left Rail", new Vector3(-3.5f, 1.6f, 7), new Vector3(.3f, 3.2f, 6), wall);
        Cube("Corridor Right Rail", new Vector3(3.5f, 1.6f, 7), new Vector3(.3f, 3.2f, 6), wall);
        Cube("Arena Left Boundary", new Vector3(-18.7f, 3f, 19), new Vector3(.6f, 6f, 22), wall);
        Cube("Arena Right Boundary", new Vector3(18.7f, 3f, 19), new Vector3(.6f, 6f, 22), wall);
        Cube("Arena Rear Boundary", new Vector3(0, 3f, 29.8f), new Vector3(38f, 6f, .6f), wall);
        Cube("Arena Back Accent", new Vector3(0, 2f, 29.45f), new Vector3(8f, .24f, .08f), accent);

        // Staggered waist-high cover creates lanes and room to circle enemies.
        Cube("Cover - West", new Vector3(-10, .75f, 16), new Vector3(4.2f, 1.5f, 1.0f), metal);
        Cube("Cover - North West", new Vector3(-6.8f, .75f, 23), new Vector3(1.2f, 1.5f, 4.6f), wood);
        Cube("Cover - East", new Vector3(10, .75f, 18), new Vector3(4.0f, 1.5f, 1.2f), wood);
        Cube("Cover - North East", new Vector3(6.5f, .75f, 25), new Vector3(4.5f, 1.5f, 1.0f), metal);
        Cube("Cover - Center", new Vector3(0, .55f, 21), new Vector3(2.2f, 1.1f, 1.3f), accent);
        // Colored inlaid strip marks the start of the encounter zone.
        Cube("Arena Entry Stripe", new Vector3(0, .012f, 12.5f), new Vector3(7f, .025f, .18f), accent);
    }

    static void AddMagazinePickups(Transform root)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MagazinePath);
        if (!prefab) return;
        for (int i = 0; i < 8; i++)
        {
            var pickup = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            pickup.name = $"Shotgun Magazine {i + 1:00} (8 shells)";
            pickup.transform.SetParent(root, true);
            pickup.transform.position = new Vector3(-1.15f + (i % 4) * .76f, 1.2f, 1.12f + (i / 4) * .55f);
        }
    }

    static void BuildFlashlightPickup(Transform root, Material body, Material glass, Material grip)
    {
        var go = new GameObject("Pickup - Flashlight"); go.transform.SetParent(root, false); go.transform.position = new Vector3(1.1f, 1.24f, .12f); go.transform.rotation = Quaternion.Euler(0, 0, 90);
        go.AddComponent<BoxCollider>().size = new Vector3(.32f, .28f, .78f);
        SetPickupKind(go.AddComponent<PickupInteractable>(), 5);
        var tube = MakeChildPrimitive(go.transform, "Flashlight Body", PrimitiveType.Cylinder, new Vector3(0, 0, 0), new Vector3(.14f, .3f, .14f), body); tube.transform.localRotation = Quaternion.Euler(90, 0, 0);
        MakeChildPrimitive(go.transform, "Lens", PrimitiveType.Cylinder, new Vector3(0, 0, .3f), new Vector3(.19f, .06f, .19f), glass).transform.localRotation = Quaternion.Euler(90, 0, 0);
        MakeChildCube(go.transform, "Grip", new Vector3(0, -.12f, -.05f), new Vector3(.17f, .1f, .28f), grip);
    }

    static void CreateWaveSpawner(GameObject enemyPrefab)
    {
        var root = new GameObject("TVHead Wave Spawner (Max 5; next wave after clear)");
        var trigger = root.AddComponent<BoxCollider>(); trigger.isTrigger = true; trigger.size = new Vector3(7, 4, 2); root.transform.position = new Vector3(0, 2, 12.4f);
        var spawner = root.AddComponent<TVHeadWaveSpawner>();
        var so = new SerializedObject(spawner);
        so.FindProperty("enemyPrefab").objectReferenceValue = enemyPrefab;
        so.FindProperty("enemiesPerWave").intValue = 5;
        so.FindProperty("spawnInterval").floatValue = .65f;
        so.FindProperty("batteryPickupPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(BatteryPath);
        so.FindProperty("batteryDropChance").floatValue = .25f;
        so.FindProperty("startOnPlayerEnter").boolValue = true;
        Transform[] points = new Transform[8];
        Vector3[] positions = { new Vector3(-13,0,16), new Vector3(-7,0,18), new Vector3(0,0,16), new Vector3(8,0,16), new Vector3(14,0,19), new Vector3(-12,0,25), new Vector3(2,0,26), new Vector3(12,0,25) };
        for (int i = 0; i < points.Length; i++) { var point = new GameObject($"Spawn Point {i + 1:00}").transform; point.SetParent(root.transform); point.position = positions[i]; points[i] = point; }
        var array = so.FindProperty("spawnPoints"); array.arraySize = points.Length;
        for (int i = 0; i < points.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = points[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void BakeNavMesh()
    {
        // Use the installed AI Navigation package when present; the arena remains editable if it is not.
        Type surfaceType = Type.GetType("Unity.AI.Navigation.NavMeshSurface, Unity.AI.Navigation");
        if (surfaceType == null) { Debug.LogWarning("Combat arena created without a baked NavMesh: AI Navigation NavMeshSurface was not found. Add/bake a NavMeshSurface on the arena floor before testing TVHead pursuit."); return; }
        var nav = new GameObject("Arena NavMesh");
        var surface = nav.AddComponent(surfaceType);
        var build = surfaceType.GetMethod("BuildNavMesh", BindingFlags.Instance | BindingFlags.Public);
        if (build == null) { Debug.LogWarning("NavMeshSurface.BuildNavMesh was not found; bake navigation from the Inspector."); return; }
        build.Invoke(surface, null);
    }

    static Material MakeMaterial(string name, Color color)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color); else if (mat.HasProperty("_Color")) mat.color = color;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static GameObject MakePrimitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
    {
        var go = GameObject.CreatePrimitive(type); go.name = name; go.transform.position = position; go.transform.localScale = scale;
        var renderer = go.GetComponent<Renderer>(); if (renderer) renderer.sharedMaterial = material;
        return go;
    }
    static GameObject Cube(string name, Vector3 position, Vector3 scale, Material material) => MakePrimitive(name, PrimitiveType.Cube, position, scale, material);
    static GameObject MakeChildPrimitive(Transform parent, string name, PrimitiveType type, Vector3 localPosition, Vector3 localScale, Material material)
    { var go = MakePrimitive(name, type, Vector3.zero, localScale, material); go.transform.SetParent(parent, false); go.transform.localPosition = localPosition; return go; }
    static void MakeChildCube(Transform parent, string name, Vector3 localPosition, Vector3 localScale, Material material) => MakeChildPrimitive(parent, name, PrimitiveType.Cube, localPosition, localScale, material);
    static void SetPickupKind(PickupInteractable pickup, int kind) { var so = new SerializedObject(pickup); so.FindProperty("kind").enumValueIndex = kind; so.ApplyModifiedPropertiesWithoutUndo(); }
    static void AddSceneToBuildSettings(string path)
    {
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var item in scenes) if (item.path == path) return;
        scenes.Add(new EditorBuildSettingsScene(path, true)); EditorBuildSettings.scenes = scenes.ToArray();
    }
}
#endif
