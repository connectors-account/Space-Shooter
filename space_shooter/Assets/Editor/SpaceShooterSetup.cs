using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceShooter.Editor
{
    public static class SpaceShooterSetup
    {
        private const string ScenePath = "Assets/Scenes/Game.unity";

        [MenuItem("Space Shooter/Create or Open Game Scene")]
        public static void CreateOrOpenScene() { PrepareScene(); }

        private static bool PrepareScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            Configure();
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new IOException("Could not save the game scene.");
            }
            else EditorSceneManager.OpenScene(ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Game scene ready. Press Play. No GameObjects need to be added.");
            return true;
        }

        private static void Configure()
        {
            PlayerSettings.companyName = "SpaceShooter";
            PlayerSettings.productName = "Space Shooter";
            PlayerSettings.defaultScreenWidth = 960;
            PlayerSettings.defaultScreenHeight = 540;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            GraphicsSettings.defaultRenderPipeline = null;
            // Shader.Find alone does not guarantee shader inclusion in a standalone player.
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) throw new BuildFailedException("Built-in Sprites/Default shader is unavailable.");
            Object[] settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (settings.Length == 0) throw new BuildFailedException("GraphicsSettings.asset is unavailable.");
            SerializedObject graphics = new SerializedObject(settings[0]);
            SerializedProperty shaders = graphics.FindProperty("m_AlwaysIncludedShaders");
            if (shaders == null) throw new BuildFailedException("Always Included Shaders setting is unavailable.");
            for (int i = 0; i < shaders.arraySize; i++)
                if (shaders.GetArrayElementAtIndex(i).objectReferenceValue == shader) return;
            int index = shaders.arraySize;
            shaders.InsertArrayElementAtIndex(index);
            shaders.GetArrayElementAtIndex(index).objectReferenceValue = shader;
            graphics.ApplyModifiedProperties();
        }

        [MenuItem("Space Shooter/Build Windows x86-64")]
        public static void BuildWindows()
        {
            if (!PrepareScene()) return;
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
            {
                EditorUtility.DisplayDialog("Windows module required",
                    "Install Windows Build Support for this Unity editor in Unity Hub, then try again.", "OK");
                return;
            }
            string folder = EditorUtility.SaveFolderPanel("Choose Windows build folder", "", "SpaceShooter-Windows");
            if (string.IsNullOrEmpty(folder)) return;
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { ScenePath },
                locationPathName = Path.Combine(folder, "SpaceShooter.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Windows build did not succeed. See the Unity Console.");
            EditorUtility.RevealInFinder(Path.Combine(folder, "SpaceShooter.exe"));
        }
    }
}
