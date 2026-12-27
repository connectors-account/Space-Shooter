using System.Collections.Generic;
using UnityEngine;

namespace SpaceShooter
{
    public sealed class SpaceShooterGame : MonoBehaviour
    {
        private readonly Dictionary<int, Transform> views = new Dictionary<int, Transform>();
        private readonly HashSet<int> liveIds = new HashSet<int>();
        private readonly List<int> staleIds = new List<int>();
        private GameModel model;
        private Camera gameCamera;
        private Transform player;
        private Texture2D whiteTexture;
        private Sprite square;
        private float accumulator;
        private GUIStyle titleStyle;
        private GUIStyle textStyle;
        private GUIStyle scoreStyle;
        private GUIStyle buttonStyle;

        // The supplied scene needs no objects, prefabs, Inspector wiring or EventSystem.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (FindObjectOfType<SpaceShooterGame>() == null)
                new GameObject("Space Shooter").AddComponent<SpaceShooterGame>();
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            model = new GameModel();
            gameCamera = new GameObject("Game Camera").AddComponent<Camera>();
            gameCamera.transform.SetParent(transform);
            gameCamera.transform.position = new Vector3(0, 0, -10);
            gameCamera.orthographic = true;
            gameCamera.orthographicSize = GameModel.HalfHeight;
            gameCamera.clearFlags = CameraClearFlags.SolidColor;
            gameCamera.backgroundColor = new Color(0.025f, 0.035f, 0.08f);
            gameCamera.nearClipPlane = 0.1f;
            gameCamera.farClipPlane = 20;
            gameCamera.tag = "MainCamera";
            // A generated solid square is the only visual asset. No art/audio downloads.
            whiteTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            whiteTexture.SetPixel(0, 0, Color.white);
            whiteTexture.Apply();
            square = Sprite.Create(whiteTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1);
            player = CreateShape("Player", GameModel.PlayerWidth, GameModel.PlayerHeight,
                new Color(0.15f, 0.85f, 1f));
            UpdateCamera();
            SyncViews();
        }

        private Transform CreateShape(string label, float width, float height, Color color)
        {
            GameObject shape = new GameObject(label);
            shape.transform.SetParent(transform, false);
            shape.transform.localScale = new Vector3(width, height, 1);
            SpriteRenderer renderer = shape.AddComponent<SpriteRenderer>();
            renderer.sprite = square;
            renderer.color = color;
            return shape.transform;
        }

        private void UpdateCamera()
        {
            // Keep all gameplay visible even when the window's aspect ratio changes.
            float aspect = (float)Mathf.Max(1, Screen.width) / Mathf.Max(1, Screen.height);
            gameCamera.orthographicSize = Mathf.Max(GameModel.HalfHeight + 0.65f,
                (GameModel.HalfWidth + 0.3f) / aspect);
        }

        private void Update()
        {
            UpdateCamera();
            if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
            if (model.IsGameOver)
            {
                if (Input.GetKeyDown(KeyCode.R)) RestartGame();
                return;
            }
            if (!Application.isFocused) { accumulator = 0; return; }
            float horizontal = (Held(KeyCode.D, KeyCode.RightArrow) ? 1 : 0) -
                               (Held(KeyCode.A, KeyCode.LeftArrow) ? 1 : 0);
            float vertical = (Held(KeyCode.W, KeyCode.UpArrow) ? 1 : 0) -
                             (Held(KeyCode.S, KeyCode.DownArrow) ? 1 : 0);
            bool shoot = Input.GetKey(KeyCode.Space);
            accumulator += Mathf.Min(Time.deltaTime, 0.1f);
            while (accumulator >= GameModel.FixedStep && !model.IsGameOver)
            {
                model.Tick(GameModel.FixedStep, horizontal, vertical, shoot);
                accumulator -= GameModel.FixedStep;
            }
            SyncViews();
        }

        private static bool Held(KeyCode a, KeyCode b) { return Input.GetKey(a) || Input.GetKey(b); }

        private void SyncViews()
        {
            player.position = new Vector3(model.PlayerX, model.PlayerY, 0);
            liveIds.Clear();
            SyncBodies(model.Enemies, false);
            SyncBodies(model.Bullets, true);
            staleIds.Clear();
            foreach (KeyValuePair<int, Transform> entry in views)
                if (!liveIds.Contains(entry.Key)) staleIds.Add(entry.Key);
            foreach (int id in staleIds)
            {
                views[id].gameObject.SetActive(false);
                Destroy(views[id].gameObject);
                views.Remove(id);
            }
        }

        private void SyncBodies(IReadOnlyList<GameModel.Body> bodies, bool bullet)
        {
            for (int i = 0; i < bodies.Count; i++)
            {
                GameModel.Body body = bodies[i];
                liveIds.Add(body.Id);
                Transform view;
                if (!views.TryGetValue(body.Id, out view))
                {
                    view = CreateShape(bullet ? "Bullet" : "Enemy",
                        bullet ? GameModel.BulletWidth : GameModel.EnemyWidth,
                        bullet ? GameModel.BulletHeight : GameModel.EnemyHeight,
                        bullet ? new Color(1f, 0.9f, 0.25f) : new Color(1f, 0.3f, 0.25f));
                    views.Add(body.Id, view);
                }
                view.position = new Vector3(body.X, body.Y, 0);
            }
        }

        private void RestartGame()
        {
            foreach (Transform view in views.Values)
            {
                view.gameObject.SetActive(false);
                Destroy(view.gameObject);
            }
            views.Clear();
            model.Restart();
            accumulator = 0;
            SyncViews();
        }

        private void OnApplicationFocus(bool focused) { accumulator = 0; }

        private void OnGUI()
        {
            if (model == null) return;
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 42, alignment = TextAnchor.MiddleCenter };
                textStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
                scoreStyle = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold };
                buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 23 };
                titleStyle.normal.textColor = Color.white;
                textStyle.normal.textColor = Color.white;
                scoreStyle.normal.textColor = Color.white;
            }
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity,
                new Vector3(Screen.width / 1280f, Screen.height / 720f, 1));
            GUI.Label(new Rect(24, 16, 320, 40), "SCORE  " + model.Score, scoreStyle);
            GUI.Label(new Rect(320, 17, 940, 36),
                "WASD / Arrows: move     Space: shoot     Esc: quit", textStyle);
            if (model.IsGameOver)
            {
                Color previousColor = GUI.color;
                GUI.color = new Color(0, 0, 0, 0.88f);
                GUI.DrawTexture(new Rect(0, 0, 1280, 720), whiteTexture);
                GUI.color = previousColor;
                GUI.Label(new Rect(240, 190, 800, 70), "GAME OVER", titleStyle);
                GUI.Label(new Rect(240, 275, 800, 40), model.GameOverReason, textStyle);
                GUI.Label(new Rect(240, 320, 800, 40), "Final score: " + model.Score, textStyle);
                if (GUI.Button(new Rect(480, 395, 320, 65), "Restart (R)", buttonStyle)) RestartGame();
            }
            else
                GUI.Label(new Rect(240, 674, 800, 30),
                    "Shoot the red enemies. Don't collide or let one escape.", textStyle);
            GUI.matrix = previousMatrix;
        }

        private void OnDestroy()
        {
            if (square != null) Destroy(square);
            if (whiteTexture != null) Destroy(whiteTexture);
        }
    }
}
