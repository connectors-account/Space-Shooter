using System;
using System.Collections.Generic;

namespace TinySpaceShooter
{
    // Pure C#: the same rules run in Unity and in Tests/SimulationTests.cs.
    public sealed class ShooterSimulation
    {
        public const float HalfWidth = 8f, HalfHeight = 5f;
        public const float PlayerHalfWidth = 0.45f, PlayerHalfHeight = 0.4f;
        public const float EnemyHalfWidth = 0.5f, EnemyHalfHeight = 0.35f;
        public const float BulletHalfWidth = 0.08f, BulletHalfHeight = 0.22f;
        public const float PlayerSpeed = 6f, EnemySpeed = 2f, BulletSpeed = 12f;
        public const float FireInterval = 0.18f, SpawnInterval = 0.8f;
        public const float FixedStep = 1f / 120f;

        public sealed class Body
        {
            public readonly int Id;
            public float X, Y;
            public Body(int id, float x, float y) { Id = id; X = x; Y = y; }
        }

        public readonly List<Body> Enemies = new List<Body>();
        public readonly List<Body> Bullets = new List<Body>();
        public float PlayerX { get; private set; }
        public float PlayerY { get; private set; }
        public int Score { get; private set; }
        public bool GameOver { get; private set; }
        public string EndReason { get; private set; }
        private readonly Random random;
        private float spawnTimer, fireTimer;
        private int nextId;

        public ShooterSimulation(int seed) { random = new Random(seed); Reset(); }

        public void Reset()
        {
            Enemies.Clear();
            Bullets.Clear();
            PlayerX = 0f;
            PlayerY = -3.6f;
            Score = 0;
            GameOver = false;
            EndReason = "";
            spawnTimer = 1.2f;
            fireTimer = 0f;
            nextId = 0;
        }

        // Caller uses a fixed timestep. Clamp protects callers from skipped collisions.
        public void Tick(float dt, float horizontal, float vertical, bool firing)
        {
            if (GameOver || dt <= 0f || float.IsNaN(dt)) return;
            dt = Math.Min(dt, FixedStep);
            float magnitude = (float)Math.Sqrt(horizontal * horizontal + vertical * vertical);
            if (magnitude > 1f) { horizontal /= magnitude; vertical /= magnitude; }
            PlayerX = Clamp(PlayerX + horizontal * PlayerSpeed * dt,
                -HalfWidth + PlayerHalfWidth, HalfWidth - PlayerHalfWidth);
            PlayerY = Clamp(PlayerY + vertical * PlayerSpeed * dt,
                -HalfHeight + PlayerHalfHeight, HalfHeight - PlayerHalfHeight);

            fireTimer -= dt;
            if (firing && fireTimer <= 0f)
            {
                Bullets.Add(new Body(++nextId, PlayerX, PlayerY + PlayerHalfHeight + BulletHalfHeight));
                fireTimer = FireInterval;
            }
            spawnTimer -= dt;
            if (spawnTimer <= 0f)
            {
                float x = ((float)random.NextDouble() * 2f - 1f) * (HalfWidth - EnemyHalfWidth);
                Enemies.Add(new Body(++nextId, x, HalfHeight + EnemyHalfHeight));
                spawnTimer += SpawnInterval;
            }

            foreach (Body enemy in Enemies) enemy.Y -= EnemySpeed * dt;
            // Swept relative Y interval, so even a fast bullet cannot skip an enemy.
            for (int b = Bullets.Count - 1; b >= 0; b--)
            {
                Body bullet = Bullets[b];
                float oldY = bullet.Y;
                bullet.Y += BulletSpeed * dt;
                int hit = -1;
                float closest = float.MaxValue;
                for (int e = 0; e < Enemies.Count; e++)
                {
                    Body enemy = Enemies[e];
                    float oldRelativeY = oldY - (enemy.Y + EnemySpeed * dt);
                    float newRelativeY = bullet.Y - enemy.Y;
                    float radiusY = BulletHalfHeight + EnemyHalfHeight;
                    if (Math.Abs(bullet.X - enemy.X) <= BulletHalfWidth + EnemyHalfWidth &&
                        oldRelativeY <= radiusY && newRelativeY >= -radiusY && enemy.Y < closest)
                    { hit = e; closest = enemy.Y; }
                }
                if (hit >= 0)
                {
                    Enemies.RemoveAt(hit);
                    Bullets.RemoveAt(b);
                    Score += 10;
                }
                else if (bullet.Y - BulletHalfHeight > HalfHeight) Bullets.RemoveAt(b);
            }
            foreach (Body enemy in Enemies)
            {
                if (Math.Abs(enemy.X - PlayerX) <= EnemyHalfWidth + PlayerHalfWidth &&
                    Math.Abs(enemy.Y - PlayerY) <= EnemyHalfHeight + PlayerHalfHeight)
                { End("Your ship was hit."); return; }
                if (enemy.Y + EnemyHalfHeight < -HalfHeight)
                { End("An enemy got through."); return; }
            }
        }

        private void End(string reason) { GameOver = true; EndReason = reason; }
        private static float Clamp(float value, float min, float max)
        { return Math.Max(min, Math.Min(max, value)); }
    }
}
