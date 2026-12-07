using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SpaceShooter.Editor
{
    public static class WindowsBuild
    {
        [MenuItem("Space Shooter/Build Windows EXE")]
        public static void Build()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
            {
                EditorUtility.DisplayDialog("Windows support missing",
                    "Install Windows build support for this editor in Unity Hub (Installs > editor menu > Add modules), then try again.", "OK");
                return;
            }
            string folder = EditorUtility.SaveFolderPanel("Choose an empty Windows build output folder", "", "SpaceShooterBuild");
            if (string.IsNullOrEmpty(folder)) return;
            string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string destination = Path.GetFullPath(folder);
            if (destination.Equals(project, StringComparison.OrdinalIgnoreCase) ||
                destination.StartsWith(Application.dataPath + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
                destination.Equals(Application.dataPath, StringComparison.OrdinalIgnoreCase))
            {
                EditorUtility.DisplayDialog("Choose another folder", "Do not build into the project root or Assets. Use a separate empty folder.", "OK");
                return;
            }
            PlayerSettings.companyName = "SpaceShooter";
            PlayerSettings.productName = "Space Shooter";
            PlayerSettings.defaultScreenWidth = 960;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = Path.Combine(folder, "SpaceShooter.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result == BuildResult.Succeeded)
                EditorUtility.DisplayDialog("Build succeeded", "SpaceShooter.exe is ready. Keep the entire output folder together when sharing or running it.", "OK");
            else
                EditorUtility.DisplayDialog("Build did not succeed", "See the Unity Console for the build errors.", "OK");
        }
    }
}
