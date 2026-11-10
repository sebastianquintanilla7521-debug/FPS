using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TVHeadAnimationTuning))]
public class TVHeadAnimationTuningEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.LabelField("All animations", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("allAnimationSpeed"), new GUIContent("Speed multiplier"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("allAnimationPlayUntil"), new GUIContent("Play until (fraction)"));
        EditorGUILayout.HelpBox("1 = normal speed/full clip. Play until 0.5 uses the first half. Idle, run and search loops repeat their shortened cycle. Turn/search-start cutoffs also respect the Behavior settings.", MessageType.Info);
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("180 degree turn - speed and cut points", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("useRearTurnCutoffs"), new GUIContent("Use separate rear turn cutoffs"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("rearFirstTurnSpeed"), new GUIContent("First turn speed"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("rearSecondTurnSpeed"), new GUIContent("Second turn speed"));
        if (serializedObject.FindProperty("useRearTurnCutoffs").boolValue)
        {
            float length = 2.8f;
            var behavior = ((TVHeadAnimationTuning)target).GetComponent<TVHeadEnemyBehavior>();
            if (behavior != null)
            {
                var clip = new SerializedObject(behavior).FindProperty("turnClip").objectReferenceValue as AnimationClip;
                if (clip != null) length = clip.length;
            }
            foreach (string property in new[] { "rearFirstTurnPlaySeconds", "rearSecondTurnPlaySeconds" })
            {
                var value = serializedObject.FindProperty(property);
                string label = property == "rearFirstTurnPlaySeconds" ? "First turn cut at (seconds)" : "Second turn cut at (seconds)";
                EditorGUILayout.Slider(value, 0.05f, length, new GUIContent(label));
            }
            float end = Mathf.Clamp(serializedObject.FindProperty("rearSecondTurnPlaySeconds").floatValue, 0.05f, length);
            EditorGUILayout.Slider(serializedObject.FindProperty("rearSecondTurnStartSeconds"), 0f, Mathf.Max(0f, end - 0.05f),
                new GUIContent("Second turn start at (seconds)", "Skips the beginning of the second turn; must stay before its end cutoff."));
            EditorGUILayout.HelpBox("Second turn plays from Start At to Cut At. Example: start 0.3, cut 1.2 plays the 0.9-second middle segment. Exact seconds INTO each clip, not seconds removed. These override the rear-turn fraction limits. Example: 1.2 at 1.5x speed takes 0.8 real seconds. Type a precise value beside either slider. First turn hands off at exactly 90 degrees; second at 180, even with an early cut.", MessageType.Info);
        }
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Individual animations", EditorStyles.boldLabel);
        foreach (string name in new[] { "idle", "run", "turnRight", "turnLeft", "attackRight", "attackLeft", "searchStart", "searchLoop" })
        {
            var clip = serializedObject.FindProperty(name);
            EditorGUILayout.LabelField(ObjectNames.NicifyVariableName(name), EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(clip.FindPropertyRelative("speed"), new GUIContent("Speed multiplier"));
            EditorGUILayout.PropertyField(clip.FindPropertyRelative("playUntil"), new GUIContent("Play until (fraction)"));
        }
        serializedObject.ApplyModifiedProperties();
        if (Application.isPlaying)
        {
            EditorGUILayout.HelpBox("Play Mode edits reset on exit. Save these values to the prefab to keep them.", MessageType.Info);
            if (GUILayout.Button("Save tuning to prefab")) SaveTuning();
        }
    }

    void SaveTuning()
    {
        var tuning = (TVHeadAnimationTuning)target;
        string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(tuning.gameObject);
        if (string.IsNullOrEmpty(path))
        {
            Debug.LogWarning("Select a TVHead prefab instance to save tuning.");
            return;
        }
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var destination = root.GetComponent<TVHeadAnimationTuning>();
            if (destination == null) destination = root.AddComponent<TVHeadAnimationTuning>();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(tuning), destination);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Debug.Log("TVHead animation tuning saved to " + path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}

