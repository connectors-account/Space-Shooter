using System.Collections.Generic;
using UnityEngine;

// The simulation and OnGUI use the same top-left origin and logical pixels.
public sealed class SpaceShooter : MonoBehaviour
{
    const int Width = 960, Height = 540, Top = 56, Bottom = 500;
    const int ShipWidth = 42, ShipHeight = 34, EnemyWidth = 38;
    readonly List<Rect> shots = new List<Rect>();
    readonly List<Rect> enemies = new List<Rect>();
    Rect ship;
    float nextShot, nextEnemy, elapsed;
    int score;
    bool gameOver;
    GUIStyle text;

    static readonly Color Sky = new Color32(6, 11, 29, 255);
    static readonly Color Panel = new Color32(15, 25, 52, 255);
    static readonly Color Ice = new Color32(75, 236, 255, 255);
    static readonly Color Coral = new Color32(255, 85, 110, 255);
    static readonly Color Gold = new Color32(255, 214, 92, 255);
    static readonly Color Muted = new Color32(160, 183, 218, 255);

    void Start()
    {
        ship = new Rect((Width - ShipWidth) / 2, Bottom - ShipHeight - 16, ShipWidth, ShipHeight);
        shots.Clear();
        enemies.Clear();
        elapsed = nextShot = 0;
        nextEnemy = 0.5f;
        score = 0;
        gameOver = false;
    }

    static int Axis(KeyCode positive, KeyCode altPositive, KeyCode negative, KeyCode altNegative)
    {
        return (Input.GetKey(positive) || Input.GetKey(altPositive) ? 1 : 0)
             - (Input.GetKey(negative) || Input.GetKey(altNegative) ? 1 : 0);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
        if (gameOver)
        {
            if (Input.GetKeyDown(KeyCode.R)) Start();
            return;
        }

        Vector2 move = new Vector2(Axis(KeyCode.RightArrow, KeyCode.D, KeyCode.LeftArrow, KeyCode.A),
                                   Axis(KeyCode.DownArrow, KeyCode.S, KeyCode.UpArrow, KeyCode.W));
        // Small steps keep fast shots from skipping through enemies on slow frames.
        float remaining = Mathf.Min(Time.deltaTime, 0.1f);
        while (remaining > 0 && !gameOver)
        {
            float dt = Mathf.Min(remaining, 1f / 120f);
            Tick(dt, move.normalized, Input.GetKey(KeyCode.Space));
            remaining -= dt;
        }
    }

    void Tick(float dt, Vector2 move, bool firing)
    {
        elapsed += dt;
        ship.x = Mathf.Clamp(ship.x + move.x * 350 * dt, 0, Width - ShipWidth);
        ship.y = Mathf.Clamp(ship.y + move.y * 350 * dt, Top, Bottom - ShipHeight);
        nextShot -= dt;
        if (firing && nextShot <= 0)
        {
            shots.Add(new Rect(ship.center.x - 3, ship.y - 14, 6, 16));
            nextShot = 0.15f;
        }
        nextEnemy -= dt;
        if (nextEnemy <= 0)
        {
            enemies.Add(new Rect(Random.Range(0, Width - EnemyWidth + 1), Top - 28, EnemyWidth, 28));
            nextEnemy = Mathf.Max(0.55f, 1.35f - elapsed * 0.012f);
        }

        for (int i = shots.Count - 1; i >= 0; i--)
        {
            Rect shot = shots[i];
            shot.y -= 640 * dt;
            if (shot.yMax <= Top) shots.RemoveAt(i);
            else shots[i] = shot;
        }
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            Rect enemy = enemies[i];
            enemy.y += Mathf.Min(200, 92 + elapsed * 1.5f) * dt;
            enemies[i] = enemy;
            int hit = -1;
            for (int j = 0; j < shots.Count; j++)
            {
                if (enemy.Overlaps(shots[j])) { hit = j; break; }
            }
            if (hit >= 0)
            {
                shots.RemoveAt(hit);
                enemies.RemoveAt(i);
                score += 10;
            }
            else if (enemy.Overlaps(ship) || enemy.yMax >= Bottom)
            {
                gameOver = true;
                return;
            }
        }
    }

    static void Box(float x, float y, float w, float h, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
    }

    void Label(float x, float y, float w, float h, string value, int size, Color color)
    {
        GUI.color = Color.white;
        text.normal.textColor = color;
        text.fontSize = size;
        GUI.Label(new Rect(x, y, w, h), value, text);
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (text == null) text = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        Matrix4x4 saved = GUI.matrix;
        Color tint = GUI.color;
        float scale = Mathf.Min(Screen.width / (float)Width, Screen.height / (float)Height);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - Width * scale) / 2,
            (Screen.height - Height * scale) / 2, 0), Quaternion.identity, new Vector3(scale, scale, 1));
        Box(0, 0, Width, Height, Sky);
        for (int i = 1; i <= 95; i++)
        {
            int size = i % 4 == 0 ? 3 : 2;
            Box(i * 137 % Width, Top + (i * i * 17 + elapsed * size * 10) % (Bottom - Top),
                size, size, size == 3 ? Muted : new Color32(50, 69, 103, 255));
        }
        foreach (Rect shot in shots) Box(shot.x, shot.y, shot.width, shot.height, Gold);
        foreach (Rect e in enemies)
        {
            Box(e.x, e.y, 8, 22, Coral);
            Box(e.x + 30, e.y, 8, 22, Coral);
            Box(e.x + 6, e.y + 6, 26, 15, Coral);
            Box(e.x + 14, e.y + 20, 10, 8, Coral);
            Box(e.x + 12, e.y + 10, 14, 5, Sky);
        }
        Box(ship.x, ship.y + 20, 42, 10, Ice);
        Box(ship.x + 7, ship.y + 13, 28, 10, Ice);
        Box(ship.x + 15, ship.y, 12, 34, Color.white);
        Box(ship.x + 18, ship.y + 9, 6, 10, Panel);
        Box(ship.x + 18, ship.y + 34, 6, 8, Gold);

        Box(0, 0, Width, Top, Panel);
        Box(0, Bottom, Width, Height - Bottom, Panel);
        Box(0, Bottom, Width, 2, Coral);
        Label(12, 0, 190, Top, "STAR  /  GUARD", 21, Ice);
        Label(220, 0, 520, Top, "Stop the invaders before they reach the red line", 16, Muted);
        Label(750, 0, 200, Top, "SCORE   " + score.ToString("D5"), 21, Gold);
        Label(0, Bottom, Width, 40, "WASD / ARROWS   Move          SPACE   Fire          ESC   Quit", 16, Muted);
        if (gameOver)
        {
            Box(0, Top, Width, Bottom - Top, new Color(0, 0, 0, 0.65f));
            Box(275, 172, 410, 200, Panel);
            Box(275, 172, 410, 4, Coral);
            Label(275, 193, 410, 58, "GAME OVER", 40, Coral);
            Label(275, 255, 410, 38, "Final score: " + score, 24, Color.white);
            Label(275, 310, 410, 36, "Press R to restart", 20, Ice);
        }
        GUI.matrix = saved;
        GUI.color = tint;
    }
}
