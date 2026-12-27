using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceShooter.Editor
{
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";
        private const string OutputPath = "Builds/Windows/SpaceShooter.exe";

        static ProjectSetup() { EditorApplication.delayCall += Configure; }

        [MenuItem("Space Shooter/Apply Project Settings")]
        public static void Configure()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            PlayerSettings.companyName = "Space Shooter";
            PlayerSettings.productName = "Space Shooter";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            // Use the built-in keyboard input API, not the optional Input System package.
            UnityEngine.Object[] settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (settings.Length > 0)
            {
                var serialized = new SerializedObject(settings[0]);
                SerializedProperty input = serialized.FindProperty("activeInputHandler");
                if (input != null && input.intValue != 0)
                {
                    input.intValue = 0;
                    serialized.ApplyModifiedProperties();
                }
            }

            // All renderers are created at runtime, so explicitly prevent sprite-shader stripping.
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) throw new InvalidOperationException("Built-in Sprites/Default shader is missing.");
            UnityEngine.Object[] graphics = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (graphics.Length > 0)
            {
                var serialized = new SerializedObject(graphics[0]);
                SerializedProperty shaders = serialized.FindProperty("m_AlwaysIncludedShaders");
                if (shaders == null) throw new InvalidOperationException("Cannot configure included shaders.");
                bool found = false;
                for (int i = 0; i < shaders.arraySize; i++)
                    if (shaders.GetArrayElementAtIndex(i).objectReferenceValue == shader) found = true;
                if (!found)
                {
                    int index = shaders.arraySize;
                    shaders.InsertArrayElementAtIndex(index);
                    shaders.GetArrayElementAtIndex(index).objectReferenceValue = shader;
                    serialized.ApplyModifiedProperties();
                }
            }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Space Shooter/Build Windows x64")]
        public static void BuildWindows()
        {
            Configure();
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Install Windows Build Support for this Unity Editor using Unity Hub.");
            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Windows build failed: " + report.summary.result);
            Debug.Log("Windows build created at " + Path.GetFullPath(OutputPath));
        }

        // For Unity's -executeMethod option; errors produce a nonzero batch-mode exit.
        public static void BuildWindowsBatch() { BuildWindows(); }
    }
}
