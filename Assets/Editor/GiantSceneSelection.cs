using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class GiantSceneSelection
{
    [InitializeOnLoadMethod]
    static void WatchOpenScene()
    {
        EditorApplication.delayCall += RestoreMissingTrigger;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode)
                EditorApplication.delayCall += RestoreMissingTrigger;
        };
    }

    static void RestoreMissingTrigger()
    {
        LocateTrigger(false, false);
        LocateTrigger(false, true);
    }

    [MenuItem("Tools/FPS/Giant/Select Courtyard Trigger")]
    static void SelectCourtyardTrigger() => LocateTrigger(true, true);

    [MenuItem("Tools/FPS/Giant/Select Stairs Trigger")]
    static void SelectTrigger() => LocateTrigger(true, false);

    static void LocateTrigger(bool requested, bool courtyard)
    {
        var scene = SceneManager.GetSceneByPath("Assets/Scenes/Terrain.unity");
        if (!scene.isLoaded)
        {
            if (requested) Debug.LogWarning("Open the Terrain scene to select the giant stairs trigger.");
            return;
        }
        GiantStairsTrigger trigger = null;
        RooftopGiant giant = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (!trigger)
                foreach (var candidate in root.GetComponentsInChildren<GiantStairsTrigger>(true))
                    if (candidate.IsCrossRoof == courtyard) { trigger = candidate; break; }
            if (!giant) giant = root.GetComponentInChildren<RooftopGiant>(true);
        }
        if (trigger && !requested) return;
        if (!trigger)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                if (requested) Debug.Log("Stop Play Mode to restore the stairs trigger in the editable Terrain scene.");
                return;
            }
            if (!giant) return;
            var obj = new GameObject(courtyard ? "Giant Courtyard Trigger" : "Giant Stairs Trigger");
            SceneManager.MoveGameObjectToScene(obj, scene);
            Undo.RegisterCreatedObjectUndo(obj, "Restore giant stairs trigger");
            obj.transform.position = courtyard ? new Vector3(173f, 52.5f, 83f) : new Vector3(190.69f, 55.5f, 68.94f);
            obj.transform.SetAsFirstSibling();
            var box = Undo.AddComponent<BoxCollider>(obj);
            box.size = Vector3.one * 4f;
            box.isTrigger = true;
            trigger = Undo.AddComponent<GiantStairsTrigger>(obj);
            var data = new SerializedObject(trigger);
            data.FindProperty("crossRoof").boolValue = courtyard;
            data.FindProperty("giant").objectReferenceValue = giant;
            data.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
        }
        SceneVisibilityManager.instance.Show(trigger.gameObject, false);
        Selection.activeGameObject = trigger.gameObject;
        if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.FrameSelected();
        EditorGUIUtility.PingObject(trigger.gameObject);
    }

    [MenuItem("Tools/FPS/Giant/Frame Robot for Animation")]
    static void FrameRobot()
    {
        var giant = Object.FindFirstObjectByType<RooftopGiant>(FindObjectsInactive.Include);
        if (!giant || !giant.actor) { Debug.LogWarning("Open the Terrain scene to frame the motel giant."); return; }
        if (EditorApplication.isPlaying) { Debug.LogWarning("Exit Play Mode to edit the giant's animation."); return; }
        SceneVisibilityManager.instance.Show(giant.gameObject, false);
        SceneVisibilityManager.instance.Show(giant.actor.gameObject, true);
        var renderers = giant.actor.GetComponentsInChildren<SkinnedMeshRenderer>();
        Selection.activeGameObject = giant.gameObject;
        if (renderers.Length > 0 && SceneView.lastActiveSceneView)
        {
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            SceneView.lastActiveSceneView.Frame(bounds, false);
        }
        EditorGUIUtility.PingObject(giant.gameObject);
        EditorApplication.ExecuteMenuItem("Window/Animation/Animation");
    }
}
