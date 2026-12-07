using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TinySpaceShooter.Editor
{
    public static class SpaceShooterSetup
    {
        private const string Root = "Assets/SpaceShooter";
        private const string ScenePath = Root + "/SpaceShooter.unity";

        [MenuItem("Tools/Space Shooter/Create Game Scene")]
        public static void CreateScene()
        {
#if !ENABLE_LEGACY_INPUT_MANAGER
            EditorUtility.DisplayDialog("Enable keyboard input",
                "In Edit > Project Settings > Player > Other Settings > Configuration, set Active Input Handling to Input Manager (Old) or Both. Restart the Editor if prompted, then run this command again.", "OK");
            return;
#else
            if (UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline != null)
            {
                EditorUtility.DisplayDialog("Built-In renderer required",
                    "Use a Unity 6 3D (Built-In Render Pipeline) project, not Universal 3D or HDRP.", "OK");
                return;
            }
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Recreate game scene?",
                "This replaces the generated SpaceShooter scene and sets it as the only build scene.", "Recreate", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Shader shader = Shader.Find("Unlit/Color");
            if (shader == null) throw new System.InvalidOperationException("The Built-In Unlit/Color shader was not found.");
            if (!AssetDatabase.IsValidFolder(Root + "/Materials")) AssetDatabase.CreateFolder(Root, "Materials");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera camera = new GameObject("Game Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.orthographic = true;
            camera.orthographicSize = ShooterSimulation.HalfHeight;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 30f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.015f, 0.025f, 0.06f);
            // Deliberately no AudioListener, sound assets, physics, prefabs or UI packages.
            SpaceShooter shooter = new GameObject("Space Shooter").AddComponent<SpaceShooter>();
            shooter.gameCamera = camera;
            shooter.playerMaterial = MaterialAt("Player", new Color(0.15f, 0.85f, 1f), shader);
            shooter.enemyMaterial = MaterialAt("Enemy", new Color(1f, 0.22f, 0.28f), shader);
            shooter.bulletMaterial = MaterialAt("Bullet", new Color(1f, 0.87f, 0.2f), shader);
            PlayerSettings.productName = "Space Shooter";
            PlayerSettings.defaultScreenWidth = 960;
            PlayerSettings.defaultScreenHeight = 600;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = shooter.gameObject;
            Debug.Log("Space Shooter scene created and added to the build scene list. Press Play, then click the Game view.");
#endif
        }

        private static Material MaterialAt(string name, Color color, Shader shader)
        {
            string path = Root + "/Materials/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
