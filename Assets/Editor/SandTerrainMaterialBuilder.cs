using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Builds a paint-ready TerrainLayer and a regular URP material from the sand PBR maps.</summary>
[InitializeOnLoad]
public static class SandTerrainMaterialBuilder
{
    const string TextureFolder = "Assets/Models/textures/";
    const string AlbedoPath = TextureFolder + "TCom_Ground_Sand1_2x2_1K_albedo (2).tif";
    const string NormalPath = TextureFolder + "TCom_Ground_Sand1_2x2_1K_normal (2).tif";
    const string RoughnessPath = TextureFolder + "TCom_Ground_Sand1_2x2_1K_roughness (2).tif";
    const string AoPath = TextureFolder + "TCom_Ground_Sand1_2x2_1K_ao (2).tif";
    const string HeightPath = TextureFolder + "TCom_Ground_Sand1_2x2_1K_height (2).tif";
    const string TerrainTextureFolder = "Assets/Terrain Assets/TerrainTextures";
    const string LayerFolder = "Assets/Terrain Assets/TerrainLayers";
    const string MaterialFolder = "Assets/Terrain Assets/TerrainMaterials";
    const string PackedMaskPath = TerrainTextureFolder + "/sand_pbr_mask.png";
    const string TerrainLayerPath = LayerFolder + "/sand_pbr.terrainlayer";
    const string MaterialPath = MaterialFolder + "/Sand_PBR.mat";

    static SandTerrainMaterialBuilder() { EditorApplication.delayCall += EnsureAssets; }

    static void EnsureAssets()
    {
        if (AssetDatabase.LoadAssetAtPath<TerrainLayer>(TerrainLayerPath) &&
            AssetDatabase.LoadAssetAtPath<Material>(MaterialPath) &&
            AssetDatabase.LoadAssetAtPath<Texture2D>(PackedMaskPath)) return;
        Build(false);
    }

    [MenuItem("Tools/Terrain/Create Sand PBR Paint Layer and Material")]
    public static void BuildFromMenu() => Build(true);

    static void Build(bool selectLayer)
    {
        EnsureFolder("Assets/Terrain Assets", "TerrainTextures");
        EnsureFolder("Assets/Terrain Assets", "TerrainLayers");
        EnsureFolder("Assets/Terrain Assets", "TerrainMaterials");
        if (!AllSourceTexturesExist())
        {
            Debug.LogWarning("Sand PBR assets were not built yet. Unity needs to import all five sand maps under Assets/Models/textures first.");
            return;
        }

        ConfigureImporter(AlbedoPath, TextureImporterType.Default, true, false);
        ConfigureImporter(NormalPath, TextureImporterType.NormalMap, false, false);
        ConfigureImporter(RoughnessPath, TextureImporterType.Default, false, true);
        ConfigureImporter(AoPath, TextureImporterType.Default, false, true);
        ConfigureImporter(HeightPath, TextureImporterType.Default, false, true);

        var rough = ReadPixelsTemporarily(RoughnessPath, out int width, out int height);
        var ao = ReadPixelsTemporarily(AoPath, out int aoWidth, out int aoHeight);
        var heightMap = ReadPixelsTemporarily(HeightPath, out int heightWidth, out int heightHeight);
        if (rough == null || ao == null || heightMap == null)
        {
            Debug.LogError("Could not read the roughness, AO, or height sand maps to pack the terrain mask.");
            return;
        }

        var packedPixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int i = y * width + x;
            float roughness = SampleGray(rough, width, height, x, y, width, height);
            float occlusion = SampleGray(ao, aoWidth, aoHeight, x, y, width, height);
            float heightValue = SampleGray(heightMap, heightWidth, heightHeight, x, y, width, height);
            // Unity Terrain mask channels: R=metallic, G=AO, B=height, A=smoothness.
            packedPixels[i] = new Color(0f, occlusion, heightValue, 1f - roughness);
        }

        var packed = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
        packed.SetPixels(packedPixels);
        packed.Apply(false, false);
        File.WriteAllBytes(PackedMaskPath, packed.EncodeToPNG());
        Object.DestroyImmediate(packed);
        AssetDatabase.ImportAsset(PackedMaskPath, ImportAssetOptions.ForceUpdate);
        ConfigureImporter(PackedMaskPath, TextureImporterType.Default, false, false);

        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(AlbedoPath);
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath);
        var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(PackedMaskPath);
        if (!albedo || !normal || !mask)
        {
            Debug.LogError("Sand maps imported, but Unity could not load one of the textures for the material/layer.");
            return;
        }

        var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(TerrainLayerPath);
        if (!layer)
        {
            layer = new TerrainLayer { name = "sand_pbr" };
            AssetDatabase.CreateAsset(layer, TerrainLayerPath);
        }
        layer.diffuseTexture = albedo;
        layer.normalMapTexture = normal;
        layer.maskMapTexture = mask;
        layer.tileSize = new Vector2(2f, 2f);
        layer.metallic = 0f;
        layer.smoothness = 1f;
        layer.normalScale = 1f;
        EditorUtility.SetDirty(layer);

        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (!material)
        {
            material = new Material(shader) { name = "Sand_PBR" };
            AssetDatabase.CreateAsset(material, MaterialPath);
        }
        else material.shader = shader;
        SetTexture(material, "_BaseMap", albedo);
        SetTexture(material, "_MainTex", albedo);
        SetTexture(material, "_BumpMap", normal);
        SetTexture(material, "_MetallicGlossMap", mask);
        SetTexture(material, "_OcclusionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(AoPath));
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
        if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 1f);
        if (material.HasProperty("_BumpScale")) material.SetFloat("_BumpScale", 1f);
        if (material.HasProperty("_OcclusionStrength")) material.SetFloat("_OcclusionStrength", 1f);
        if (material.HasProperty("_BaseMap")) material.SetTextureScale("_BaseMap", Vector2.one);
        if (material.HasProperty("_MainTex")) material.SetTextureScale("_MainTex", Vector2.one);
        material.EnableKeyword("_NORMALMAP");
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        material.EnableKeyword("_OCCLUSIONMAP");
        EditorUtility.SetDirty(material);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        if (selectLayer)
        {
            Selection.activeObject = layer;
            EditorGUIUtility.PingObject(layer);
        }
        Debug.Log("Created Sand PBR TerrainLayer and Sand_PBR material from albedo, normal, roughness, AO, and height maps.", layer);
    }

    static bool AllSourceTexturesExist() =>
        File.Exists(AlbedoPath) && File.Exists(NormalPath) && File.Exists(RoughnessPath) && File.Exists(AoPath) && File.Exists(HeightPath);

    static Color[] ReadPixelsTemporarily(string path, out int width, out int height)
    {
        width = height = 0;
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!importer) return null;
        bool oldReadable = importer.isReadable;
        if (!oldReadable)
        {
            importer.isReadable = true;
            importer.SaveAndReimport();
        }
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        Color[] pixels = null;
        if (texture)
        {
            width = texture.width;
            height = texture.height;
            pixels = texture.GetPixels();
        }
        importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer && !oldReadable)
        {
            importer.isReadable = false;
            importer.SaveAndReimport();
        }
        return pixels;
    }

    static float SampleGray(Color[] source, int sourceWidth, int sourceHeight, int x, int y, int targetWidth, int targetHeight)
    {
        int sx = Mathf.Clamp(Mathf.RoundToInt((x / (float)Mathf.Max(1, targetWidth - 1)) * Mathf.Max(0, sourceWidth - 1)), 0, sourceWidth - 1);
        int sy = Mathf.Clamp(Mathf.RoundToInt((y / (float)Mathf.Max(1, targetHeight - 1)) * Mathf.Max(0, sourceHeight - 1)), 0, sourceHeight - 1);
        int index = Mathf.Clamp(sy * sourceWidth + sx, 0, source.Length - 1);
        return source[index].r;
    }

    static void ConfigureImporter(string path, TextureImporterType type, bool sRgb, bool readable)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!importer) return;
        bool changed = importer.textureType != type || importer.sRGBTexture != sRgb || importer.isReadable != readable;
        importer.textureType = type;
        importer.sRGBTexture = sRgb;
        importer.isReadable = readable;
        if (changed) importer.SaveAndReimport();
    }

    static void SetTexture(Material material, string property, Texture texture)
    {
        if (material && material.HasProperty(property)) material.SetTexture(property, texture);
    }

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
