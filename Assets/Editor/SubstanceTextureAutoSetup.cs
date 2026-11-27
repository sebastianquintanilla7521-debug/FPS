using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Previews and applies Unity import settings to selected Substance texture exports.</summary>
public sealed class SubstanceTextureAutoSetup : EditorWindow
{
    enum MapType { Skip, Color, Normal, LinearData }

    sealed class TexturePlan
    {
        public string path;
        public string name;
        public MapType mapType;
        public int width;
        public int height;
        public int maxSize;
    }

    readonly List<TexturePlan> plans = new List<TexturePlan>();
    Vector2 scroll;
    int resolutionLimit = 8192;
    int compressionQuality = 95;
    bool applyResolution = true;
    bool applyCompression = true;

    [MenuItem("Tools/Textures/Auto Setup Selected Substance Textures")]
    static void Open()
    {
        var window = GetWindow<SubstanceTextureAutoSetup>("Substance Textures");
        window.minSize = new Vector2(620, 400);
        window.RefreshPlans();
        window.Show();
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("Substance Texture Import Setup", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Select exported texture files in the Project window, then preview the detected map type and source size here. Base color/emissive maps use sRGB; normal maps use Unity's Normal Map importer; metallic, roughness, AO, height, and packed masks use linear data settings.",
            MessageType.Info);

        using (new EditorGUILayout.HorizontalScope())
        {
            applyResolution = EditorGUILayout.ToggleLeft("Set max size from source", applyResolution, GUILayout.Width(190));
            resolutionLimit = EditorGUILayout.IntPopup("Max size limit", resolutionLimit,
                new[] { "1024", "2048", "4096", "8192" }, new[] { 1024, 2048, 4096, 8192 });
        }
        using (new EditorGUILayout.HorizontalScope())
        {
            applyCompression = EditorGUILayout.ToggleLeft("Use high quality compression", applyCompression, GUILayout.Width(230));
            compressionQuality = EditorGUILayout.IntSlider("Quality", compressionQuality, 0, 100);
        }

        EditorGUILayout.Space(4);
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField($"Selected texture files: {plans.Count}", EditorStyles.boldLabel);
            if (GUILayout.Button("Refresh Selection", GUILayout.Width(130))) RefreshPlans();
        }

        scroll = EditorGUILayout.BeginScrollView(scroll, EditorStyles.helpBox);
        if (plans.Count == 0)
        {
            EditorGUILayout.LabelField("Select one or more texture assets in the Project window.", EditorStyles.centeredGreyMiniLabel);
        }
        else
        {
            foreach (var plan in plans)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUILayout.VerticalScope(GUILayout.MinWidth(200)))
                    {
                        EditorGUILayout.LabelField(plan.name, EditorStyles.boldLabel);
                        EditorGUILayout.LabelField(plan.path, EditorStyles.miniLabel);
                    }
                    plan.mapType = (MapType)EditorGUILayout.EnumPopup(plan.mapType, GUILayout.Width(100));
                    EditorGUILayout.LabelField($"{plan.width} × {plan.height}", GUILayout.Width(95));
                    EditorGUILayout.LabelField(plan.mapType == MapType.Skip ? "Skipped" : $"Max {plan.maxSize}", GUILayout.Width(75));
                }
            }
        }
        EditorGUILayout.EndScrollView();

        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.FlexibleSpace();
            GUI.enabled = plans.Any(plan => plan.mapType != MapType.Skip);
            if (GUILayout.Button("Apply Import Settings", GUILayout.Height(30), GUILayout.Width(190))) ApplyPlans();
            GUI.enabled = true;
        }
    }

    void RefreshPlans()
    {
        plans.Clear();
        foreach (var selected in Selection.objects)
        {
            if (!(selected is Texture2D texture)) continue;
            string path = AssetDatabase.GetAssetPath(texture);
            if (string.IsNullOrEmpty(path) || !(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            plans.Add(new TexturePlan
            {
                path = path,
                name = texture.name,
                mapType = DetectMapType(texture.name),
                width = width,
                height = height,
                maxSize = CalculateMaxSize(width, height, resolutionLimit)
            });
        }
        Repaint();
    }

    void ApplyPlans()
    {
        var applicable = plans.Where(plan => plan.mapType != MapType.Skip).ToArray();
        if (applicable.Length == 0) return;
        int changed = 0;
        try
        {
            for (int i = 0; i < applicable.Length; i++)
            {
                var plan = applicable[i];
                EditorUtility.DisplayProgressBar("Substance Texture Setup", plan.name, (float)i / applicable.Length);
                if (!(AssetImporter.GetAtPath(plan.path) is TextureImporter importer)) continue;

                switch (plan.mapType)
                {
                    case MapType.Color:
                        importer.textureType = TextureImporterType.Default;
                        importer.sRGBTexture = true;
                        break;
                    case MapType.Normal:
                        importer.textureType = TextureImporterType.NormalMap;
                        importer.sRGBTexture = false;
                        break;
                    case MapType.LinearData:
                        importer.textureType = TextureImporterType.Default;
                        importer.sRGBTexture = false;
                        break;
                }

                if (applyResolution)
                    importer.maxTextureSize = CalculateMaxSize(plan.width, plan.height, resolutionLimit);
                if (applyCompression)
                {
                    importer.textureCompression = TextureImporterCompression.CompressedHQ;
                    importer.compressionQuality = compressionQuality;
                }

                importer.SaveAndReimport();
                changed++;
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        AssetDatabase.Refresh();
        RefreshPlans();
        EditorUtility.DisplayDialog("Texture Setup Complete", $"Updated import settings for {changed} texture(s).", "OK");
    }

    static int CalculateMaxSize(int width, int height, int limit)
    {
        int sourceSize = Mathf.Max(width, height);
        int result = 32;
        while (result < sourceSize && result < limit) result <<= 1;
        return Mathf.Min(result, limit);
    }

    static MapType DetectMapType(string textureName)
    {
        string name = Path.GetFileNameWithoutExtension(textureName).ToLowerInvariant();
        var tokens = name.Split(new[] { '_', '-', '.', ' ' }, StringSplitOptions.RemoveEmptyEntries);

        if (HasToken(tokens, "basecolor", "base_colour", "albedo", "diffuse", "emissive", "emission", "color", "colour"))
            return MapType.Color;
        if (HasToken(tokens, "normal", "normaldx", "normalgl", "normalmap", "opengl", "directx", "nrm"))
            return MapType.Normal;
        if (HasToken(tokens, "metallic", "metalness", "roughness", "rough", "ao", "ambientocclusion", "occlusion", "height", "displacement", "opacity", "mask", "packed", "orm", "rma", "arm", "mra"))
            return MapType.LinearData;
        return MapType.Skip;
    }

    static bool HasToken(IEnumerable<string> tokens, params string[] candidates)
    {
        var set = new HashSet<string>(tokens);
        return candidates.Any(set.Contains);
    }
}
