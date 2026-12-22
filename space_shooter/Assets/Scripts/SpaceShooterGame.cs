using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceShooter
{
    // No scene references, prefabs, imported assets, physics components or audio required.
    public sealed class SpaceShooterGame : MonoBehaviour
    {
        private const float Step = 1f / 120f;
        private const float Aspect = 16f / 9f;
        private readonly List<Transform> bulletViews = new List<Transform>();
        private readonly List<Transform> enemyViews = new List<Transform>();
        private GameModel model;
        private Camera gameCamera;
        private Transform player;
        private Mesh triangle;
        private Mesh square;
        private Material playerMaterial;
        private Material enemyMaterial;
        private Material bulletMaterial;
        private float accumulator;
        private bool focused = true;
        private GUIStyle heading;
        private GUIStyle label;
        private GUIStyle button;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (FindObjectOfType<SpaceShooterGame>() == null)
                new GameObject("Space Shooter").AddComponent<SpaceShooterGame>();
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            model = new GameModel(Environment.TickCount);
            // A blank scene is recommended; disable template cameras to avoid double rendering.
            foreach (Camera existing in Camera.allCameras) existing.enabled = false;
            GameObject cameraObject = new GameObject("Game Camera");
            cameraObject.transform.SetParent(transform, false);
            gameCamera = cameraObject.AddComponent<Camera>();
            gameCamera.transform.position = new Vector3(0f, 0f, -10f);
            gameCamera.orthographic = true;
            gameCamera.orthographicSize = GameModel.HalfHeight;
            gameCamera.clearFlags = CameraClearFlags.SolidColor;
            gameCamera.backgroundColor = new Color(0.025f, 0.035f, 0.075f);
            gameCamera.nearClipPlane = 0.1f;
            gameCamera.farClipPlane = 20f;

            square = CreateMesh("Square", new[] {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f)
            }, new[] { 0, 1, 2, 0, 2, 3 });
            triangle = CreateMesh("Ship", new[] {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(0f, 0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f)
            }, new[] { 0, 1, 2 });
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
                throw new InvalidOperationException("Sprites/Default shader missing. Run Space Shooter > Create or Open Game Scene before building.");
            playerMaterial = MakeMaterial(shader, new Color(0.1f, 0.85f, 1f));
            enemyMaterial = MakeMaterial(shader, new Color(1f, 0.25f, 0.35f));
            bulletMaterial = MakeMaterial(shader, new Color(1f, 0.88f, 0.25f));
            player = CreateView("Player", triangle, playerMaterial,
                GameModel.PlayerHalfWidth * 2f, GameModel.PlayerHalfHeight * 2f);
            SyncViews();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
            if (!focused) return;
            if (model.GameOver)
            {
                if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Return)) Restart();
                return;
            }
            float x = (Held(KeyCode.D, KeyCode.RightArrow) ? 1f : 0f)
                - (Held(KeyCode.A, KeyCode.LeftArrow) ? 1f : 0f);
            float y = (Held(KeyCode.W, KeyCode.UpArrow) ? 1f : 0f)
                - (Held(KeyCode.S, KeyCode.DownArrow) ? 1f : 0f);
            accumulator += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            while (accumulator >= Step)
            {
                model.Tick(Step, x, y, Input.GetKey(KeyCode.Space));
                accumulator -= Step;
            }
            SyncViews();
        }

        private void LateUpdate()
        {
            // Fixed playfield: resizing the desktop window never changes movement bounds.
            float windowAspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            if (windowAspect > Aspect)
            {
                float width = Aspect / windowAspect;
                gameCamera.rect = new Rect((1f - width) / 2f, 0f, width, 1f);
            }
            else
            {
                float height = windowAspect / Aspect;
                gameCamera.rect = new Rect(0f, (1f - height) / 2f, 1f, height);
            }
            gameCamera.aspect = Aspect;
        }

        private static bool Held(KeyCode a, KeyCode b) { return Input.GetKey(a) || Input.GetKey(b); }
        private void OnApplicationFocus(bool hasFocus) { focused = hasFocus; accumulator = 0f; }
        private void Restart() { model.Restart(); accumulator = 0f; SyncViews(); }

        private void SyncViews()
        {
            player.position = new Vector3(model.PlayerX, model.PlayerY, 0f);
            SyncList(bulletViews, model.Bullets, "Bullet", bulletMaterial,
                GameModel.BulletHalfWidth * 2f, GameModel.BulletHalfHeight * 2f);
            SyncList(enemyViews, model.Enemies, "Enemy", enemyMaterial,
                GameModel.EnemyHalfSize * 2f, GameModel.EnemyHalfSize * 2f);
        }

        private void SyncList(List<Transform> views, List<GameModel.Body> bodies,
            string viewName, Material material, float width, float height)
        {
            while (views.Count < bodies.Count)
                views.Add(CreateView(viewName, square, material, width, height));
            for (int i = views.Count - 1; i >= bodies.Count; i--)
            {
                views[i].gameObject.SetActive(false);
                Destroy(views[i].gameObject);
                views.RemoveAt(i);
            }
            for (int i = 0; i < bodies.Count; i++)
                views[i].position = new Vector3(bodies[i].X, bodies[i].Y, 0f);
        }

        private Transform CreateView(string viewName, Mesh mesh, Material material, float width, float height)
        {
            GameObject view = new GameObject(viewName);
            view.transform.SetParent(transform, false);
            view.transform.localScale = new Vector3(width, height, 1f);
            view.AddComponent<MeshFilter>().sharedMesh = mesh;
            view.AddComponent<MeshRenderer>().sharedMaterial = material;
            return view.transform;
        }

        private static Mesh CreateMesh(string meshName, Vector3[] vertices, int[] indices)
        {
            Mesh mesh = new Mesh { name = meshName, vertices = vertices, triangles = indices };
            // Sprites/Default multiplies the material tint by each vertex colour.
            Color[] colors = new Color[vertices.Length];
            Vector2[] uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                colors[i] = Color.white;
                uv[i] = new Vector2(vertices[i].x + 0.5f, vertices[i].y + 0.5f);
            }
            mesh.colors = colors;
            mesh.uv = uv;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Material MakeMaterial(Shader shader, Color color)
        { return new Material(shader) { color = color }; }

        private void OnGUI()
        {
            if (model == null) return;
            if (heading == null)
            {
                heading = new GUIStyle(GUI.skin.label) { fontSize = 40, alignment = TextAnchor.MiddleCenter };
                label = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
                button = new GUIStyle(GUI.skin.button) { fontSize = 22 };
            }
            Matrix4x4 previous = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 960f * scale) / 2f,
                (Screen.height - 540f * scale) / 2f, 0f), Quaternion.identity, Vector3.one * scale);
            GUI.Label(new Rect(20f, 10f, 920f, 32f), "SCORE  " + model.Score, label);
            GUI.Label(new Rect(20f, 500f, 920f, 30f),
                "WASD / Arrows: move    Space: shoot    Esc: quit", label);
            if (model.GameOver || !focused)
            {
                GUI.Box(new Rect(230f, 150f, 500f, 240f), GUIContent.none);
                GUI.Label(new Rect(240f, 165f, 480f, 60f), model.GameOver ? "GAME OVER" : "PAUSED", heading);
                GUI.Label(new Rect(240f, 230f, 480f, 36f),
                    model.GameOver ? model.EndReason + "  Score: " + model.Score : "Return to the game window to continue.", label);
                if (model.GameOver)
                {
                    if (GUI.Button(new Rect(330f, 290f, 300f, 48f), "Restart (R / Enter)", button)) Restart();
                }
            }
            GUI.matrix = previous;
        }

        private void OnDestroy()
        {
            if (triangle != null) Destroy(triangle);
            if (square != null) Destroy(square);
            if (playerMaterial != null) Destroy(playerMaterial);
            if (enemyMaterial != null) Destroy(enemyMaterial);
            if (bulletMaterial != null) Destroy(bulletMaterial);
        }
    }
}
