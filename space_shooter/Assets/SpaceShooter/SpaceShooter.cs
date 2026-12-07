using System.Collections.Generic;
using UnityEngine;

namespace TinySpaceShooter
{
    public sealed class SpaceShooter : MonoBehaviour
    {
        // Assigned by the scene setup command; serialized references retain the shader in builds.
        public Material playerMaterial;
        public Material enemyMaterial;
        public Material bulletMaterial;
        public Camera gameCamera;
        private ShooterSimulation game;
        private Transform player;
        private readonly Dictionary<int, GameObject> visuals = new Dictionary<int, GameObject>();
        private readonly HashSet<int> alive = new HashSet<int>();
        private readonly List<int> removed = new List<int>();
        private float accumulator;
        private GUIStyle titleStyle, textStyle, scoreStyle, buttonStyle;

        private void Start()
        {
            if (!playerMaterial || !enemyMaterial || !bulletMaterial || !gameCamera)
            {
                Debug.LogError("Scene is not configured. Run Tools > Space Shooter > Create Game Scene.");
                enabled = false;
                return;
            }
            Application.targetFrameRate = 60;
            game = new ShooterSimulation(System.Environment.TickCount);
            player = new GameObject("Player").transform;
            player.SetParent(transform, false);
            // A small ship silhouette assembled entirely from Unity cubes.
            AddBlock(player, new Vector3(0f, 0f, 0f), new Vector3(0.32f, 0.8f, 0.2f), playerMaterial);
            AddBlock(player, new Vector3(-0.3f, -0.12f, 0f), new Vector3(0.3f, 0.38f, 0.2f), playerMaterial);
            AddBlock(player, new Vector3(0.3f, -0.12f, 0f), new Vector3(0.3f, 0.38f, 0.2f), playerMaterial);
            SyncVisuals();
        }

        private void Update()
        {
            if (game == null) return;
            // Fixed 16:10 playfield with letterboxing; resizing never changes game bounds.
            const float fieldHeight = 538f / 600f; // Reserve the top 62 UI units for the HUD.
            float aspect = Screen.width / Mathf.Max(1f, Screen.height * fieldHeight);
            const float targetAspect = 1.6f;
            if (aspect >= targetAspect)
            {
                float width = targetAspect / aspect;
                gameCamera.rect = new Rect((1f - width) / 2f, 0f, width, fieldHeight);
            }
            else
            {
                float height = fieldHeight * aspect / targetAspect;
                gameCamera.rect = new Rect(0f, (fieldHeight - height) / 2f, 1f, height);
            }
            if (!Application.isFocused) { accumulator = 0f; return; }
            if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
            if (game.GameOver)
            {
                if (Input.GetKeyDown(KeyCode.R)) Restart();
                return;
            }
            float x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                    - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            float y = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                    - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
            bool fire = Input.GetKey(KeyCode.Space);
            accumulator += Mathf.Min(Time.deltaTime, 0.1f);
            while (accumulator >= ShooterSimulation.FixedStep)
            {
                game.Tick(ShooterSimulation.FixedStep, x, y, fire);
                accumulator -= ShooterSimulation.FixedStep;
            }
            SyncVisuals();
        }

        private void Restart()
        {
            foreach (GameObject visual in visuals.Values) { visual.SetActive(false); Destroy(visual); }
            visuals.Clear();
            game.Reset();
            accumulator = 0f;
            SyncVisuals();
        }

        private void SyncVisuals()
        {
            player.position = new Vector3(game.PlayerX, game.PlayerY, 0f);
            alive.Clear();
            foreach (ShooterSimulation.Body body in game.Enemies) SyncBody(body, true);
            foreach (ShooterSimulation.Body body in game.Bullets) SyncBody(body, false);
            removed.Clear();
            foreach (KeyValuePair<int, GameObject> pair in visuals)
                if (!alive.Contains(pair.Key)) removed.Add(pair.Key);
            foreach (int id in removed) { Destroy(visuals[id]); visuals.Remove(id); }
        }

        private void SyncBody(ShooterSimulation.Body body, bool enemy)
        {
            alive.Add(body.Id);
            GameObject visual;
            if (!visuals.TryGetValue(body.Id, out visual))
            {
                visual = new GameObject(enemy ? "Enemy" : "Bullet");
                visual.transform.SetParent(transform, false);
                if (enemy)
                {
                    AddBlock(visual.transform, Vector3.zero, new Vector3(1f, 0.4f, 0.2f), enemyMaterial);
                    AddBlock(visual.transform, new Vector3(-0.35f, -0.2f, 0f), new Vector3(0.2f, 0.3f, 0.2f), enemyMaterial);
                    AddBlock(visual.transform, new Vector3(0.35f, -0.2f, 0f), new Vector3(0.2f, 0.3f, 0.2f), enemyMaterial);
                }
                else AddBlock(visual.transform, Vector3.zero, new Vector3(0.16f, 0.44f, 0.15f), bulletMaterial);
                visuals.Add(body.Id, visual);
            }
            visual.transform.position = new Vector3(body.X, body.Y, 0f);
        }

        private static void AddBlock(Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.transform.localScale = scale;
            // Collision lives in the fixed-step simulation, not in Unity physics.
            Destroy(block.GetComponent<Collider>());
            block.GetComponent<Renderer>().sharedMaterial = material;
        }

        private void OnGUI()
        {
            if (game == null) return;
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 42, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                textStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
                scoreStyle = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold };
                buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 22 };
            }
            Matrix4x4 savedMatrix = GUI.matrix;
            Color savedColor = GUI.color;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 960f, Screen.height / 600f, 1f));
            GUI.color = new Color(0f, 0f, 0f, 0.8f);
            GUI.DrawTexture(new Rect(0, 0, 960, 62), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(20, 12, 230, 40), "SCORE  " + game.Score, scoreStyle);
            GUI.Label(new Rect(270, 16, 670, 34), "WASD / Arrows: move   •   Space: shoot   •   Esc: quit", textStyle);
            if (game.GameOver)
            {
                GUI.color = new Color(0.015f, 0.025f, 0.05f, 0.97f);
                GUI.DrawTexture(new Rect(200, 165, 560, 285), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(220, 185, 520, 65), "GAME OVER", titleStyle);
                GUI.Label(new Rect(220, 260, 520, 35), game.EndReason, textStyle);
                GUI.Label(new Rect(220, 300, 520, 35), "Final score: " + game.Score, textStyle);
                if (GUI.Button(new Rect(340, 360, 280, 55), "Restart  [R]", buttonStyle)) Restart();
            }
            else if (!Application.isFocused)
                GUI.Label(new Rect(200, 270, 560, 60), "Paused — click the game to continue", textStyle);
            GUI.matrix = savedMatrix;
            GUI.color = savedColor;
        }
    }
}
