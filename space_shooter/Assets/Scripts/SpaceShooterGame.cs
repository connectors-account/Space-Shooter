using System.Collections.Generic;
using UnityEngine;

namespace SpaceShooter
{
    /// <summary>A self-contained, silent desktop shooter. No prefabs or scene wiring required.</summary>
    public sealed class SpaceShooterGame : MonoBehaviour
    {
        private const float ArenaHalfWidth = 8f;
        private const float ArenaHalfHeight = 6f;
        private const float PlayerSpeed = 5.5f;
        private const float BulletSpeed = 14f;
        private const float EnemySpeed = 2.7f;
        private const float ShotInterval = 0.18f;
        private const float SpawnInterval = 0.9f;
        private static readonly Vector2 PlayerHalfSize = new Vector2(0.45f, 0.45f);
        private static readonly Vector2 BulletHalfSize = new Vector2(0.09f, 0.25f);
        private static readonly Vector2 EnemyHalfSize = new Vector2(0.45f, 0.35f);

        private sealed class Body
        {
            public GameObject View;
            public Vector2 Position;
            public Vector2 Previous;
        }

        private readonly List<Body> bullets = new List<Body>();
        private readonly List<Body> enemies = new List<Body>();
        private Mesh squareMesh;
        private Mesh shipMesh;
        private Material shapeMaterial;
        private MaterialPropertyBlock colourBlock;
        private Camera gameCamera;
        private Body player;
        private float shotTimer;
        private float spawnTimer;
        private int score;
        private bool gameOver;
        private bool focused = true;
        private string gameOverReason = string.Empty;
        private GUIStyle headingStyle;
        private GUIStyle bodyStyle;
        private GUIStyle buttonStyle;

        private void Awake()
        {
            // A Resources reference ensures this shader is included in desktop builds.
            Shader shader = Resources.Load<Shader>("Shape");
            if (shader == null)
            {
                Debug.LogError("Space Shooter: Assets/Resources/Shape.shader is missing.");
                enabled = false;
                return;
            }

            shapeMaterial = new Material(shader);
            colourBlock = new MaterialPropertyBlock();
            squareMesh = MakeMesh(false);
            shipMesh = MakeMesh(true);

            GameObject cameraObject = new GameObject("Game Camera");
            cameraObject.transform.SetParent(transform, false);
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            gameCamera = cameraObject.AddComponent<Camera>();
            gameCamera.orthographic = true;
            gameCamera.orthographicSize = ArenaHalfHeight;
            gameCamera.nearClipPlane = 0.1f;
            gameCamera.farClipPlane = 20f;
            gameCamera.clearFlags = CameraClearFlags.SolidColor;
            gameCamera.backgroundColor = new Color(0.025f, 0.04f, 0.09f);
            // No AudioListener, AudioSource, external art, or physics setup is needed.
            Application.targetFrameRate = 60;
            RestartGame();
        }

        private void Update()
        {
            FitCamera();
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Application.Quit();
                return;
            }

            if (!focused)
                return;

            if (gameOver)
            {
                if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Return))
                    RestartGame();
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Vector2 movement = new Vector2(
                Axis(KeyCode.D, KeyCode.RightArrow, KeyCode.A, KeyCode.LeftArrow),
                Axis(KeyCode.W, KeyCode.UpArrow, KeyCode.S, KeyCode.DownArrow));
            player.Previous = player.Position;
            player.Position += Vector2.ClampMagnitude(movement, 1f) * (PlayerSpeed * dt);
            player.Position = new Vector2(
                Mathf.Clamp(player.Position.x, -ArenaHalfWidth + PlayerHalfSize.x,
                    ArenaHalfWidth - PlayerHalfSize.x),
                Mathf.Clamp(player.Position.y, -ArenaHalfHeight + PlayerHalfSize.y,
                    ArenaHalfHeight - 2.6f));
            Place(player);

            shotTimer -= dt;
            if (Input.GetKey(KeyCode.Space) && shotTimer <= 0f)
            {
                bullets.Add(CreateBody("Bullet", squareMesh,
                    player.Position + Vector2.up * 0.65f, BulletHalfSize,
                    new Color(1f, 0.85f, 0.2f)));
                shotTimer = ShotInterval;
            }

            spawnTimer -= dt;
            if (spawnTimer <= 0f)
            {
                enemies.Add(CreateBody("Enemy", squareMesh,
                    new Vector2(Random.Range(-7.2f, 7.2f), 6.5f), EnemyHalfSize,
                    new Color(1f, 0.25f, 0.32f)));
                spawnTimer = SpawnInterval;
            }

            MoveBodies(bullets, BulletSpeed * dt);
            MoveBodies(enemies, -EnemySpeed * dt);

            // Sweep each bullet against the enemy's relative motion, so fast shots
            // cannot tunnel through an enemy between rendered frames.
            for (int b = bullets.Count - 1; b >= 0; b--)
            {
                for (int e = enemies.Count - 1; e >= 0; e--)
                {
                    if (!SweptHit(bullets[b], BulletHalfSize, enemies[e], EnemyHalfSize))
                        continue;
                    RemoveBody(enemies, e);
                    RemoveBody(bullets, b);
                    score += 10;
                    break;
                }
            }

            for (int e = enemies.Count - 1; e >= 0; e--)
            {
                if (SweptHit(player, PlayerHalfSize, enemies[e], EnemyHalfSize))
                {
                    EndGame("Your ship was hit.");
                    return;
                }
                if (enemies[e].Position.y + EnemyHalfSize.y < -ArenaHalfHeight)
                {
                    EndGame("An enemy got past you.");
                    return;
                }
            }

            for (int b = bullets.Count - 1; b >= 0; b--)
                if (bullets[b].Position.y - BulletHalfSize.y > ArenaHalfHeight)
                    RemoveBody(bullets, b);
        }

        private static float Axis(KeyCode positive, KeyCode positiveAlt,
            KeyCode negative, KeyCode negativeAlt)
        {
            return (Input.GetKey(positive) || Input.GetKey(positiveAlt) ? 1f : 0f)
                 - (Input.GetKey(negative) || Input.GetKey(negativeAlt) ? 1f : 0f);
        }

        private void FitCamera()
        {
            // Keep the full 16 x 12 playfield visible at any desktop aspect ratio.
            float relativeAspect = (Screen.width / (float)Mathf.Max(Screen.height, 1)) / (4f / 3f);
            gameCamera.rect = relativeAspect > 1f
                ? new Rect((1f - 1f / relativeAspect) / 2f, 0f, 1f / relativeAspect, 1f)
                : new Rect(0f, (1f - relativeAspect) / 2f, 1f, relativeAspect);
        }

        private void RestartGame()
        {
            ClearBodies(bullets);
            ClearBodies(enemies);
            if (player != null)
                Destroy(player.View);
            player = CreateBody("Player", shipMesh, new Vector2(0f, -4.5f),
                PlayerHalfSize, new Color(0.2f, 0.85f, 1f));
            score = 0;
            shotTimer = 0f;
            spawnTimer = 1.4f;
            gameOver = false;
            gameOverReason = string.Empty;
            FitCamera();
        }

        private void EndGame(string reason)
        {
            gameOver = true;
            gameOverReason = reason;
        }

        private Body CreateBody(string objectName, Mesh mesh, Vector2 position,
            Vector2 halfSize, Color colour)
        {
            GameObject view = new GameObject(objectName);
            view.transform.SetParent(transform, false);
            view.transform.localScale = new Vector3(halfSize.x * 2f, halfSize.y * 2f, 1f);
            view.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = view.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = shapeMaterial;
            colourBlock.SetColor("_Color", colour);
            renderer.SetPropertyBlock(colourBlock);
            Body body = new Body { View = view, Position = position, Previous = position };
            Place(body);
            return body;
        }

        private static Mesh MakeMesh(bool triangle)
        {
            Mesh mesh = new Mesh { name = triangle ? "Ship Triangle" : "Unit Square" };
            mesh.vertices = triangle
                ? new[] { new Vector3(0f, 0.5f, 0f), new Vector3(-0.5f, -0.5f, 0f),
                    new Vector3(0.5f, -0.5f, 0f) }
                : new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                    new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
            mesh.triangles = triangle ? new[] { 0, 1, 2 } : new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void Place(Body body)
        {
            body.View.transform.localPosition = new Vector3(body.Position.x, body.Position.y, 0f);
        }

        private static void MoveBodies(List<Body> bodies, float distance)
        {
            foreach (Body body in bodies)
            {
                body.Previous = body.Position;
                body.Position += Vector2.up * distance;
                Place(body);
            }
        }

        private static bool SweptHit(Body a, Vector2 aHalfSize, Body b, Vector2 bHalfSize)
        {
            Vector2 start = a.Previous - b.Previous;
            Vector2 end = a.Position - b.Position;
            Vector2 halfSize = aHalfSize + bHalfSize;
            float enter = 0f;
            float exit = 1f;
            return ClipAxis(start.x, end.x - start.x, halfSize.x, ref enter, ref exit)
                && ClipAxis(start.y, end.y - start.y, halfSize.y, ref enter, ref exit);
        }

        private static bool ClipAxis(float start, float delta, float extent,
            ref float enter, ref float exit)
        {
            if (Mathf.Abs(delta) < 0.000001f)
                return Mathf.Abs(start) <= extent;
            float first = (-extent - start) / delta;
            float last = (extent - start) / delta;
            enter = Mathf.Max(enter, Mathf.Min(first, last));
            exit = Mathf.Min(exit, Mathf.Max(first, last));
            return enter <= exit;
        }

        private static void RemoveBody(List<Body> bodies, int index)
        {
            // Deactivate immediately; Unity destroys the object at the end of the frame.
            bodies[index].View.SetActive(false);
            Destroy(bodies[index].View);
            bodies.RemoveAt(index);
        }

        private static void ClearBodies(List<Body> bodies)
        {
            for (int i = bodies.Count - 1; i >= 0; i--)
                RemoveBody(bodies, i);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            focused = hasFocus;
        }

        private void OnGUI()
        {
            if (player == null)
                return;
            if (headingStyle == null)
            {
                headingStyle = new GUIStyle(GUI.skin.label)
                    { fontSize = 36, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                bodyStyle = new GUIStyle(GUI.skin.label)
                    { fontSize = 20, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 22 };
                headingStyle.normal.textColor = Color.white;
                bodyStyle.normal.textColor = Color.white;
            }
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity,
                new Vector3(Screen.width / 960f, Screen.height / 720f, 1f));
            GUI.Box(new Rect(10, 10, 940, 115), GUIContent.none);
            GUI.Label(new Rect(20, 10, 920, 50), "SCORE  " + score, headingStyle);
            GUI.Label(new Rect(20, 62, 920, 55),
                "WASD / Arrows: move    Space: shoot    Esc: quit\nStop every enemy before it reaches the bottom.", bodyStyle);

            if (gameOver)
            {
                GUI.Box(new Rect(230, 220, 500, 280), GUIContent.none);
                GUI.Label(new Rect(250, 240, 460, 55), "GAME OVER", headingStyle);
                GUI.Label(new Rect(250, 305, 460, 65),
                    gameOverReason + "\nFinal score: " + score, bodyStyle);
                if (GUI.Button(new Rect(330, 395, 300, 55), "Restart (R / Enter)", buttonStyle))
                    RestartGame();
            }
            else if (!focused)
            {
                GUI.Box(new Rect(200, 300, 560, 85), GUIContent.none);
                GUI.Label(new Rect(210, 310, 540, 65), "Paused — return to this window to continue.", bodyStyle);
            }
            GUI.matrix = previousMatrix;
        }

        private void OnDestroy()
        {
            if (squareMesh != null) Destroy(squareMesh);
            if (shipMesh != null) Destroy(shipMesh);
            if (shapeMaterial != null) Destroy(shapeMaterial);
        }
    }
}
