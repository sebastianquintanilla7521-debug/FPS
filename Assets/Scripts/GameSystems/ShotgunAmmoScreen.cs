using UnityEngine;

[ExecuteAlways]
/// <summary>Displays loaded/reserve ammo on the shotgun screen and previews its placement in prefab mode.</summary>
public class ShotgunAmmoScreen : MonoBehaviour
{
    public Texture2D EditorPreviewTexture
    {
        get
        {
            if (!Application.isPlaying && !displayTexture && isActiveAndEnabled) RefreshEditorPreview();
            return displayTexture;
        }
    }
    [SerializeField] Renderer screenRenderer;
    [SerializeField] string screenMaterialNameContains = "screen";
    // Current screen UV island occupies the upper part of the texture; keep this
    // editable so a designer can recenter the readout if the UV layout changes.
    [SerializeField] Rect uvDisplayRect = new Rect(.045f, .40f, .83f, .55f);
    [SerializeField, Range(4, 24)] int glyphScale = 14;
    [SerializeField] Color32 displayColor = new Color32(120, 255, 178, 255);
    [SerializeField] Color32 backgroundColor = new Color32(2, 8, 7, 255);
    [Header("Edit Mode Preview")][SerializeField, Min(0)] int previewLoaded = 8, previewReserve = 24;
    const int Size = 512;
    Texture2D displayTexture;
    Material screenMaterial;
    int shownLoaded = -1, shownReserve = -1;
    int previewMaterialIndex = -1, baseMapProperty;
    Texture previewBaseMap;
    bool hasDrawn, previewBlockApplied, runtimeMaterialReady;

    void OnEnable()
    {
        if (Application.isPlaying) InitializeRuntimeDisplay();
        else RefreshEditorPreview();
    }

    void Awake() { if (Application.isPlaying) InitializeRuntimeDisplay(); }
    void OnValidate() { if (!Application.isPlaying && isActiveAndEnabled) RefreshEditorPreview(); }

    void FindScreenRenderer()
    {
        if (screenRenderer) return;
        foreach (var candidate in GetComponentsInChildren<Renderer>(true))
        {
            foreach (var material in candidate.sharedMaterials)
                if (material && material.name.IndexOf(screenMaterialNameContains, System.StringComparison.OrdinalIgnoreCase) >= 0)
                { screenRenderer = candidate; return; }
        }
    }

    int FindScreenMaterialIndex(Material[] materials)
    {
        for (int i = 0; i < materials.Length; i++)
            if (materials[i] && materials[i].name.IndexOf(screenMaterialNameContains, System.StringComparison.OrdinalIgnoreCase) >= 0) return i;
        return materials.Length == 1 ? 0 : -1;
    }

    void InitializeRuntimeDisplay()
    {
        if (runtimeMaterialReady) return;
        ClearEditorPreview();
        FindScreenRenderer();
        if (!screenRenderer) return;
        Material[] materials = screenRenderer.materials;
        int materialIndex = FindScreenMaterialIndex(materials);
        if (materialIndex < 0) { Debug.LogWarning("ShotgunAmmoScreen could not find the dedicated screen material.", this); return; }
        screenMaterial = materials[materialIndex];
        EnsureTexture();
        if (screenMaterial.HasProperty("_EmissionMap")) screenMaterial.SetTexture("_EmissionMap", displayTexture);
        if (screenMaterial.HasProperty("_EmissionColor")) screenMaterial.SetColor("_EmissionColor", Color.white);
        screenMaterial.EnableKeyword("_EMISSION");
        runtimeMaterialReady = true;
        DrawAmmoTexture(shownLoaded < 0 ? 8 : shownLoaded, shownReserve < 0 ? 24 : shownReserve);
    }

    void RefreshEditorPreview()
    {
        FindScreenRenderer();
        if (!screenRenderer) return;
        EnsureTexture();
        Material[] materials = screenRenderer.sharedMaterials;
        int index = FindScreenMaterialIndex(materials);
        if (index < 0) return;
        Material material = materials[index];
        baseMapProperty = material.HasProperty("_BaseMap") ? Shader.PropertyToID("_BaseMap") : Shader.PropertyToID("_MainTex");
        previewMaterialIndex = index;
        if (!previewBlockApplied) previewBaseMap = material.HasProperty("_BaseMap") || material.HasProperty("_MainTex") ? material.GetTexture(baseMapProperty) : null;
        DrawAmmoTexture(previewLoaded, previewReserve);
        var block = new MaterialPropertyBlock();
        screenRenderer.GetPropertyBlock(block, index);
        block.SetTexture(baseMapProperty, displayTexture);
        screenRenderer.SetPropertyBlock(block, index);
        previewBlockApplied = true;
    }

    void ClearEditorPreview()
    {
        if (!previewBlockApplied || !screenRenderer || previewMaterialIndex < 0) return;
        var block = new MaterialPropertyBlock();
        screenRenderer.GetPropertyBlock(block, previewMaterialIndex);
        block.SetTexture(baseMapProperty, previewBaseMap);
        screenRenderer.SetPropertyBlock(block, previewMaterialIndex);
        previewBlockApplied = false;
        previewMaterialIndex = -1;
    }

    void EnsureTexture()
    {
        if (displayTexture) return;
        displayTexture = new Texture2D(Size, Size, TextureFormat.RGBA32, false, true)
        { name = "Shotgun Ammo Display Preview", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
    }

    public void SetAmmo(int loaded, int reserve)
    {
        loaded = Mathf.Max(0, loaded); reserve = Mathf.Max(0, reserve);
        if (shownLoaded == loaded && shownReserve == reserve && hasDrawn) return;
        shownLoaded = loaded; shownReserve = reserve;
        if (!displayTexture) { if (Application.isPlaying) InitializeRuntimeDisplay(); else return; }
        DrawAmmoTexture(loaded, reserve);
    }

    void DrawAmmoTexture(int loaded, int reserve)
    {
        EnsureTexture();
        var pixels = new Color32[Size * Size]; for (int i = 0; i < pixels.Length; i++) pixels[i] = backgroundColor;
        string text = loaded.ToString("00") + "/" + reserve.ToString("00");
        int charW = 5 * glyphScale, gap = glyphScale;
        int totalWidth = text.Length * charW + (text.Length - 1) * gap;
        int width = Mathf.RoundToInt(uvDisplayRect.width * Size), height = Mathf.RoundToInt(uvDisplayRect.height * Size);
        int x = Mathf.RoundToInt(uvDisplayRect.x * Size) + (width - totalWidth) / 2;
        int y = Mathf.RoundToInt(uvDisplayRect.y * Size) + (height - 7 * glyphScale) / 2;
        foreach (char c in text) { DrawGlyph(pixels, c, x, y); x += charW + gap; }
        displayTexture.SetPixels32(pixels); displayTexture.Apply(false, false); hasDrawn = true;
    }

    void DrawGlyph(Color32[] pixels, char c, int x, int y)
    {
        string[] rows = Glyph(c);
        for (int row = 0; row < 7; row++) for (int col = 0; col < 5; col++)
        {
            if (rows[row][col] != '1') continue;
            for (int yy = 0; yy < glyphScale; yy++) for (int xx = 0; xx < glyphScale; xx++)
            {
                int px = x + col * glyphScale + xx, py = y + (6 - row) * glyphScale + yy;
                if (px >= 0 && px < Size && py >= 0 && py < Size) pixels[py * Size + px] = displayColor;
            }
        }
    }

    static string[] Glyph(char c)
    {
        switch (c)
        {
            case '0': return new[] { "01110", "10001", "10011", "10101", "11001", "10001", "01110" };
            case '1': return new[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" };
            case '2': return new[] { "01110", "10001", "00001", "00010", "00100", "01000", "11111" };
            case '3': return new[] { "11110", "00001", "00001", "01110", "00001", "00001", "11110" };
            case '4': return new[] { "00010", "00110", "01010", "10010", "11111", "00010", "00010" };
            case '5': return new[] { "11111", "10000", "10000", "11110", "00001", "00001", "11110" };
            case '6': return new[] { "01110", "10000", "10000", "11110", "10001", "10001", "01110" };
            case '7': return new[] { "11111", "00001", "00010", "00100", "01000", "01000", "01000" };
            case '8': return new[] { "01110", "10001", "10001", "01110", "10001", "10001", "01110" };
            case '9': return new[] { "01110", "10001", "10001", "01111", "00001", "00001", "01110" };
            case '/': return new[] { "00001", "00010", "00010", "00100", "01000", "01000", "10000" };
            default: return new[] { "00000", "00000", "00000", "00000", "00000", "00000", "00000" };
        }
    }
    void OnDisable()
    {
        if (!Application.isPlaying)
        {
            ClearEditorPreview();
            ReleaseTexture();
        }
    }

    void OnDestroy() { ClearEditorPreview(); ReleaseTexture(); }

    void ReleaseTexture()
    {
        if (!displayTexture) return;
        if (Application.isPlaying) Destroy(displayTexture);
        else DestroyImmediate(displayTexture);
        displayTexture = null;
        hasDrawn = false;
    }
}
