using System;
using System.Collections.Generic;

namespace SpaceShooter
{
    // Plain C#: the same fixed-step simulation is used by Unity and the console tests.
    public sealed class ShooterModel
    {
        public const float HalfWidth = 8f, HalfHeight = 4.5f;
        public const float PlayerSpeed = 6f, BulletSpeed = 12f, EnemySpeed = 2.4f;
        public const float ShotInterval = 0.18f, SpawnInterval = 0.9f;
        public const float FixedStep = 1f / 60f;

        public sealed class Body
        {
            public int Id;
            public float X, Y, PreviousX, PreviousY, HalfX, HalfY;
            public bool Alive = true;
        }

        private struct Contact
        {
            public float Time;
            public Body Bullet, Enemy;
        }

        public readonly Body Player = new Body { HalfX = 0.4f, HalfY = 0.3f };
        public readonly List<Body> Bullets = new List<Body>();
        public readonly List<Body> Enemies = new List<Body>();
        public int Score { get; private set; }
        public bool GameOver { get; private set; }
        public string EndReason { get; private set; }
        private readonly Random random;
        private readonly List<Contact> contacts = new List<Contact>();
        private float spawnTimer, shotTimer;
        private int nextId;

        public ShooterModel(int? seed = null)
        {
            random = seed.HasValue ? new Random(seed.Value) : new Random();
            Restart();
        }

        public void Restart()
        {
            Bullets.Clear();
            Enemies.Clear();
            contacts.Clear();
            Score = 0;
            GameOver = false;
            EndReason = string.Empty;
            Player.X = Player.PreviousX = 0f;
            Player.Y = Player.PreviousY = -3.4f;
            Player.Alive = true;
            spawnTimer = SpawnInterval;
            shotTimer = 0f;
            nextId = 1;
        }

        public void Step(float dt, float horizontal, float vertical, bool shooting)
        {
            if (GameOver || dt <= 0f) return;
            dt = Math.Min(dt, 0.05f);
            SavePosition(Player);
            float length = (float)Math.Sqrt(horizontal * horizontal + vertical * vertical);
            if (length > 1f) { horizontal /= length; vertical /= length; }
            Player.X = Clamp(Player.X + horizontal * PlayerSpeed * dt,
                -HalfWidth + Player.HalfX, HalfWidth - Player.HalfX);
            // Keep the player in the lower half, clear of the spawn line.
            Player.Y = Clamp(Player.Y + vertical * PlayerSpeed * dt,
                -HalfHeight + Player.HalfY, -Player.HalfY);

            shotTimer = Math.Max(0f, shotTimer - dt);
            if (shooting && shotTimer <= 0f)
            {
                Bullets.Add(NewBody(Player.X, Player.Y + 0.55f, 0.075f, 0.2f));
                shotTimer = ShotInterval;
            }
            spawnTimer -= dt;
            if (spawnTimer <= 0f)
            {
                float x = (float)(random.NextDouble() * 14.4 - 7.2);
                Enemies.Add(NewBody(x, HalfHeight + 0.4f, 0.45f, 0.35f));
                spawnTimer += SpawnInterval;
            }
            foreach (Body bullet in Bullets)
            {
                SavePosition(bullet);
                bullet.Y += BulletSpeed * dt;
            }
            foreach (Body enemy in Enemies)
            {
                SavePosition(enemy);
                enemy.Y -= EnemySpeed * dt;
            }

            // Swept relative AABBs include both objects' motion: no thin-bullet tunnelling.
            // Resolve in time order so a bullet cannot hit through a nearer enemy.
            contacts.Clear();
            foreach (Body enemy in Enemies)
            {
                float time;
                if (Sweep(Player, enemy, out time))
                    contacts.Add(new Contact { Time = time, Enemy = enemy });
                foreach (Body bullet in Bullets)
                    if (Sweep(bullet, enemy, out time))
                        contacts.Add(new Contact { Time = time, Bullet = bullet, Enemy = enemy });
            }
            contacts.Sort((a, b) =>
            {
                int order = a.Time.CompareTo(b.Time);
                if (order != 0) return order;
                // At an exact tie, a ship collision takes precedence over a shot.
                return (a.Bullet == null ? 0 : a.Bullet.Id).CompareTo(
                    b.Bullet == null ? 0 : b.Bullet.Id);
            });
            foreach (Contact contact in contacts)
            {
                if (!contact.Enemy.Alive) continue;
                if (contact.Bullet == null)
                {
                    EndGame("Your ship was hit.");
                    break;
                }
                if (!contact.Bullet.Alive) continue;
                contact.Bullet.Alive = false;
                contact.Enemy.Alive = false;
                Score += 10;
            }
            foreach (Body enemy in Enemies)
                if (enemy.Alive && enemy.Y + enemy.HalfY < -HalfHeight)
                {
                    EndGame("An enemy got through.");
                    break;
                }
            Bullets.RemoveAll(b => !b.Alive || b.Y - b.HalfY > HalfHeight);
            Enemies.RemoveAll(e => !e.Alive);
        }

        private void EndGame(string reason)
        {
            if (GameOver) return;
            GameOver = true;
            EndReason = reason;
        }

        private Body NewBody(float x, float y, float halfX, float halfY)
        {
            return new Body { Id = nextId++, X = x, Y = y, PreviousX = x,
                PreviousY = y, HalfX = halfX, HalfY = halfY };
        }

        private static void SavePosition(Body body)
        {
            body.PreviousX = body.X;
            body.PreviousY = body.Y;
        }

        private static float Clamp(float x, float min, float max)
        {
            return Math.Max(min, Math.Min(max, x));
        }

        public static bool Sweep(Body a, Body b, out float time)
        {
            float enter = 0f, exit = 1f;
            bool hit = Axis(a.PreviousX - b.PreviousX,
                (a.X - a.PreviousX) - (b.X - b.PreviousX), a.HalfX + b.HalfX, ref enter, ref exit)
                && Axis(a.PreviousY - b.PreviousY,
                (a.Y - a.PreviousY) - (b.Y - b.PreviousY), a.HalfY + b.HalfY, ref enter, ref exit);
            time = enter;
            return hit;
        }

        private static bool Axis(float position, float motion, float radius, ref float enter, ref float exit)
        {
            if (Math.Abs(motion) < 0.000001f) return Math.Abs(position) <= radius;
            float t1 = (-radius - position) / motion;
            float t2 = (radius - position) / motion;
            enter = Math.Max(enter, Math.Min(t1, t2));
            exit = Math.Min(exit, Math.Max(t1, t2));
            return enter <= exit;
        }
    }
}
