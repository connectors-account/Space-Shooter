using System.Collections.Generic;
using UnityEngine;

namespace SpaceShooter
{
    // The Main scene needs only this component. No prefab, sprite or UI wiring.
    public sealed class GameController : MonoBehaviour
    {
        private GameSimulation game;
        private Camera gameCamera;
        private Sprite square;
        private Transform player;
        private readonly Dictionary<int, Transform> enemyViews = new Dictionary<int, Transform>();
        private readonly Dictionary<int, Transform> bulletViews = new Dictionary<int, Transform>();
        private readonly HashSet<int> liveIds = new HashSet<int>();
        private readonly List<int> removedIds = new List<int>();
        private GUIStyle titleStyle, bodyStyle, scoreStyle, buttonStyle;
        private bool focused = true;
        private int screenWidth, screenHeight;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            game = new GameSimulation();
            // White built-in texture + tint: no imported art, materials or audio.
            square = Sprite.Create(Texture2D.whiteTexture,
                new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
                new Vector2(.5f, .5f), Texture2D.whiteTexture.width);
            var cameraObject = new GameObject("Game Camera");
            cameraObject.transform.SetParent(transform);
            cameraObject.transform.localPosition = new Vector3(0, 0, -10);
            gameCamera = cameraObject.AddComponent<Camera>();
            gameCamera.orthographic = true;
            gameCamera.orthographicSize = GameSimulation.HalfHeight;
            gameCamera.clearFlags = CameraClearFlags.SolidColor;
            gameCamera.backgroundColor = new Color(.025f, .04f, .085f);
            gameCamera.nearClipPlane = .1f;
            gameCamera.farClipPlane = 30f;
            // Deliberately no AudioListener, AudioSource, or sound assets.
            player = MakeShip("Player", new Color(.2f, .85f, 1f), true);
            UpdateViewport();
            SyncViews();
        }

        private void Update()
        {
            if (screenWidth != Screen.width || screenHeight != Screen.height) UpdateViewport();
            if (Input.GetKeyDown(KeyCode.Escape))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
                return;
            }
            if (game.IsGameOver)
            {
                if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Return)) Restart();
                return;
            }
            if (!focused) return;
            float x = (Held(KeyCode.D, KeyCode.RightArrow) ? 1 : 0)
                - (Held(KeyCode.A, KeyCode.LeftArrow) ? 1 : 0);
            float y = (Held(KeyCode.W, KeyCode.UpArrow) ? 1 : 0)
                - (Held(KeyCode.S, KeyCode.DownArrow) ? 1 : 0);
            game.Tick(Time.deltaTime, x, y, Input.GetKey(KeyCode.Space));
            SyncViews();
        }

        private static bool Held(KeyCode a, KeyCode b) { return Input.GetKey(a) || Input.GetKey(b); }
        private void OnApplicationFocus(bool hasFocus) { focused = hasFocus; }
        private void Restart()
        {
            // Clear views before resetting IDs, preventing old entities from surviving restart.
            foreach (Transform item in enemyViews.Values) { item.gameObject.SetActive(false); Destroy(item.gameObject); }
            foreach (Transform item in bulletViews.Values) { item.gameObject.SetActive(false); Destroy(item.gameObject); }
            enemyViews.Clear();
            bulletViews.Clear();
            game.Restart();
            SyncViews();
        }

        private void UpdateViewport()
        {
            screenWidth = Screen.width;
            screenHeight = Screen.height;
            const float targetAspect = 4f / 3f;
            float aspect = (float)screenWidth / Mathf.Max(1, screenHeight);
            if (aspect > targetAspect)
            {
                float width = targetAspect / aspect;
                gameCamera.rect = new Rect((1f - width) / 2f, 0, width, 1);
            }
            else
            {
                float height = aspect / targetAspect;
                gameCamera.rect = new Rect(0, (1f - height) / 2f, 1, height);
            }
            gameCamera.aspect = targetAspect;
        }

        private Transform MakeRectangle(string label, Transform parent, Vector2 size, Color color, int order)
        {
            var item = new GameObject(label);
            item.transform.SetParent(parent, false);
            item.transform.localScale = new Vector3(size.x, size.y, 1);
            var renderer = item.AddComponent<SpriteRenderer>();
            renderer.sprite = square;
            renderer.color = color;
            renderer.sortingOrder = order;
            return item.transform;
        }

        private Transform MakeShip(string label, Color color, bool isPlayer)
        {
            var root = new GameObject(label).transform;
            root.SetParent(transform, false);
            MakeRectangle("Hull", root, new Vector2(.46f, .7f), color, 2);
            MakeRectangle("Wings", root, new Vector2(.9f, .25f), color, 2);
            Transform cockpit = MakeRectangle("Cockpit", root, new Vector2(.2f, .22f),
                new Color(.85f, .96f, 1f), 3);
            cockpit.localPosition = new Vector3(0, isPlayer ? .16f : -.16f, 0);
            return root;
        }

        private void SyncViews()
        {
            player.localPosition = new Vector3(game.PlayerX, game.PlayerY, 0);
            SyncEntities(game.Enemies, enemyViews, true);
            SyncEntities(game.Bullets, bulletViews, false);
        }

        private void SyncEntities(List<GameSimulation.Body> bodies, Dictionary<int, Transform> views, bool enemies)
        {
            liveIds.Clear();
            foreach (GameSimulation.Body body in bodies)
            {
                liveIds.Add(body.Id);
                Transform view;
                if (!views.TryGetValue(body.Id, out view))
                {
                    view = enemies ? MakeShip("Enemy", new Color(1f, .3f, .35f), false)
                        : MakeRectangle("Bullet", transform, new Vector2(.18f, .44f),
                            new Color(1f, .88f, .25f), 1);
                    views.Add(body.Id, view);
                }
                view.localPosition = new Vector3(body.X, body.Y, 0);
            }
            removedIds.Clear();
            foreach (var entry in views) if (!liveIds.Contains(entry.Key)) removedIds.Add(entry.Key);
            foreach (int id in removedIds)
            {
                views[id].gameObject.SetActive(false);
                Destroy(views[id].gameObject);
                views.Remove(id);
            }
        }

        private void OnGUI()
        {
            if (game == null || gameCamera == null) return;
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 42, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
                scoreStyle = new GUIStyle(GUI.skin.label) { fontSize = 23, fontStyle = FontStyle.Bold };
                buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 22 };
                titleStyle.normal.textColor = Color.white;
                bodyStyle.normal.textColor = Color.white;
                scoreStyle.normal.textColor = Color.white;
            }
            Matrix4x4 oldMatrix = GUI.matrix;
            Color oldColor = GUI.color;
            // Paint the unused screen area explicitly, so resized windows never retain old frames.
            GUI.color = Color.black;
            Rect viewport = gameCamera.pixelRect;
            float top = Screen.height - viewport.yMax;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, top), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, top + viewport.height, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, top, viewport.x, viewport.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(viewport.xMax, top, Screen.width - viewport.xMax, viewport.height), Texture2D.whiteTexture);
            float scale = viewport.width / 960f;
            GUI.matrix = Matrix4x4.TRS(new Vector3(viewport.x, top, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            GUI.color = new Color(.02f, .03f, .07f, .94f);
            GUI.DrawTexture(new Rect(0, 0, 960, 64), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(20, 12, 270, 40), "SCORE  " + game.Score, scoreStyle);
            GUI.Label(new Rect(280, 12, 660, 40), "WASD / Arrows: move    Space: fire    Esc: quit", bodyStyle);
            if (game.IsGameOver || !focused)
            {
                GUI.color = new Color(.015f, .025f, .06f, .94f);
                GUI.DrawTexture(new Rect(180, 210, 600, 310), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(180, 235, 600, 65), game.IsGameOver ? "GAME OVER" : "PAUSED", titleStyle);
                GUI.Label(new Rect(180, 305, 600, 40), game.IsGameOver ? game.EndReason : "Return to this window to continue.", bodyStyle);
                if (game.IsGameOver)
                {
                    GUI.Label(new Rect(180, 352, 600, 40), "Final score: " + game.Score, bodyStyle);
                    if (GUI.Button(new Rect(330, 410, 300, 60), "Restart  [R / Enter]", buttonStyle)) Restart();
                }
            }
            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
        }

        private void OnDestroy() { if (square != null) Destroy(square); }
    }
}
