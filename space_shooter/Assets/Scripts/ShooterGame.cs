using System.Collections.Generic;
using UnityEngine;

namespace SpaceShooter
{
    public sealed class ShooterGame : MonoBehaviour
    {
        private ShooterModel model;
        private Sprite square;
        private Transform ship;
        private Camera gameCamera;
        private float accumulator;
        private readonly Dictionary<int, GameObject> visuals = new Dictionary<int, GameObject>();
        private readonly HashSet<int> liveIds = new HashSet<int>();
        private readonly List<int> removedIds = new List<int>();
        private GUIStyle scoreStyle, hintStyle, titleStyle, textStyle, buttonStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            // The generated scene is deliberately empty: no manual wiring or prefab setup.
            new GameObject("Space Shooter").AddComponent<ShooterGame>();
        }

        private void Awake()
        {
            model = new ShooterModel();
            Application.targetFrameRate = 60;
            GameObject cameraObject = new GameObject("Game Camera", typeof(Camera));
            cameraObject.transform.SetParent(transform);
            gameCamera = cameraObject.GetComponent<Camera>();
            gameCamera.orthographic = true;
            gameCamera.orthographicSize = ShooterModel.HalfHeight;
            gameCamera.transform.position = new Vector3(0f, 0f, -10f);
            gameCamera.clearFlags = CameraClearFlags.SolidColor;
            gameCamera.backgroundColor = new Color(0.025f, 0.035f, 0.075f);
            square = Sprite.Create(Texture2D.whiteTexture,
                new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
                new Vector2(0.5f, 0.5f), Texture2D.whiteTexture.width);
            ship = CreateShape("Player", new Color(0.15f, 0.85f, 1f), model.Player).transform;
            SyncVisuals();
            ResizeViewport();
        }

        private void Update()
        {
            ResizeViewport();
            if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
            if (model.GameOver)
            {
                if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Return)) Restart();
                return;
            }
            if (!Application.isFocused) { accumulator = 0f; return; }
            float horizontal = (Held(KeyCode.D, KeyCode.RightArrow) ? 1f : 0f)
                - (Held(KeyCode.A, KeyCode.LeftArrow) ? 1f : 0f);
            float vertical = (Held(KeyCode.W, KeyCode.UpArrow) ? 1f : 0f)
                - (Held(KeyCode.S, KeyCode.DownArrow) ? 1f : 0f);
            accumulator += Mathf.Min(Time.deltaTime, 0.1f);
            while (accumulator >= ShooterModel.FixedStep)
            {
                model.Step(ShooterModel.FixedStep, horizontal, vertical, Input.GetKey(KeyCode.Space));
                accumulator -= ShooterModel.FixedStep;
            }
            SyncVisuals();
        }

        private static bool Held(KeyCode a, KeyCode b)
        {
            return Input.GetKey(a) || Input.GetKey(b);
        }

        private void ResizeViewport()
        {
            float ratio = (float)Screen.width / Mathf.Max(1, Screen.height);
            const float target = 16f / 9f;
            if (ratio >= target)
            {
                float width = target / ratio;
                gameCamera.rect = new Rect((1f - width) / 2f, 0f, width, 1f);
            }
            else
            {
                float height = ratio / target;
                gameCamera.rect = new Rect(0f, (1f - height) / 2f, 1f, height);
            }
            gameCamera.aspect = target;
        }

        private GameObject CreateShape(string label, Color color, ShooterModel.Body body)
        {
            GameObject shape = new GameObject(label, typeof(SpriteRenderer));
            shape.transform.SetParent(transform);
            SpriteRenderer renderer = shape.GetComponent<SpriteRenderer>();
            renderer.sprite = square;
            renderer.color = color;
            shape.transform.localScale = new Vector3(body.HalfX * 2f, body.HalfY * 2f, 1f);
            shape.transform.position = new Vector3(body.X, body.Y, 0f);
            return shape;
        }

        private void SyncVisuals()
        {
            ship.position = new Vector3(model.Player.X, model.Player.Y, 0f);
            liveIds.Clear();
            foreach (ShooterModel.Body bullet in model.Bullets)
                SyncBody(bullet, "Shot", new Color(1f, 0.9f, 0.25f));
            foreach (ShooterModel.Body enemy in model.Enemies)
                SyncBody(enemy, "Enemy", new Color(1f, 0.3f, 0.35f));
            removedIds.Clear();
            foreach (KeyValuePair<int, GameObject> visual in visuals)
                if (!liveIds.Contains(visual.Key)) removedIds.Add(visual.Key);
            foreach (int id in removedIds)
            {
                visuals[id].SetActive(false);
                Destroy(visuals[id]);
                visuals.Remove(id);
            }
        }

        private void SyncBody(ShooterModel.Body body, string label, Color color)
        {
            liveIds.Add(body.Id);
            GameObject visual;
            if (!visuals.TryGetValue(body.Id, out visual))
            {
                visual = CreateShape(label, color, body);
                visuals.Add(body.Id, visual);
            }
            visual.transform.position = new Vector3(body.X, body.Y, 0f);
        }

        private void Restart()
        {
            foreach (GameObject visual in visuals.Values)
            {
                visual.SetActive(false);
                Destroy(visual);
            }
            visuals.Clear();
            model.Restart();
            accumulator = 0f;
            SyncVisuals();
        }

        private void OnGUI()
        {
            if (model == null) return;
            if (scoreStyle == null)
            {
                scoreStyle = Style(28, TextAnchor.UpperLeft, FontStyle.Bold);
                hintStyle = Style(16, TextAnchor.LowerCenter, FontStyle.Normal);
                titleStyle = Style(36, TextAnchor.MiddleCenter, FontStyle.Bold);
                textStyle = Style(20, TextAnchor.MiddleCenter, FontStyle.Normal);
                buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 22 };
            }
            Rect viewport = gameCamera.pixelRect;
            float scale = viewport.width / 1280f;
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(viewport.x, Screen.height - viewport.yMax, 0f),
                Quaternion.identity, new Vector3(scale, scale, 1f));
            GUI.Label(new Rect(24, 16, 500, 48), "SCORE  " + model.Score, scoreStyle);
            GUI.Label(new Rect(0, 672, 1280, 30),
                "WASD / Arrows: move   |   Hold Space: shoot   |   Esc: quit", hintStyle);
            if (model.GameOver)
            {
                GUI.Box(new Rect(390, 200, 500, 300), GUIContent.none);
                GUI.Label(new Rect(410, 218, 460, 56), "GAME OVER", titleStyle);
                GUI.Label(new Rect(410, 280, 460, 38), model.EndReason, textStyle);
                GUI.Label(new Rect(410, 324, 460, 38), "Final score: " + model.Score, textStyle);
                if (GUI.Button(new Rect(480, 388, 320, 56), "Restart (R / Enter)", buttonStyle)) Restart();
            }
            GUI.matrix = previous;
        }

        private static GUIStyle Style(int size, TextAnchor alignment, FontStyle weight)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label)
            {
                fontSize = size, alignment = alignment, fontStyle = weight
            };
            style.normal.textColor = Color.white;
            return style;
        }

        private void OnApplicationFocus(bool focused)
        {
            accumulator = 0f;
        }

        private void OnDestroy()
        {
            if (square != null) Destroy(square);
        }
    }
}
