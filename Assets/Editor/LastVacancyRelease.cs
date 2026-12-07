using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using System.IO;
using UnityEngine;

public static class LastVacancyRelease
{
    [MenuItem("Build/Prepare Last Vacancy for Windows")]
    public static void Prepare()
    {
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Terrain.unity", true) };
        PlayerSettings.companyName = "Moorpark College";
        PlayerSettings.productName = "Last Vacancy";
        PlayerSettings.bundleVersion = "1.0.0";
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/UI/Resources/RobotIcon.png");
        if (!icon) throw new BuildFailedException("RobotIcon.png could not be loaded.");
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.DarkOnLight;
        PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Static;
        PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.AllSequential;
        PlayerSettings.SplashScreen.backgroundColor = Color.white;
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Build/Build Last Vacancy for Windows")]
    public static void BuildWindows()
    {
        Prepare();
        string folder = Path.Combine(Path.GetTempPath(), "LastVacancyRelease", "Last_Vacancy-WIN");
        Directory.CreateDirectory(folder);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Terrain.unity" },
            locationPathName = Path.Combine(folder, "Last Vacancy.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.StrictMode
        });
        if (report == null || report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException("Last Vacancy Windows build failed. See the build log.");
        Debug.Log("Last Vacancy Windows release built successfully at " + folder);
    }
}
