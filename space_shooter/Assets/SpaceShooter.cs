using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class SpaceShooter : MonoBehaviour
{
    // Fixed virtual screen, measured from the upper left. Positions are centres.
    const int Width = 960, Height = 600;
    const int ShipW = 40, ShipH = 36, DroneW = 36, DroneH = 28;
    const int ShotW = 4, ShotH = 16;

    internal sealed class Round
    {
        internal Vector2 ship;
        internal readonly List<Vector2> drones = new List<Vector2>();
        internal readonly List<Vector2> shots = new List<Vector2>();
        internal int score;
        internal bool over, breached;
        readonly System.Random random = new System.Random();
        float spawn, cooldown;

        internal Round() { Restart(); }

        internal void Restart()
        {
            ship = new Vector2(Width / 2, Height - 72);
            drones.Clear();
            shots.Clear();
            score = 0;
            over = breached = false;
            spawn = cooldown = 0;
        }

        static bool Hits(Vector2 point, Vector2 drone, int w, int h)
        {
            return Math.Abs(point.x - drone.x) * 2 < w + DroneW &&
                   Math.Abs(point.y - drone.y) * 2 < h + DroneH;
        }

        internal void Step(float dt, int x, int y, bool fire)
        {
            if (over) return;
            float distance = 360 * dt * (x != 0 && y != 0 ? 0.7071f : 1f);
            ship.x = Math.Max(ShipW / 2, Math.Min(Width - ShipW / 2, ship.x + x * distance));
            ship.y = Math.Max(66 + ShipH / 2, Math.Min(Height - ShipH / 2, ship.y + y * distance));

            spawn -= dt;
            cooldown -= dt;
            if (spawn <= 0)
            {
                drones.Add(new Vector2(random.Next(24, Width - 23), 66));
                spawn = 1.25f;
            }
            if (fire && cooldown <= 0)
            {
                shots.Add(new Vector2(ship.x, ship.y - ShipH / 2));
                cooldown = 0.16f;
            }

            for (int i = shots.Count - 1; i >= 0; i--)
            {
                shots[i] += new Vector2(0, -640 * dt);
                if (shots[i].y < 42) shots.RemoveAt(i);
            }
            for (int i = drones.Count - 1; i >= 0; i--)
            {
                Vector2 drone = drones[i] + new Vector2(0, 104 * dt);
                drones[i] = drone;
                int hit = -1;
                for (int j = 0; j < shots.Count; j++)
                    if (Hits(shots[j], drone, ShotW, ShotH)) { hit = j; break; }
                if (hit >= 0)
                {
                    shots.RemoveAt(hit);
                    drones.RemoveAt(i);
                    score += 10;
                    continue;
                }
                breached = drone.y + DroneH / 2 >= Height;
                if (breached || Hits(ship, drone, ShipW, ShipH))
                {
                    over = true;
                    return;
                }
            }
        }
    }

    readonly Round game = new Round();
    static readonly Color Cyan = new Color32(79, 239, 240, 255);
    static readonly Color Coral = new Color32(255, 95, 110, 255);
    static readonly Color Ink = new Color32(7, 12, 31, 255);
    GUIStyle text;

    void Awake()
    {
        Camera cam = gameObject.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.orthographic = true;
    }

    static int Held(KeyCode a, KeyCode b) => Input.GetKey(a) || Input.GetKey(b) ? 1 : 0;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
        if (game.over)
        {
            if (Input.GetKeyDown(KeyCode.R)) game.Restart();
            return;
        }
        int x = Held(KeyCode.D, KeyCode.RightArrow) - Held(KeyCode.A, KeyCode.LeftArrow);
        int y = Held(KeyCode.S, KeyCode.DownArrow) - Held(KeyCode.W, KeyCode.UpArrow);
        // Short steps keep a fast shot from skipping a drone on slow frames.
        float dt = Math.Min(Time.deltaTime, 0.1f);
        int steps = Math.Max(1, (int)Math.Ceiling(dt * 60));
        bool fire = Input.GetKey(KeyCode.Space);
        for (int i = 0; i < steps; i++) game.Step(dt / steps, x, y, fire);
    }

    static void Box(float x, float y, float w, float h, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(new Rect(x - w / 2, y - h / 2, w, h), Texture2D.whiteTexture);
    }

    void Label(float x, float y, string value, int size, Color color)
    {
        GUI.color = Color.white;
        text.normal.textColor = color;
        text.fontSize = size;
        GUI.Label(new Rect(x - 240, y - 32, 480, 64), value, text);
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (text == null) text = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        float scale = Math.Min(Screen.width / (float)Width, Screen.height / (float)Height);
        Matrix4x4 previous = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - Width * scale) / 2,
            (Screen.height - Height * scale) / 2, 0), Quaternion.identity, new Vector3(scale, scale, 1));
        GUI.BeginGroup(new Rect(0, 0, Width, Height));
        Box(480, 300, Width, Height, Ink);
        for (int i = 0; i < 95; i++)
            Box(i * 173 % Width, i * i * 17 % Height, 2, 2, new Color32(69, 89, 136, 255));
        Box(480, 599, Width, 2, Coral);
        foreach (Vector2 p in game.shots) Box(p.x, p.y, ShotW, ShotH, Cyan);
        foreach (Vector2 p in game.drones)
        {
            Box(p.x, p.y - 4, DroneW, 20, Coral);
            Box(p.x, p.y + 10, 16, 8, Coral);
            Box(p.x, p.y - 4, 18, 6, Ink);
        }
        Vector2 s = game.ship;
        Box(s.x, s.y, 14, ShipH, Cyan);
        Box(s.x, s.y + 9, ShipW, 12, Cyan);
        Box(s.x, s.y - 5, 6, 10, Color.white);
        Box(480, 25, Width, 50, new Color32(18, 28, 55, 255));
        Label(100, 25, "ORBIT GUARD", 20, Cyan);
        Label(480, 25, "WASD / ARROWS   Move       SPACE   Fire", 16, Color.white);
        Label(850, 25, "SCORE   " + game.score.ToString("D5"), 20, Color.white);
        if (game.over)
        {
            Box(480, 300, Width, Height, new Color(0, 0, 0, 0.75f));
            Label(480, 224, "GAME OVER", 46, Coral);
            Label(480, 281, game.breached ? "A drone crossed the line" : "Ship hit", 20, Color.white);
            Label(480, 326, "SCORE   " + game.score, 26, Color.white);
            Label(480, 390, "R   Restart      ESC   Quit", 20, Cyan);
        }
        GUI.EndGroup();
        GUI.color = Color.white;
        GUI.matrix = previous;
    }
}
