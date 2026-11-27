using System;
using UnityEditor;
using UnityEngine;

/// <summary>Builds a standalone pursuing TVHead and a world shotgun pickup prefab.</summary>
[InitializeOnLoad]
public static class CombatPrefabBuilder
{
    const string OutputFolder = "Assets/PreFabs/GameSystems";
    const string EnemySourcePath = "Assets/PreFabs/TVHead_enemy.prefab";
    const string EnemyOutputPath = OutputFolder + "/TVHead_CombatEnemy.prefab";
    const string ShotgunModelPath = "Assets/Models/shotgun.fbx";
    const string ShotgunOutputPath = OutputFolder + "/ShotgunPickup.prefab";

    static CombatPrefabBuilder()
    {
        EditorApplication.delayCall += CreateMissingPrefabs;
    }

    [MenuItem("Tools/FPS/Build TVHead Enemy and Shotgun Pickup Prefabs")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder(OutputFolder))
            throw new InvalidOperationException("Build the Game Systems placeholder prefabs first so Assets/PreFabs/GameSystems exists.");

        BuildEnemyPrefab();
        BuildShotgunPickupPrefab();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(ShotgunOutputPath);
        EditorUtility.DisplayDialog("Combat Prefabs Ready",
            "Created TVHead_CombatEnemy and ShotgunPickup in Assets/PreFabs/GameSystems. The enemy finds the Player-tagged character, chases and attacks, and keeps the existing TV screen emission-to-health display.", "OK");
    }

    static void CreateMissingPrefabs()
    {
        if (!AssetDatabase.IsValidFolder(OutputFolder)) return;
        bool madeAny = false;
        try
        {
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(EnemyOutputPath))
            {
                BuildEnemyPrefab();
                madeAny = true;
            }
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(ShotgunOutputPath))
            {
                BuildShotgunPickupPrefab();
                madeAny = true;
            }
            if (madeAny)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("Combat prefabs created: " + EnemyOutputPath + " and " + ShotgunOutputPath);
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    static void BuildEnemyPrefab()
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(EnemySourcePath);
        if (!source) throw new InvalidOperationException("TVHead_enemy.prefab was not found. Run Tools > Enemies > Create TVHead Enemy Prefab first.");

        var root = PrefabUtility.LoadPrefabContents(EnemySourcePath);
        try
        {
            var ai = root.GetComponent<EnemyAI>();
            if (!ai) throw new InvalidOperationException("TVHead_enemy is missing EnemyAI.");

            var autoTarget = root.GetComponent<EnemyPlayerAutoTarget>();
            if (!autoTarget) autoTarget = root.AddComponent<EnemyPlayerAutoTarget>();
            var serialized = new SerializedObject(autoTarget);
            serialized.FindProperty("playerTag").stringValue = "Player";
            serialized.FindProperty("chaseRange").floatValue = 30f;
            serialized.FindProperty("retryInterval").floatValue = .5f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            if (!root.GetComponent<EnemyHealth>()) throw new InvalidOperationException("TVHead_enemy is missing EnemyHealth.");
            if (!root.GetComponent<TVHeadScreenHealthDisplay>())
                throw new InvalidOperationException("TVHead_enemy is missing TVHeadScreenHealthDisplay.");
            PrefabUtility.SaveAsPrefabAsset(root, EnemyOutputPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void BuildShotgunPickupPrefab()
    {
        var root = new GameObject("Pickup - Shotgun");
        try
        {
            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, .12f, 0f);
            collider.size = new Vector3(.32f, .28f, 1.25f);

            var visualOffset = new GameObject("Shotgun Model Offset").transform;
            visualOffset.SetParent(root.transform, false);
            visualOffset.localPosition = new Vector3(0f, .12f, 0f);
            visualOffset.localRotation = Quaternion.Euler(0f, 270f, 0f);

            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ShotgunModelPath);
            if (modelAsset)
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
                model.name = "Shotgun Model (Substance Materials)";
                model.transform.SetParent(visualOffset, false);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one;

                if (TryGetBounds(model, out Bounds bounds))
                {
                    float longestSide = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                    if (longestSide > .001f)
                        model.transform.localScale = Vector3.one * (1.05f / longestSide);
                    if (TryGetBounds(model, out bounds))
                    {
                        Vector3 targetCenter = visualOffset.TransformPoint(Vector3.zero);
                        model.transform.localPosition += visualOffset.InverseTransformVector(targetCenter - bounds.center);
                    }
                }
            }
            else
            {
                BuildPlaceholderShotgun(visualOffset);
                Debug.LogWarning("Assets/Models/shotgun.fbx was not found; ShotgunPickup was built with a shaped placeholder visual.");
            }

            var pickup = root.AddComponent<PickupInteractable>();
            var pickupSerialized = new SerializedObject(pickup);
            pickupSerialized.FindProperty("kind").enumValueIndex = (int)PickupInteractable.Kind.Shotgun;
            pickupSerialized.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, ShotgunOutputPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static bool TryGetBounds(GameObject root, out Bounds bounds)
    {
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            bounds = default;
            return false;
        }
        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return true;
    }

    static void BuildPlaceholderShotgun(Transform parent)
    {
        AddShape("Wood Stock", PrimitiveType.Cube, parent, new Vector3(0f, 0f, -.36f), new Vector3(.2f, .23f, .48f), new Color(.28f, .13f, .065f));
        AddShape("Receiver", PrimitiveType.Cube, parent, new Vector3(0f, 0f, .02f), new Vector3(.2f, .24f, .32f), new Color(.16f, .18f, .2f));
        AddShape("Pump", PrimitiveType.Cube, parent, new Vector3(0f, -.08f, .29f), new Vector3(.2f, .16f, .27f), new Color(.35f, .19f, .09f));
        AddShape("Barrel", PrimitiveType.Cylinder, parent, new Vector3(0f, .045f, .62f), new Vector3(.055f, .34f, .055f), new Color(.13f, .15f, .17f), Quaternion.Euler(90f, 0f, 0f));
        AddShape("Sight", PrimitiveType.Cube, parent, new Vector3(0f, .15f, .58f), new Vector3(.045f, .06f, .07f), new Color(.65f, .28f, .12f));
    }

    static void AddShape(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Color color, Quaternion? rotation = null)
    {
        var shape = GameObject.CreatePrimitive(type);
        shape.name = name;
        shape.transform.SetParent(parent, false);
        shape.transform.localPosition = position;
        shape.transform.localRotation = rotation ?? Quaternion.identity;
        shape.transform.localScale = scale;
        var collider = shape.GetComponent<Collider>();
        if (collider) UnityEngine.Object.DestroyImmediate(collider);
        string materialFolder = OutputFolder + "/Materials";
        if (!AssetDatabase.IsValidFolder(materialFolder)) AssetDatabase.CreateFolder(OutputFolder, "Materials");
        string materialPath = materialFolder + "/ShotgunPickup_" + name.Replace(" ", "_") + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")) { name = "ShotgunPickup_" + name.Replace(" ", "_") };
            AssetDatabase.CreateAsset(material, materialPath);
        }
        material.color = color;
        EditorUtility.SetDirty(material);
        shape.GetComponent<Renderer>().sharedMaterial = material;
    }
}
