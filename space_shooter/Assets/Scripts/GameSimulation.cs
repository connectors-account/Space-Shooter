using System;
using System.Collections.Generic;

namespace SpaceShooter
{
    // Engine-independent gameplay; distances are world units and time is seconds.
    public sealed class GameSimulation
    {
        public const float HalfWidth = 8f, HalfHeight = 6f;
        public const float PlayerHalfWidth = .45f, PlayerHalfHeight = .4f;
        public const float EnemyHalfWidth = .45f, EnemyHalfHeight = .35f;
        public const float BulletHalfWidth = .09f, BulletHalfHeight = .22f;
        public const float PlayerSpeed = 7f, BulletSpeed = 14f, EnemySpeed = 2.4f;
        public const float ShotInterval = .18f, SpawnInterval = .85f;
        public sealed class Body
        {
            public int Id;
            public float X, Y;
        }

        public readonly List<Body> Bullets = new List<Body>();
        public readonly List<Body> Enemies = new List<Body>();
        public float PlayerX { get; private set; }
        public float PlayerY { get; private set; }
        public int Score { get; private set; }
        public bool IsGameOver { get; private set; }
        public string EndReason { get; private set; }
        private Random random;
        private readonly int seed;
        private int nextId;
        private float shotTimer, spawnTimer;

        public GameSimulation(int seed = 12345)
        {
            this.seed = seed;
            Restart();
        }

        public void Restart()
        {
            random = new Random(seed);
            Bullets.Clear();
            Enemies.Clear();
            PlayerX = 0f;
            PlayerY = -4.5f;
            Score = 0;
            IsGameOver = false;
            EndReason = string.Empty;
            nextId = 0;
            shotTimer = 0f;
            spawnTimer = 1.2f;
        }

        public void Tick(float seconds, float moveX, float moveY, bool fire)
        {
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0f)
                throw new ArgumentOutOfRangeException(nameof(seconds));
            if (float.IsNaN(moveX) || float.IsInfinity(moveX) ||
                float.IsNaN(moveY) || float.IsInfinity(moveY))
                throw new ArgumentOutOfRangeException("movement");
            // Clamp stalls, then substep so even fast bullets cannot skip a target.
            float remaining = Math.Min(seconds, .1f);
            while (remaining > .000001f && !IsGameOver)
            {
                float dt = Math.Min(remaining, 1f / 120f);
                Advance(dt, moveX, moveY, fire);
                remaining -= dt;
            }
        }

        private void Advance(float dt, float moveX, float moveY, bool fire)
        {
            float magnitude = (float)Math.Sqrt(moveX * moveX + moveY * moveY);
            if (magnitude > 1f) { moveX /= magnitude; moveY /= magnitude; }
            PlayerX = Clamp(PlayerX + moveX * PlayerSpeed * dt,
                -HalfWidth + PlayerHalfWidth, HalfWidth - PlayerHalfWidth);
            PlayerY = Clamp(PlayerY + moveY * PlayerSpeed * dt,
                -HalfHeight + PlayerHalfHeight, HalfHeight - 1.4f);

            shotTimer -= dt;
            if (fire && shotTimer <= 0f)
            {
                Bullets.Add(new Body { Id = nextId++, X = PlayerX, Y = PlayerY + .65f });
                shotTimer = ShotInterval;
            }
            spawnTimer -= dt;
            if (spawnTimer <= 0f)
            {
                Enemies.Add(new Body { Id = nextId++,
                    X = (float)(random.NextDouble() * 14.8 - 7.4), Y = HalfHeight + .5f });
                spawnTimer += SpawnInterval;
            }
            foreach (Body bullet in Bullets) bullet.Y += BulletSpeed * dt;
            foreach (Body enemy in Enemies) enemy.Y -= EnemySpeed * dt;

            for (int b = Bullets.Count - 1; b >= 0; b--)
            {
                Body bullet = Bullets[b];
                for (int e = Enemies.Count - 1; e >= 0; e--)
                {
                    Body enemy = Enemies[e];
                    if (!Overlaps(bullet.X, bullet.Y, BulletHalfWidth, BulletHalfHeight,
                        enemy.X, enemy.Y, EnemyHalfWidth, EnemyHalfHeight)) continue;
                    Bullets.RemoveAt(b);
                    Enemies.RemoveAt(e);
                    Score += 10;
                    break; // A bullet can destroy only one enemy.
                }
            }
            Bullets.RemoveAll(b => b.Y > HalfHeight + 1f);
            foreach (Body enemy in Enemies)
            {
                if (Overlaps(PlayerX, PlayerY, PlayerHalfWidth, PlayerHalfHeight,
                    enemy.X, enemy.Y, EnemyHalfWidth, EnemyHalfHeight))
                { End("Your ship was hit."); return; }
                if (enemy.Y + EnemyHalfHeight < -HalfHeight)
                { End("An enemy passed your defenses."); return; }
            }
        }

        private void End(string reason) { IsGameOver = true; EndReason = reason; }
        private static float Clamp(float value, float min, float max)
        { return Math.Max(min, Math.Min(max, value)); }
        private static bool Overlaps(float ax, float ay, float aw, float ah,
            float bx, float by, float bw, float bh)
        { return Math.Abs(ax - bx) <= aw + bw && Math.Abs(ay - by) <= ah + bh; }
    }
}
