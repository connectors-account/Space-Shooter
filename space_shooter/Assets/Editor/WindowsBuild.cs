using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Optional convenience menu; this editor-only file is excluded from the player.
public static class WindowsBuild
{
    [MenuItem("Space Shooter/Build Windows x86_64")]
    public static void Build()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
        {
            EditorUtility.DisplayDialog("Select Windows first",
                "Open File > Build Settings. Select PC, Mac & Linux Standalone, " +
                "Target Platform Windows, Architecture Intel 64-bit, then Switch Platform. " +
                "Run this menu again after Unity finishes switching.", "OK");
            return;
        }
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.defaultScreenWidth = 960;
        PlayerSettings.defaultScreenHeight = 600;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        Directory.CreateDirectory("Builds/Windows");
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = "Builds/Windows/SpaceShooter.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException("Windows build did not succeed: " + report.summary.result);
        Debug.Log("Windows x86_64 build succeeded: " + Path.GetFullPath("Builds/Windows/SpaceShooter.exe"));
    }
}
