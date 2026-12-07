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
        if (Application.isPlaying)
        {
            flashlight = GetComponentInParent<FlashlightSystem>();
            InitializeRuntimeDisplay();
        }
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
        if (screenMaterial.HasProperty("_BaseMap")) screenMaterial.SetTexture("_BaseMap", displayTexture);
        if (screenMaterial.HasProperty("_EmissionMap")) screenMaterial.SetTexture("_EmissionMap", displayTexture);
        // Preserve the material's HDR tint when replacing the emissive texture.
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

    FlashlightSystem flashlight;
    bool showFlashlightHint;
    bool showingSmile;
    float smileUntil;

    public void ShowKillReaction()
    {
        showingSmile = true;
        smileUntil = Time.time + .85f;
        RedrawRuntime();
    }

    void Update()
    {
        if (!Application.isPlaying) return;
        bool hint = PoolRoomLighting.IsDark && flashlight && flashlight.IsOwned && flashlight.Charge > 0 && !flashlight.IsOn;
        bool smileEnded = showingSmile && Time.time >= smileUntil;
        if (hint == showFlashlightHint && !smileEnded) return;
        showFlashlightHint = hint;
        if (smileEnded) showingSmile = false;
        RedrawRuntime();
    }

    void RedrawRuntime()
    {
        if (runtimeMaterialReady) DrawAmmoTexture(shownLoaded, shownReserve);
    }

    void DrawAmmoTexture(int loaded, int reserve)
    {
        EnsureTexture();
        var pixels = new Color32[Size * Size]; for (int i = 0; i < pixels.Length; i++) pixels[i] = backgroundColor;
        string text = loaded.ToString("00") + "/" + reserve.ToString("00");
        int width = Mathf.RoundToInt(uvDisplayRect.width * Size);
        int height = Mathf.RoundToInt(uvDisplayRect.height * Size);
        int centerX = Mathf.RoundToInt(uvDisplayRect.center.x * Size);
        int centerY = Mathf.RoundToInt(uvDisplayRect.center.y * Size);
        Color32 amber = new Color32(255, 176, 70, 255);
        if (showFlashlightHint)
        {
            string key = GameBindings.Label(GameBindings.Flashlight).ToUpperInvariant();
            DrawRow(pixels, "PRESS " + key, centerX, centerY + height / 5, width, glyphScale, amber);
            DrawRow(pixels, "FOR FLASHLIGHT", centerX, centerY - height / 5, width, glyphScale, displayColor);
        }
        else if (showingSmile)
            DrawRow(pixels, ")", centerX, centerY, width, Mathf.Max(1, height / 8), displayColor);
        else if (loaded == 0)
        {
            string prompt = reserve > 0 ? GameBindings.Label(GameBindings.Reload).ToUpperInvariant() + " TO RELOAD" : "OUT OF AMMO";
            DrawRow(pixels, prompt, centerX, centerY, width, glyphScale, amber);
        }
        else
            DrawRow(pixels, text, centerX, centerY, width, glyphScale, loaded <= 2 ? amber : displayColor);
        displayTexture.SetPixels32(pixels); displayTexture.Apply(false, false); hasDrawn = true;
    }

    void DrawRow(Color32[] pixels, string text, int centerX, int centerY, int width, int requestedScale, Color32 tint)
    {
        if (text.Length == 0) return;
        int cells = text.Length * 6 - 1;
        int scale = Mathf.Clamp(width / cells, 1, requestedScale);
        int x = centerX - cells * scale / 2;
        foreach (char c in text)
        {
            DrawGlyph(pixels, c, x, centerY - 7 * scale / 2, scale, tint);
            x += 6 * scale;
        }
    }

    void DrawGlyph(Color32[] pixels, char c, int x, int y, int scale, Color32 tint)
    {
        string[] rows = Glyph(c);
        for (int row = 0; row < 7; row++) for (int col = 0; col < 5; col++)
        {
            if (rows[row][col] != '1') continue;
            for (int yy = 0; yy < scale; yy++) for (int xx = 0; xx < scale; xx++)
            {
                int px = x + col * scale + xx, py = y + (6 - row) * scale + yy;
                if (px >= 0 && px < Size && py >= 0 && py < Size) pixels[py * Size + px] = tint;
            }
        }
    }

    static string[] Glyph(char c)
    {
        switch (c)
        {
            case 'A': return new[] { "01110", "10001", "10001", "11111", "10001", "10001", "10001" };
            case 'B': return new[] { "11110", "10001", "10001", "11110", "10001", "10001", "11110" };
            case 'C': return new[] { "01111", "10000", "10000", "10000", "10000", "10000", "01111" };
            case 'D': return new[] { "11110", "10001", "10001", "10001", "10001", "10001", "11110" };
            case 'E': return new[] { "11111", "10000", "10000", "11110", "10000", "10000", "11111" };
            case 'F': return new[] { "11111", "10000", "10000", "11110", "10000", "10000", "10000" };
            case 'G': return new[] { "01111", "10000", "10000", "10011", "10001", "10001", "01111" };
            case 'H': return new[] { "10001", "10001", "10001", "11111", "10001", "10001", "10001" };
            case 'I': return new[] { "01110", "00100", "00100", "00100", "00100", "00100", "01110" };
            case 'J': return new[] { "00001", "00001", "00001", "00001", "10001", "10001", "01110" };
            case 'K': return new[] { "10001", "10010", "10100", "11000", "10100", "10010", "10001" };
            case 'L': return new[] { "10000", "10000", "10000", "10000", "10000", "10000", "11111" };
            case 'M': return new[] { "10001", "11011", "10101", "10101", "10001", "10001", "10001" };
            case 'N': return new[] { "10001", "11001", "11001", "10101", "10011", "10011", "10001" };
            case 'O': return new[] { "01110", "10001", "10001", "10001", "10001", "10001", "01110" };
            case 'P': return new[] { "11110", "10001", "10001", "11110", "10000", "10000", "10000" };
            case 'Q': return new[] { "01110", "10001", "10001", "10001", "10101", "10010", "01101" };
            case 'R': return new[] { "11110", "10001", "10001", "11110", "10100", "10010", "10001" };
            case 'S': return new[] { "01111", "10000", "10000", "01110", "00001", "00001", "11110" };
            case 'T': return new[] { "11111", "00100", "00100", "00100", "00100", "00100", "00100" };
            case 'U': return new[] { "10001", "10001", "10001", "10001", "10001", "10001", "01110" };
            case 'V': return new[] { "10001", "10001", "10001", "10001", "10001", "01010", "00100" };
            case 'W': return new[] { "10001", "10001", "10001", "10101", "10101", "10101", "01010" };
            case 'X': return new[] { "10001", "10001", "01010", "00100", "01010", "10001", "10001" };
            case 'Y': return new[] { "10001", "10001", "01010", "00100", "00100", "00100", "00100" };
            case 'Z': return new[] { "11111", "00001", "00010", "00100", "01000", "10000", "11111" };
            case ')': return new[] { "01010", "01010", "00000", "00000", "10001", "10001", "01110" };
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
