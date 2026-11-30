using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpaceShooter.Editor
{
    /// <summary>Optional scene reset and a one-command Windows x64 Mono build.</summary>
    public static class SpaceShooterSetup
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Space Shooter/Recreate Main Scene")]
        public static void RecreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Recreate Main Scene",
                "Replace Main.unity with the minimal game scene?", "Replace", "Cancel"))
                return;

            Directory.CreateDirectory("Assets/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Space Shooter").AddComponent<SpaceShooterGame>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            ApplySettings();
            AssetDatabase.SaveAssets();
            Debug.Log("Space Shooter: Main scene recreated. Press Play to start.");
        }

        [MenuItem("Space Shooter/Build Windows x64")]
        public static void BuildWindows()
        {
            if (Application.platform != RuntimePlatform.WindowsEditor)
            {
                EditorUtility.DisplayDialog("Windows build",
                    "Open this project in the Unity Editor on Windows to use this build command.", "OK");
                return;
            }
            if (!File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog("Missing scene",
                    "Choose Space Shooter > Recreate Main Scene, then build again.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            string outputFolder = EditorUtility.OpenFolderPanel(
                "Choose an empty output folder (outside Assets)", "", "");
            if (string.IsNullOrEmpty(outputFolder))
                return;
            string assetsPath = Path.GetFullPath(Application.dataPath).TrimEnd(
                Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string fullOutput = Path.GetFullPath(outputFolder).TrimEnd(
                Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (fullOutput.Equals(assetsPath, System.StringComparison.OrdinalIgnoreCase)
                || fullOutput.StartsWith(assetsPath + Path.DirectorySeparatorChar,
                    System.StringComparison.OrdinalIgnoreCase))
            {
                EditorUtility.DisplayDialog("Invalid output folder",
                    "Choose a folder outside Assets so build files are not imported into the project.", "OK");
                return;
            }

            ApplySettings();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64
                && !EditorUserBuildSettings.SwitchActiveBuildTarget(
                    BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
            {
                Debug.LogError("Could not select Windows x64. Check the installed Unity platform support.");
                return;
            }

            AssetDatabase.SaveAssets();
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Path.Combine(outputFolder, "SpaceShooter.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError("Space Shooter build failed: " + report.summary.result
                    + ". Read the Console for the compiler/build error.");
                return;
            }
            Debug.Log("Windows build succeeded: " + report.summary.outputPath
                + ". Distribute the entire output folder, not only the executable.");
            EditorUtility.RevealInFinder(report.summary.outputPath);
        }

        private static void ApplySettings()
        {
            PlayerSettings.companyName = "SpaceShooter";
            PlayerSettings.productName = "Space Shooter";
            PlayerSettings.defaultScreenWidth = 960;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = false;
            PlayerSettings.runInBackground = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
