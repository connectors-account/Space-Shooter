using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A complete, silent desktop shooter. Positions and collisions use a 480 x 720
/// playfield, with (0, 0) at the top left. IMGUI scales it to fit the window.
/// Attach this component to an active object; the included scene already does.
/// </summary>
public sealed class SpaceShooter : MonoBehaviour
{
    private const float Width = 480f;
    private const float Height = 720f;
    private const float PlayerSpeed = 300f;
    private const float BulletSpeed = 680f;
    private const float EnemySpeed = 110f;
    private const float ShotInterval = 0.18f;
    private const float SpawnInterval = 0.85f;

    private readonly List<Rect> bullets = new List<Rect>();
    private readonly List<Rect> enemies = new List<Rect>();
    private Rect player;
    private float shotTimer;
    private float spawnTimer;
    private int score;
    private bool gameOver;
    private GUIStyle textStyle;
    private GUIStyle titleStyle;
    private GUIStyle buttonStyle;

    private void Awake()
    {
        Application.targetFrameRate = 60;
        Restart();
    }

    private void Restart()
    {
        player = new Rect(Width / 2f - 18f, Height - 90f, 36f, 42f);
        bullets.Clear();
        enemies.Clear();
        shotTimer = 0f;
        spawnTimer = 1f;
        score = 0;
        gameOver = false;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
            Application.Quit();

        if (gameOver)
        {
            if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Return))
                Restart();
            return;
        }

        // Cap large stalls. At this step size a bullet cannot cross an entire
        // enemy between collision checks (relative travel <= 39.5 pixels).
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        Vector2 movement = Vector2.zero;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) movement.x -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) movement.x += 1f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) movement.y -= 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) movement.y += 1f;
        movement = movement.normalized * PlayerSpeed * dt;
        player.x = Mathf.Clamp(player.x + movement.x, 8f, Width - player.width - 8f);
        player.y = Mathf.Clamp(player.y + movement.y, 64f, Height - player.height - 30f);

        shotTimer = Mathf.Max(0f, shotTimer - dt);
        if (Input.GetKey(KeyCode.Space) && shotTimer <= 0f)
        {
            bullets.Add(new Rect(player.center.x - 3f, player.y - 14f, 6f, 14f));
            shotTimer = ShotInterval;
        }

        spawnTimer -= dt;
        if (spawnTimer <= 0f)
        {
            enemies.Add(new Rect(Random.Range(12f, Width - 54f), -32f, 42f, 32f));
            spawnTimer = SpawnInterval;
        }

        for (int i = 0; i < bullets.Count; i++)
        {
            Rect bullet = bullets[i];
            bullet.y -= BulletSpeed * dt;
            bullets[i] = bullet;
        }
        for (int i = 0; i < enemies.Count; i++)
        {
            Rect enemy = enemies[i];
            enemy.y += EnemySpeed * dt;
            enemies[i] = enemy;
        }

        // Backwards iteration makes removals safe. A bullet destroys one enemy.
        for (int i = bullets.Count - 1; i >= 0; i--)
        {
            for (int j = enemies.Count - 1; j >= 0; j--)
            {
                if (!bullets[i].Overlaps(enemies[j])) continue;
                bullets.RemoveAt(i);
                enemies.RemoveAt(j);
                score += 10;
                break;
            }
        }
        for (int i = bullets.Count - 1; i >= 0; i--)
        {
            if (bullets[i].yMax < 0f) bullets.RemoveAt(i);
        }

        foreach (Rect enemy in enemies)
        {
            if (enemy.Overlaps(player) || enemy.yMax >= Height - 24f)
            {
                gameOver = true;
                break;
            }
        }
    }

    private static void Fill(Rect rect, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
    }

    private static void DrawShip(Rect ship, bool isPlayer)
    {
        Color hull = isPlayer ? new Color(0.12f, 0.8f, 0.95f) : new Color(1f, 0.3f, 0.25f);
        float center = ship.center.x;
        // Body, wings, cockpit and nose are built-in rectangles, not sprites.
        Fill(new Rect(center - 8f, ship.y, 16f, ship.height), hull);
        Fill(new Rect(ship.x, ship.y + ship.height * 0.45f, ship.width, ship.height * 0.4f), hull);
        Fill(new Rect(center - 4f, ship.y + 10f, 8f, 10f), new Color(0.04f, 0.12f, 0.2f));
        float noseY = isPlayer ? ship.y : ship.yMax - 6f;
        Fill(new Rect(center - 5f, noseY, 10f, 6f), Color.white);
    }

    private void CreateStyles()
    {
        if (textStyle != null) return;
        textStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            alignment = TextAnchor.MiddleCenter
        };
        textStyle.normal.textColor = Color.white;
        titleStyle = new GUIStyle(textStyle) { fontSize = 32, fontStyle = FontStyle.Bold };
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 20 };
    }

    private void OnGUI()
    {
        CreateStyles();
        Matrix4x4 previousMatrix = GUI.matrix;
        Color previousColor = GUI.color;
        GUI.matrix = Matrix4x4.identity;
        Fill(new Rect(0f, 0f, Screen.width, Screen.height), Color.black);

        // Letterbox instead of stretching; Unity also maps GUI button input.
        float scale = Mathf.Min(Screen.width / Width, Screen.height / Height);
        Vector3 offset = new Vector3((Screen.width - Width * scale) / 2f,
                                     (Screen.height - Height * scale) / 2f, 0f);
        GUI.matrix = Matrix4x4.TRS(offset, Quaternion.identity, new Vector3(scale, scale, 1f));
        Fill(new Rect(0f, 0f, Width, Height), new Color(0.025f, 0.04f, 0.09f));
        Fill(new Rect(0f, Height - 24f, Width, 2f), new Color(0.7f, 0.24f, 0.2f));
        foreach (Rect bullet in bullets) Fill(bullet, new Color(1f, 0.9f, 0.35f));
        foreach (Rect enemy in enemies) DrawShip(enemy, false);
        DrawShip(player, true);
        Fill(new Rect(0f, 0f, Width, 55f), new Color(0.04f, 0.075f, 0.14f));
        GUI.color = Color.white;
        GUI.Label(new Rect(12f, 4f, Width - 24f, 24f), "SCORE  " + score, textStyle);
        GUI.Label(new Rect(12f, 28f, Width - 24f, 22f), "WASD / arrows: move   Space: shoot   Esc: quit", textStyle);
        GUI.Label(new Rect(0f, Height - 22f, Width, 22f), "Stop the enemies before they cross the red line", textStyle);

        if (gameOver)
        {
            Fill(new Rect(0f, 0f, Width, Height), new Color(0f, 0f, 0f, 0.8f));
            GUI.color = Color.white;
            GUI.Label(new Rect(0f, 230f, Width, 60f), "GAME OVER", titleStyle);
            GUI.Label(new Rect(0f, 300f, Width, 35f), "Final score: " + score, textStyle);
            GUI.Label(new Rect(0f, 342f, Width, 30f), "Press R or Enter to restart", textStyle);
            if (GUI.Button(new Rect(140f, 392f, 200f, 52f), "Restart", buttonStyle))
                Restart();
        }

        GUI.matrix = previousMatrix;
        GUI.color = previousColor;
    }
}
