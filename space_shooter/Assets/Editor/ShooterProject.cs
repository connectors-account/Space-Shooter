using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpaceShooter.Editor
{
    [InitializeOnLoad]
    public static class ShooterProject
    {
        private const string ScenePath = "Assets/Scenes/Game.unity";

        static ShooterProject()
        {
            EditorApplication.delayCall += FirstOpen;
        }

        private static void FirstOpen()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            if (!File.Exists(ScenePath)) Setup();
        }

        [MenuItem("Space Shooter/Set Up Game")]
        public static void Setup()
        {
            Configure();
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                // Additive creation never discards an unrelated, unsaved scene.
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new BuildFailedException("Could not save the generated game scene.");
                EditorSceneManager.CloseScene(scene, true);
                AssetDatabase.Refresh();
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("Space Shooter setup complete. Open Assets/Scenes/Game.unity and press Play.");
        }

        private static void Configure()
        {
            PlayerSettings.companyName = "SpaceShooter";
            PlayerSettings.productName = "Space Shooter";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            // No Input System package is needed; controls use Input.GetKey directly.
            Object[] settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (settings.Length == 0) throw new BuildFailedException("Player settings could not be loaded.");
            SerializedObject serialized = new SerializedObject(settings[0]);
            SerializedProperty input = serialized.FindProperty("activeInputHandler");
            if (input == null) throw new BuildFailedException("Active Input Handling setting was not found.");
            input.intValue = 0; // Input Manager (Old)
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Space Shooter/Build Windows (64-bit)")]
        public static void BuildWindows()
        {
            Setup();
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Install Windows Build Support for this Unity editor in Unity Hub.");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64
                && !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Could not switch to Windows. Select Windows in Build Profiles and retry.");
            Directory.CreateDirectory("Builds/Windows");
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Windows/SpaceShooter.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Windows build failed: " + report.summary.result + ". Check the Unity Console.");
            Debug.Log("Windows build succeeded: " + Path.GetFullPath("Builds/Windows/SpaceShooter.exe"));
        }
    }
}
