using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>One-click setup for using the existing Terrain motel as the single-scene game start.</summary>
public static class TerrainMainSceneSetup
{
    const string ScenePath = "Assets/Scenes/Terrain.unity";
    const string Prefabs = "Assets/PreFabs/GameSystems/";
    const string RootName = "LAST VACANCY - Story Start";

    [MenuItem("Tools/Game Systems/Setup Terrain as Main Game Scene")]
    public static void Setup()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Stop Play Mode", "Stop Play Mode before setting up the Terrain scene.", "OK");
            return;
        }

        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        var existingRoot = GameObject.Find(RootName);
        if (existingRoot) Object.DestroyImmediate(existingRoot);

        var oldPlayer = GameObject.FindGameObjectWithTag("Player");
        Vector3 oldPosition = oldPlayer ? oldPlayer.transform.position : new Vector3(180.93f, 53.92f, 75.75f);
        Quaternion oldRotation = oldPlayer ? oldPlayer.transform.rotation : Quaternion.identity;
        if (oldPlayer) oldPlayer.SetActive(false);

        // The Terrain scene's old third-person camera rig looks down from the motel edge.
        // The project's FPS prefab supplies its own first-person camera, HUD, interaction and loadout systems.
        foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            if (!camera.transform.GetComponentInParent<PlayerHealth>()) Object.DestroyImmediate(camera.gameObject);
        var followCamera = GameObject.Find("PlayerFollowCamera");
        if (followCamera) Object.DestroyImmediate(followCamera);
        if (oldPlayer) Object.DestroyImmediate(oldPlayer);

        var content = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(content, scene);

        var openingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "MotelOpeningKit.prefab");
        GameObject opening = null;
        if (openingPrefab)
        {
            opening = (GameObject)PrefabUtility.InstantiatePrefab(openingPrefab, scene);
            opening.name = "Opening - car, ringing phone, reception and key";
            opening.transform.SetPositionAndRotation(oldPosition + new Vector3(0f, 0f, 4f), Quaternion.identity);
        }

        Vector3 spawnPosition = oldPosition;
        if (opening)
        {
            var counter = opening.transform.Find("ReceptionCounterAndPhone");
            var markerInKit = opening.transform.Find("PlayerStartPoint");
            if (markerInKit) markerInKit.gameObject.SetActive(false);
            spawnPosition = opening.transform.position + new Vector3(-2.15f, 0f, -.4f);
        }
        // Place the capsule on the walkable surface under the existing spawn point when its colliders are available.
        if (Physics.Raycast(oldPosition + Vector3.up * 20f, Vector3.down, out var hit, 80f, ~0, QueryTriggerInteraction.Ignore))
            spawnPosition.y = hit.point.y + .03f;
        else spawnPosition.y = oldPosition.y;

        var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "FPS_PlayerSystems.prefab");
        if (!playerPrefab)
        {
            Debug.LogError("Terrain setup stopped: FPS_PlayerSystems.prefab is missing.");
            Object.DestroyImmediate(content);
            return;
        }
        var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
        player.name = "Player - FPS Story Loadout";
        player.transform.SetPositionAndRotation(spawnPosition, Quaternion.Euler(0f, oldRotation.eulerAngles.y, 0f));

        var markerObject = new GameObject("PlayerStartMarker - Motel Arrival");
        markerObject.transform.SetParent(content.transform, false);
        markerObject.transform.SetPositionAndRotation(spawnPosition, player.transform.rotation);
        var marker = markerObject.AddComponent<PlayerStartMarker>();

        var managerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "GameSessionManager.prefab");
        GameObject manager = Object.FindFirstObjectByType<GameSessionManager>()?.gameObject;
        if (!manager && managerPrefab)
        {
            manager = (GameObject)PrefabUtility.InstantiatePrefab(managerPrefab, scene);
            manager.name = "Game Session - Terrain Main Scene";
        }
        if (!manager)
        {
            manager = new GameObject("Game Session - Terrain Main Scene");
            manager.AddComponent<GameSessionManager>();
            manager.AddComponent<GameObjectiveSystem>();
            manager.AddComponent<GameAudioDirector>();
            manager.AddComponent<EnemyPopulationSettings>();
        }

        var intro = manager.GetComponent<MotelIntroSequence>();
        if (!intro) intro = manager.AddComponent<MotelIntroSequence>();
        var managerSo = new SerializedObject(manager.GetComponent<GameSessionManager>());
        managerSo.FindProperty("player").objectReferenceValue = player.transform;
        managerSo.FindProperty("showTitleOnStart").boolValue = true;
        managerSo.FindProperty("introSequence").objectReferenceValue = intro;
        managerSo.FindProperty("playerStartMarker").objectReferenceValue = marker;
        managerSo.ApplyModifiedPropertiesWithoutUndo();

        // Keep existing dev scenes available while making Terrain the first playable scene.
        var buildScenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
        buildScenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = buildScenes.ToArray();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = manager;
        EditorUtility.DisplayDialog("Terrain Main Scene Ready",
            "Terrain is now the first build scene. It has the title screen, an FPS player, a saved car arrival point, objective/audio systems, and the reception phone/key opening beat. The existing motel environment and enemy objects were preserved. Add the remaining room/hallway/ending triggers as their areas are authored.", "OK");
        Debug.Log("TERRAIN_MAIN_SCENE_READY: Terrain is build scene 0; FPS story player and motel opening kit installed.");
    }
}
