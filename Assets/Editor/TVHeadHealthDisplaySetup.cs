#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

public static class TVHeadHealthDisplaySetup
{
    const string PrefabPath = "Assets/PreFabs/TVHead_enemy.prefab";
    const float VisualScale = 1.33457436f;

    [MenuItem("Tools/Enemies/Setup TVHead Health Screen and Scale")]
    public static void Setup()
    {
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var display = root.GetComponent<TVHeadScreenHealthDisplay>();
            if (!display) display = root.AddComponent<TVHeadScreenHealthDisplay>();
            var visual = root.transform.Find("Visual");
            if (visual) visual.localScale = Vector3.one * VisualScale;
            var capsule = root.GetComponent<CapsuleCollider>();
            if (capsule) { capsule.height = 2.52f; capsule.radius = .63f; capsule.center = Vector3.up * 1.26f; }
            var agent = root.GetComponent<NavMeshAgent>();
            if (agent) { agent.height = 2.52f; agent.radius = .63f; agent.stoppingDistance = 1.05f; }

            var hitboxSetup = root.GetComponent<TVHeadHitboxSetup>();
            if (!hitboxSetup) hitboxSetup = root.AddComponent<TVHeadHitboxSetup>();
            var hitboxSerialized = new SerializedObject(hitboxSetup);
            hitboxSerialized.FindProperty("headshotRadius").floatValue = .32f;
            hitboxSerialized.FindProperty("headshotHeightFraction").floatValue = .62f;
            hitboxSerialized.ApplyModifiedPropertiesWithoutUndo();

            var health = root.GetComponent<EnemyHealth>();
            var healthSerialized = new SerializedObject(health);
            healthSerialized.FindProperty("maxHealth").intValue = TVHeadPrefabTuning.TargetHealth;
            healthSerialized.ApplyModifiedPropertiesWithoutUndo();
            var serialized = new SerializedObject(display);
            serialized.FindProperty("health").objectReferenceValue = health;
            serialized.FindProperty("screenRenderers").arraySize = 0; // Runtime auto-finds emissive material slots.
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("TVHead Updated", "The visual is 30% smaller than the previous version. Its screen keeps one phosphor hue and dims to black as health falls. Body hits take four shots; head hits take two.", "OK");
    }
}
#endif
