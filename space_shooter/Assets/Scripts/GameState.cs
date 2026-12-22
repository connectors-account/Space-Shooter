using System;
using System.Collections.Generic;

namespace MinimalSpaceShooter
{
    // Engine-independent rules: positions and sizes are in Unity world units.
    public sealed class GameState
    {
        public sealed class Body
        {
            public float X, Y;
            public readonly float Width, Height;

            public Body(float x, float y, float width, float height)
            {
                X = x; Y = y; Width = width; Height = height;
            }
        }

        public const float HalfWidth = 8f;
        public const float HalfHeight = 9f;
        public const float PlayerSpeed = 7f;
        public const float BulletSpeed = 15f;
        public const float EnemySpeed = 3f;
        public readonly Body Player = new Body(0f, -6f, 0.8f, 0.9f);
        public readonly List<Body> Bullets = new List<Body>();
        public readonly List<Body> Enemies = new List<Body>();
        public int Score { get; private set; }
        public bool GameOver { get; private set; }
        public string EndReason { get; private set; }

        private readonly Random random;
        private float spawnTimer;
        private float fireTimer;

        public GameState(int seed)
        {
            random = new Random(seed);
            Reset();
        }

        public void Reset()
        {
            Bullets.Clear();
            Enemies.Clear();
            Player.X = 0f;
            Player.Y = -6f;
            Score = 0;
            GameOver = false;
            EndReason = "";
            spawnTimer = 1f;
            fireTimer = 0f;
        }

        public void Tick(float deltaTime, float horizontal, float vertical, bool shoot)
        {
            if (GameOver || deltaTime <= 0f) return;
            float dt = Math.Min(deltaTime, 0.05f);
            float length = (float)Math.Sqrt(horizontal * horizontal + vertical * vertical);
            if (length > 1f) { horizontal /= length; vertical /= length; }
            Player.X = Clamp(Player.X + horizontal * PlayerSpeed * dt,
                -HalfWidth + Player.Width / 2f, HalfWidth - Player.Width / 2f);
            Player.Y = Clamp(Player.Y + vertical * PlayerSpeed * dt,
                -HalfHeight + Player.Height / 2f, HalfHeight - 2f);

            fireTimer -= dt;
            if (shoot && fireTimer <= 0f)
            {
                Bullets.Add(new Body(Player.X, Player.Y + 0.65f, 0.18f, 0.5f));
                fireTimer = 0.18f;
            }
            spawnTimer -= dt;
            if (spawnTimer <= 0f)
            {
                float x = (float)(random.NextDouble() * 14.8 - 7.4);
                Enemies.Add(new Body(x, HalfHeight + 0.5f, 1f, 1f));
                spawnTimer = 0.85f;
            }

            foreach (Body enemy in Enemies) enemy.Y -= EnemySpeed * dt;
            // Swept relative Y collision prevents fast bullets skipping an enemy.
            for (int i = Bullets.Count - 1; i >= 0; i--)
            {
                Body bullet = Bullets[i];
                float oldY = bullet.Y;
                bullet.Y += BulletSpeed * dt;
                int hit = -1;
                float nearestY = float.MaxValue;
                for (int j = 0; j < Enemies.Count; j++)
                {
                    Body enemy = Enemies[j];
                    float radiusY = (bullet.Height + enemy.Height) / 2f;
                    if (Math.Abs(bullet.X - enemy.X) <= (bullet.Width + enemy.Width) / 2f
                        && oldY - (enemy.Y + EnemySpeed * dt) <= radiusY
                        && bullet.Y - enemy.Y >= -radiusY && enemy.Y < nearestY)
                    {
                        hit = j;
                        nearestY = enemy.Y;
                    }
                }
                if (hit >= 0)
                {
                    Enemies.RemoveAt(hit);
                    Bullets.RemoveAt(i);
                    Score += 10;
                }
                else if (bullet.Y > HalfHeight + 1f) Bullets.RemoveAt(i);
            }

            foreach (Body enemy in Enemies)
            {
                if (Overlaps(Player, enemy))
                {
                    EndGame("Your ship was hit.");
                    return;
                }
                if (enemy.Y < -HalfHeight - enemy.Height / 2f)
                {
                    EndGame("An enemy got through.");
                    return;
                }
            }
        }

        private void EndGame(string reason) { GameOver = true; EndReason = reason; }

        private static bool Overlaps(Body a, Body b)
        {
            return Math.Abs(a.X - b.X) <= (a.Width + b.Width) / 2f
                && Math.Abs(a.Y - b.Y) <= (a.Height + b.Height) / 2f;
        }

        private static float Clamp(float value, float min, float max)
        {
            return Math.Max(min, Math.Min(max, value));
        }
    }
}
