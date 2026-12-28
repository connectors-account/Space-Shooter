using System.Collections.Generic;
using UnityEngine;

// The scene needs only this component. Everything visible is created at runtime.
public sealed class SpaceShooter : MonoBehaviour
{
    private const float PlayerSpeed = 7f;
    private const float BulletSpeed = 14f;
    private const float EnemySpeed = 2.4f;
    private const float ShotInterval = 0.18f;
    private const float SpawnInterval = 0.85f;
    private const float HalfHeight = 6f;
    private const float MaxStep = 1f / 120f;
    private static readonly Vector2 PlayerSize = new Vector2(0.8f, 0.65f);
    private static readonly Vector2 BulletSize = new Vector2(0.14f, 0.4f);
    private static readonly Vector2 EnemySize = new Vector2(0.85f, 0.65f);

    private sealed class Actor
    {
        public Transform Transform;
        public Vector2 Size;
    }

    private readonly List<Actor> bullets = new List<Actor>();
    private readonly List<Actor> enemies = new List<Actor>();
    private Camera gameCamera;
    private Texture2D whiteTexture;
    private Sprite square;
    private Actor player;
    private float shotTimer;
    private float spawnTimer;
    private int score;
    private bool gameOver;
    private string endReason;
    private GUIStyle headingStyle;
    private GUIStyle textStyle;
    private GUIStyle buttonStyle;

    private float HalfWidth { get { return HalfHeight * gameCamera.aspect; } }

    private void Start()
    {
        Application.targetFrameRate = 60;
        Application.runInBackground = false;
        gameCamera = new GameObject("Game Camera", typeof(Camera)).GetComponent<Camera>();
        gameCamera.transform.SetParent(transform, false);
        gameCamera.transform.localPosition = new Vector3(0f, 0f, -10f);
        gameCamera.orthographic = true;
        gameCamera.orthographicSize = HalfHeight;
        gameCamera.clearFlags = CameraClearFlags.SolidColor;
        gameCamera.backgroundColor = new Color(0.025f, 0.04f, 0.09f);
        gameCamera.nearClipPlane = 0.1f;
        gameCamera.farClipPlane = 30f;

        whiteTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        whiteTexture.SetPixel(0, 0, Color.white);
        whiteTexture.Apply();
        whiteTexture.filterMode = FilterMode.Point;
        square = Sprite.Create(whiteTexture, new Rect(0, 0, 1, 1),
            new Vector2(0.5f, 0.5f), 1f);
        player = CreateActor("Player", Vector2.zero, PlayerSize,
            new Color(0.15f, 0.85f, 1f));
        AddDetail(player, new Vector2(0f, 0.4f), new Vector2(0.3f, 0.5f), Color.white);
        Restart();
    }

    private Actor CreateActor(string actorName, Vector2 position, Vector2 size, Color color)
    {
        var obj = new GameObject(actorName, typeof(SpriteRenderer));
        obj.transform.SetParent(transform, false);
        obj.transform.position = new Vector3(position.x, position.y, 0f);
        obj.transform.localScale = new Vector3(size.x, size.y, 1f);
        var renderer = obj.GetComponent<SpriteRenderer>();
        renderer.sprite = square;
        renderer.color = color;
        return new Actor { Transform = obj.transform, Size = size };
    }

    private void AddDetail(Actor actor, Vector2 position, Vector2 size, Color color)
    {
        var obj = new GameObject("Marking", typeof(SpriteRenderer));
        obj.transform.SetParent(actor.Transform, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = new Vector3(size.x, size.y, 1f);
        var renderer = obj.GetComponent<SpriteRenderer>();
        renderer.sprite = square;
        renderer.color = color;
        renderer.sortingOrder = 1;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
        if (gameOver)
        {
            if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Return)) Restart();
            return;
        }
        if (!Application.isFocused) return;

        float x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
        float y = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
        Vector2 movement = Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        bool shooting = Input.GetKey(KeyCode.Space);

        // Small substeps keep AABB collisions reliable even at low frame rates.
        // Cap catch-up after a stall; do not simulate time spent outside the app.
        float remaining = Mathf.Min(Time.deltaTime, 0.1f);
        while (remaining > 0f && !gameOver)
        {
            float dt = Mathf.Min(remaining, MaxStep);
            Step(dt, movement, shooting);
            remaining -= dt;
        }
    }

    private void Step(float dt, Vector2 movement, bool shooting)
    {
        Vector3 position = player.Transform.position + (Vector3)(movement * PlayerSpeed * dt);
        float horizontalLimit = Mathf.Max(0f, HalfWidth - PlayerSize.x * 0.5f);
        position.x = Mathf.Clamp(position.x, -horizontalLimit, horizontalLimit);
        position.y = Mathf.Clamp(position.y, -HalfHeight + 0.6f, HalfHeight - 1.4f);
        player.Transform.position = position;

        shotTimer -= dt;
        if (shooting && shotTimer <= 0f)
        {
            bullets.Add(CreateActor("Bullet", (Vector2)position + Vector2.up * 0.65f,
                BulletSize, new Color(1f, 0.85f, 0.2f)));
            shotTimer = ShotInterval;
        }
        spawnTimer -= dt;
        if (spawnTimer <= 0f)
        {
            float spawnLimit = Mathf.Max(0f, HalfWidth - EnemySize.x * 0.5f);
            Actor enemy = CreateActor("Enemy",
                new Vector2(Random.Range(-spawnLimit, spawnLimit), HalfHeight + 0.5f),
                EnemySize, new Color(1f, 0.3f, 0.35f));
            AddDetail(enemy, Vector2.zero, new Vector2(0.65f, 0.2f), gameCamera.backgroundColor);
            enemies.Add(enemy);
            spawnTimer = SpawnInterval;
        }

        foreach (Actor bullet in bullets) bullet.Transform.position += Vector3.up * (BulletSpeed * dt);
        foreach (Actor enemy in enemies) enemy.Transform.position += Vector3.down * (EnemySpeed * dt);

        // Resolve shots first: a shot that intercepts an enemy can save the player.
        for (int b = bullets.Count - 1; b >= 0; b--)
        {
            for (int e = enemies.Count - 1; e >= 0; e--)
            {
                if (!Overlaps(bullets[b], enemies[e])) continue;
                Remove(enemies, e);
                Remove(bullets, b);
                score += 10;
                break; // A bullet hits only one enemy.
            }
        }
        for (int b = bullets.Count - 1; b >= 0; b--)
            if (bullets[b].Transform.position.y > HalfHeight + 1f) Remove(bullets, b);

        foreach (Actor enemy in enemies)
        {
            if (Overlaps(player, enemy))
            {
                EndGame("Your ship was hit.");
                return;
            }
            if (enemy.Transform.position.y - enemy.Size.y * 0.5f <= -HalfHeight)
            {
                EndGame("An enemy reached the bottom.");
                return;
            }
        }
    }

    private static bool Overlaps(Actor a, Actor b)
    {
        Vector3 delta = a.Transform.position - b.Transform.position;
        return Mathf.Abs(delta.x) <= (a.Size.x + b.Size.x) * 0.5f
            && Mathf.Abs(delta.y) <= (a.Size.y + b.Size.y) * 0.5f;
    }

    private static void Remove(List<Actor> actors, int index)
    {
        // Hide immediately; Unity defers destruction until the end of the frame.
        actors[index].Transform.gameObject.SetActive(false);
        Object.Destroy(actors[index].Transform.gameObject);
        actors.RemoveAt(index);
    }

    private void EndGame(string reason)
    {
        gameOver = true;
        endReason = reason;
    }

    private void Restart()
    {
        while (bullets.Count > 0) Remove(bullets, bullets.Count - 1);
        while (enemies.Count > 0) Remove(enemies, enemies.Count - 1);
        player.Transform.position = new Vector3(0f, -4.5f, 0f);
        score = 0;
        shotTimer = 0f;
        spawnTimer = 1f;
        gameOver = false;
        endReason = string.Empty;
    }

    private void OnGUI()
    {
        if (player == null) return;
        if (headingStyle == null)
        {
            headingStyle = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter };
            textStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 20 };
            headingStyle.normal.textColor = Color.white;
            textStyle.normal.textColor = Color.white;
        }
        Matrix4x4 oldMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity,
            new Vector3(Screen.width / 960f, Screen.height / 600f, 1f));
        GUI.Box(new Rect(0, 0, 960, 78), GUIContent.none);
        GUI.Label(new Rect(20, 4, 920, 38), "SPACE SHOOTER   |   SCORE " + score, headingStyle);
        GUI.Label(new Rect(20, 43, 920, 28),
            "WASD / Arrows: move   |   Space: fire   |   Escape: quit   |   Stop every enemy!", textStyle);
        if (gameOver)
        {
            GUI.Box(new Rect(230, 175, 500, 270), GUIContent.none);
            GUI.Label(new Rect(250, 195, 460, 48), "GAME OVER", headingStyle);
            GUI.Label(new Rect(250, 250, 460, 32), endReason, textStyle);
            GUI.Label(new Rect(250, 285, 460, 32), "Final score: " + score, textStyle);
            if (GUI.Button(new Rect(330, 340, 300, 48), "Restart  [R / Enter]", buttonStyle)) Restart();
        }
        GUI.matrix = oldMatrix;
    }

    private void OnDestroy()
    {
        if (square != null) Destroy(square);
        if (whiteTexture != null) Destroy(whiteTexture);
    }
}
