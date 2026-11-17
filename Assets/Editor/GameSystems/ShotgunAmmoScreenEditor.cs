using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ShotgunAmmoScreen))]
public sealed class ShotgunAmmoScreenEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var screen = (ShotgunAmmoScreen)target;
        if (!screen || !screen.EditorPreviewTexture) return;

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Ammo Display Preview", EditorStyles.boldLabel);
        Rect previewRect = GUILayoutUtility.GetAspectRect(1f, GUILayout.ExpandWidth(true));
        EditorGUI.DrawPreviewTexture(previewRect, screen.EditorPreviewTexture, null, ScaleMode.ScaleToFit);
        EditorGUILayout.HelpBox("This square preview shows the full material UV texture. Move or resize UV Display Rect to place the readout over the screen UV island.", MessageType.Info);
    }
}
