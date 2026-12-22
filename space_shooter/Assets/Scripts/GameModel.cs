using System;
using System.Collections.Generic;

namespace SpaceShooter
{
    // Engine-independent rules, advanced at a fixed timestep by SpaceShooterGame.
    public sealed class GameModel
    {
        public const float HalfWidth = 8.888889f;
        public const float HalfHeight = 5f;
        public const float PlayerSpeed = 6f;
        public const float BulletSpeed = 12f;
        public const float EnemySpeed = 2.4f;
        public const float ShotInterval = 0.18f;
        public const float SpawnInterval = 0.85f;
        public const float PlayerHalfWidth = 0.32f;
        public const float PlayerHalfHeight = 0.4f;
        public const float EnemyHalfSize = 0.4f;
        public const float BulletHalfWidth = 0.06f;
        public const float BulletHalfHeight = 0.2f;

        public sealed class Body
        {
            public float X;
            public float Y;
            public Body(float x, float y) { X = x; Y = y; }
        }

        public readonly List<Body> Bullets = new List<Body>();
        public readonly List<Body> Enemies = new List<Body>();
        public float PlayerX { get; private set; }
        public float PlayerY { get; private set; }
        public int Score { get; private set; }
        public bool GameOver { get; private set; }
        public string EndReason { get; private set; }
        private readonly Random random;
        private float shotTimer;
        private float spawnTimer;

        public GameModel(int seed)
        {
            random = new Random(seed);
            Restart();
        }

        public void Restart()
        {
            Bullets.Clear();
            Enemies.Clear();
            PlayerX = 0f;
            PlayerY = -3.6f;
            Score = 0;
            GameOver = false;
            EndReason = string.Empty;
            shotTimer = 0f;
            spawnTimer = 1.2f;
        }

        public void Tick(float dt, float horizontal, float vertical, bool shooting)
        {
            if (float.IsNaN(dt) || float.IsInfinity(dt) || dt < 0f || dt > 0.02f)
                throw new ArgumentOutOfRangeException("dt", "Use a fixed timestep of at most 0.02 seconds.");
            if (GameOver || dt == 0f) return;
            horizontal = Clamp(horizontal, -1f, 1f);
            vertical = Clamp(vertical, -1f, 1f);
            float length = (float)Math.Sqrt(horizontal * horizontal + vertical * vertical);
            if (length > 1f) { horizontal /= length; vertical /= length; }
            PlayerX = Clamp(PlayerX + horizontal * PlayerSpeed * dt,
                -HalfWidth + PlayerHalfWidth, HalfWidth - PlayerHalfWidth);
            PlayerY = Clamp(PlayerY + vertical * PlayerSpeed * dt,
                -HalfHeight + PlayerHalfHeight, HalfHeight - PlayerHalfHeight);

            shotTimer -= dt;
            if (shooting && shotTimer <= 0f)
            {
                Bullets.Add(new Body(PlayerX, PlayerY + PlayerHalfHeight + BulletHalfHeight));
                shotTimer = ShotInterval;
            }
            spawnTimer -= dt;
            if (spawnTimer <= 0f)
            {
                float range = HalfWidth - EnemyHalfSize;
                Enemies.Add(new Body(((float)random.NextDouble() * 2f - 1f) * range,
                    HalfHeight + EnemyHalfSize));
                spawnTimer = SpawnInterval;
            }
            for (int i = 0; i < Bullets.Count; i++) Bullets[i].Y += BulletSpeed * dt;
            for (int i = 0; i < Enemies.Count; i++) Enemies[i].Y -= EnemySpeed * dt;

            // Resolve shots before contact/escape: a hit on the same step saves the player.
            for (int b = Bullets.Count - 1; b >= 0; b--)
            {
                for (int e = Enemies.Count - 1; e >= 0; e--)
                {
                    if (!Overlap(Bullets[b].X, Bullets[b].Y, BulletHalfWidth, BulletHalfHeight,
                        Enemies[e].X, Enemies[e].Y, EnemyHalfSize, EnemyHalfSize)) continue;
                    Bullets.RemoveAt(b);
                    Enemies.RemoveAt(e);
                    Score += 10;
                    break;
                }
            }
            for (int e = 0; e < Enemies.Count; e++)
            {
                Body enemy = Enemies[e];
                if (Overlap(PlayerX, PlayerY, PlayerHalfWidth, PlayerHalfHeight,
                    enemy.X, enemy.Y, EnemyHalfSize, EnemyHalfSize))
                {
                    End("Your ship was hit.");
                    break;
                }
                if (enemy.Y + EnemyHalfSize < -HalfHeight)
                {
                    End("An enemy got through.");
                    break;
                }
            }
            for (int b = Bullets.Count - 1; b >= 0; b--)
                if (Bullets[b].Y - BulletHalfHeight > HalfHeight) Bullets.RemoveAt(b);
        }

        private void End(string reason) { GameOver = true; EndReason = reason; }
        private static float Clamp(float value, float min, float max)
        { return Math.Max(min, Math.Min(max, value)); }
        private static bool Overlap(float ax, float ay, float aw, float ah,
            float bx, float by, float bw, float bh)
        { return Math.Abs(ax - bx) <= aw + bw && Math.Abs(ay - by) <= ah + bh; }
    }
}
