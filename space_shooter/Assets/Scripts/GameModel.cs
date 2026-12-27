using System;
using System.Collections.Generic;

namespace SpaceShooter
{
    // Engine-independent rules, advanced by a fixed 120 Hz step in SpaceShooterGame.
    public sealed class GameModel
    {
        public const float HalfWidth = 9f;
        public const float HalfHeight = 5f;
        public const float PlayerWidth = 0.7f;
        public const float PlayerHeight = 0.7f;
        public const float EnemyWidth = 0.8f;
        public const float EnemyHeight = 0.7f;
        public const float BulletWidth = 0.16f;
        public const float BulletHeight = 0.4f;
        public const float PlayerSpeed = 6f;
        public const float EnemySpeed = 2.4f;
        public const float BulletSpeed = 13f;
        public const float FireInterval = 0.18f;
        public const float SpawnInterval = 0.9f;
        public const float FixedStep = 1f / 120f;

        public sealed class Body
        {
            public readonly int Id;
            public float X;
            public float Y;
            public Body(int id, float x, float y) { Id = id; X = x; Y = y; }
        }

        private readonly List<Body> enemies = new List<Body>();
        private readonly List<Body> bullets = new List<Body>();
        private readonly int seed;
        private Random random;
        private int nextId;
        private float spawnTimer;
        private float fireTimer;
        public IReadOnlyList<Body> Enemies { get { return enemies; } }
        public IReadOnlyList<Body> Bullets { get { return bullets; } }
        public float PlayerX { get; private set; }
        public float PlayerY { get; private set; }
        public int Score { get; private set; }
        public bool IsGameOver { get; private set; }
        public string GameOverReason { get; private set; }

        public GameModel(int seed = 12345) { this.seed = seed; Restart(); }

        public void Restart()
        {
            random = new Random(seed);
            enemies.Clear();
            bullets.Clear();
            nextId = 0;
            PlayerX = 0;
            PlayerY = -3.8f;
            Score = 0;
            IsGameOver = false;
            GameOverReason = string.Empty;
            spawnTimer = 1f;
            fireTimer = 0;
        }

        public void Tick(float dt, float horizontal, float vertical, bool shoot)
        {
            // Small steps bound travel below the collider thickness: no projectile tunnelling.
            if (float.IsNaN(dt) || float.IsInfinity(dt) || dt < 0 || dt > 1f / 60f)
                throw new ArgumentOutOfRangeException("dt", "Use steps between 0 and 1/60 second.");
            if (float.IsNaN(horizontal) || float.IsInfinity(horizontal) ||
                float.IsNaN(vertical) || float.IsInfinity(vertical))
                throw new ArgumentException("Movement must be finite.");
            if (IsGameOver || dt == 0) return;

            horizontal = Clamp(horizontal, -1, 1);
            vertical = Clamp(vertical, -1, 1);
            float magnitude = (float)Math.Sqrt(horizontal * horizontal + vertical * vertical);
            if (magnitude > 1) { horizontal /= magnitude; vertical /= magnitude; }
            PlayerX = Clamp(PlayerX + horizontal * PlayerSpeed * dt,
                -HalfWidth + PlayerWidth / 2, HalfWidth - PlayerWidth / 2);
            PlayerY = Clamp(PlayerY + vertical * PlayerSpeed * dt,
                -HalfHeight + PlayerHeight / 2, HalfHeight - PlayerHeight / 2);

            fireTimer = Math.Max(0, fireTimer - dt);
            if (shoot && fireTimer <= 0)
            {
                bullets.Add(new Body(nextId++, PlayerX, PlayerY + PlayerHeight / 2 + BulletHeight / 2));
                fireTimer = FireInterval;
            }
            for (int i = 0; i < enemies.Count; i++) enemies[i].Y -= EnemySpeed * dt;
            for (int i = bullets.Count - 1; i >= 0; i--)
            {
                Body bullet = bullets[i];
                bullet.Y += BulletSpeed * dt;
                bool hit = false;
                for (int j = enemies.Count - 1; j >= 0; j--)
                {
                    Body enemy = enemies[j];
                    if (!Overlap(bullet.X, bullet.Y, BulletWidth, BulletHeight,
                        enemy.X, enemy.Y, EnemyWidth, EnemyHeight)) continue;
                    enemies.RemoveAt(j);
                    Score += 10;
                    hit = true;
                    break;
                }
                if (hit || bullet.Y - BulletHeight / 2 > HalfHeight) bullets.RemoveAt(i);
            }
            for (int i = 0; i < enemies.Count; i++)
            {
                Body enemy = enemies[i];
                if (Overlap(PlayerX, PlayerY, PlayerWidth, PlayerHeight,
                    enemy.X, enemy.Y, EnemyWidth, EnemyHeight))
                { EndGame("Your ship was hit."); return; }
                if (enemy.Y + EnemyHeight / 2 < -HalfHeight)
                { EndGame("An enemy escaped past the bottom."); return; }
            }
            spawnTimer -= dt;
            if (spawnTimer <= 0)
            {
                float limit = HalfWidth - EnemyWidth / 2;
                enemies.Add(new Body(nextId++, (float)(random.NextDouble() * 2 - 1) * limit,
                    HalfHeight + EnemyHeight / 2));
                spawnTimer += SpawnInterval;
            }
        }

        private void EndGame(string reason) { IsGameOver = true; GameOverReason = reason; }
        private static float Clamp(float v, float min, float max) { return Math.Max(min, Math.Min(max, v)); }
        private static bool Overlap(float ax, float ay, float aw, float ah,
            float bx, float by, float bw, float bh)
        {
            return Math.Abs(ax - bx) <= (aw + bw) / 2 && Math.Abs(ay - by) <= (ah + bh) / 2;
        }
    }
}
