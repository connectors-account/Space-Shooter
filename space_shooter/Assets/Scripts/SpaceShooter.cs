using System.Collections.Generic;
using UnityEngine;

namespace MinimalSpaceShooter
{
    // The scene needs only this component. No prefabs, art, physics or UI wiring.
    public sealed class SpaceShooter : MonoBehaviour
    {
        private readonly Dictionary<GameState.Body, Transform> views =
            new Dictionary<GameState.Body, Transform>();
        private readonly List<GameState.Body> removed = new List<GameState.Body>();
        private GameState game;
        private Camera gameCamera;
        private Texture2D whiteTexture;
        private Sprite square;
        private GUIStyle textStyle;
        private GUIStyle titleStyle;
        private GUIStyle buttonStyle;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            game = new GameState(System.Environment.TickCount);

            var cameraObject = new GameObject("Game Camera");
            cameraObject.transform.SetParent(transform);
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            gameCamera = cameraObject.AddComponent<Camera>();
            gameCamera.orthographic = true;
            gameCamera.orthographicSize = GameState.HalfHeight;
            gameCamera.clearFlags = CameraClearFlags.SolidColor;
            gameCamera.backgroundColor = new Color(0.025f, 0.035f, 0.08f);
            gameCamera.nearClipPlane = 0.1f;
            gameCamera.farClipPlane = 20f;
            // Deliberately no AudioListener, AudioSource, or audio assets.

            whiteTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            whiteTexture.SetPixel(0, 0, Color.white);
            whiteTexture.Apply();
            whiteTexture.filterMode = FilterMode.Point;
            square = Sprite.Create(whiteTexture, new Rect(0, 0, 1, 1),
                new Vector2(0.5f, 0.5f), 1f);
            SyncViews();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
            if (game.GameOver)
            {
                if (Input.GetKeyDown(KeyCode.R)) Restart();
                return;
            }
            float x = (Held(KeyCode.D, KeyCode.RightArrow) ? 1f : 0f)
                - (Held(KeyCode.A, KeyCode.LeftArrow) ? 1f : 0f);
            float y = (Held(KeyCode.W, KeyCode.UpArrow) ? 1f : 0f)
                - (Held(KeyCode.S, KeyCode.DownArrow) ? 1f : 0f);
            game.Tick(Time.deltaTime, x, y, Input.GetKey(KeyCode.Space));
            SyncViews();
        }

        private void LateUpdate()
        {
            // Fit the same playfield at every window shape (no cropped controls).
            gameCamera.orthographicSize = Mathf.Max(GameState.HalfHeight,
                GameState.HalfWidth / Mathf.Max(gameCamera.aspect, 0.1f));
        }

        private static bool Held(KeyCode first, KeyCode second)
        {
            return Input.GetKey(first) || Input.GetKey(second);
        }

        private void Restart()
        {
            game.Reset();
            SyncViews();
        }

        private void SyncViews()
        {
            removed.Clear();
            foreach (var pair in views)
                if (pair.Key != game.Player && !game.Bullets.Contains(pair.Key)
                    && !game.Enemies.Contains(pair.Key)) removed.Add(pair.Key);
            foreach (var body in removed)
            {
                // Destroy is deferred; hide now so restart has no ghost objects.
                views[body].gameObject.SetActive(false);
                Destroy(views[body].gameObject);
                views.Remove(body);
            }
            Show(game.Player, "Player", new Color(0.2f, 0.85f, 1f));
            foreach (var body in game.Bullets)
                Show(body, "Bullet", new Color(1f, 0.9f, 0.25f));
            foreach (var body in game.Enemies)
                Show(body, "Enemy", new Color(1f, 0.25f, 0.35f));
        }

        private void Show(GameState.Body body, string label, Color color)
        {
            Transform view;
            if (!views.TryGetValue(body, out view))
            {
                var item = new GameObject(label);
                view = item.transform;
                view.SetParent(transform);
                var renderer = item.AddComponent<SpriteRenderer>();
                renderer.sprite = square;
                renderer.color = color;
                views.Add(body, view);
            }
            view.position = new Vector3(body.X, body.Y, 0f);
            view.localScale = new Vector3(body.Width, body.Height, 1f);
        }

        private void OnGUI()
        {
            if (game == null) return;
            if (textStyle == null)
            {
                textStyle = new GUIStyle(GUI.skin.label) { fontSize = 22 };
                textStyle.normal.textColor = Color.white;
                titleStyle = new GUIStyle(textStyle)
                    { fontSize = 36, alignment = TextAnchor.MiddleCenter };
                buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 22 };
            }
            Matrix4x4 previousMatrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 800f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 800f * scale) / 2f,
                (Screen.height - 900f * scale) / 2f, 0f), Quaternion.identity,
                new Vector3(scale, scale, 1f));
            GUI.Box(new Rect(10, 10, 780, 80), GUIContent.none);
            GUI.Label(new Rect(24, 18, 740, 30), "SPACE SHOOTER     Score: " + game.Score, textStyle);
            GUI.Label(new Rect(24, 50, 740, 30), "WASD / Arrows: move    Space: fire    Esc: quit", textStyle);
            if (game.GameOver)
            {
                GUI.Box(new Rect(130, 315, 540, 270), GUIContent.none);
                GUI.Label(new Rect(150, 330, 500, 60), "GAME OVER", titleStyle);
                GUI.Label(new Rect(160, 400, 480, 35), game.EndReason, textStyle);
                GUI.Label(new Rect(160, 445, 480, 35), "Final score: " + game.Score, textStyle);
                if (GUI.Button(new Rect(190, 505, 420, 55), "Restart (R)", buttonStyle)) Restart();
            }
            GUI.matrix = previousMatrix;
        }

        private void OnDestroy()
        {
            if (square != null) Destroy(square);
            if (whiteTexture != null) Destroy(whiteTexture);
        }
    }
}
