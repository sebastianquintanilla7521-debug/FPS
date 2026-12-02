using UnityEditor;
using UnityEngine;

/// <summary>Updates both reusable TVHead prefabs with the tuned health and ragdoll component.</summary>
[InitializeOnLoad]
public static class TVHeadPrefabTuning
{
    internal const int TargetHealth = 200;
    static readonly string[] PrefabPaths =
    {
        "Assets/PreFabs/TVHead_enemy.prefab",
        "Assets/PreFabs/GameSystems/TVHead_CombatEnemy.prefab"
    };

    static TVHeadPrefabTuning()
    {
        EditorApplication.delayCall += ApplyToPrefabs;
    }

    [MenuItem("Tools/Enemies/Apply TVHead Health and Ragdoll")]
    static void ApplyManually() => ApplyToPrefabs(true);

    static void ApplyToPrefabs() => ApplyToPrefabs(false);

    static void ApplyToPrefabs(bool forceSave)
    {
        bool changedAny = false;
        foreach (string path in PrefabPaths)
        {
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(path)) continue;
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool changed = false;
                var health = root.GetComponent<EnemyHealth>();
                if (health)
                {
                    var serializedHealth = new SerializedObject(health);
                    var maxHealth = serializedHealth.FindProperty("maxHealth");
                    if (maxHealth.intValue != TargetHealth)
                    {
                        maxHealth.intValue = TargetHealth;
                        serializedHealth.ApplyModifiedPropertiesWithoutUndo();
                        changed = true;
                    }
                }

                if (!root.GetComponent<TVHeadRagdoll>())
                {
                    root.AddComponent<TVHeadRagdoll>();
                    changed = true;
                }

                if (changed || forceSave)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    changedAny = true;
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        if (changedAny || forceSave)
        {
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"TVHead prefabs updated: health set to {TargetHealth} and ragdoll death enabled with authored animation as fallback.");
        }
    }
}
