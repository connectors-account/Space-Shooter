using System;
using SpaceShooter;

internal static class ModelTests
{
    private static int passed;

    private static void Check(string name, Action test)
    {
        test();
        passed++;
        Console.WriteLine("PASS " + name);
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static bool Near(float a, float b) { return Math.Abs(a - b) < 0.001f; }

    private static ShooterModel.Body Body(int id, float x, float y, float hx = 0.45f, float hy = 0.35f)
    {
        return new ShooterModel.Body { Id = id, X = x, PreviousX = x, Y = y,
            PreviousY = y, HalfX = hx, HalfY = hy };
    }

    private static void Frames(ShooterModel model, int count, float x = 0, float y = 0, bool shooting = false)
    {
        for (int i = 0; i < count; i++) model.Step(ShooterModel.FixedStep, x, y, shooting);
    }

    public static int Main()
    {
        try
        {
            Check("clean initial state", () => {
                var m = new ShooterModel(1);
                Assert(!m.GameOver && m.Score == 0 && m.Enemies.Count == 0 && m.Bullets.Count == 0, "Initial state");
                Assert(Near(m.Player.X, 0) && Near(m.Player.Y, -3.4f), "Spawn position");
            });
            Check("four movement directions and immediate stop", () => {
                foreach (var direction in new[] { new[] { 1f, 0f }, new[] { -1f, 0f }, new[] { 0f, 1f }, new[] { 0f, -1f } })
                {
                    var m = new ShooterModel(1);
                    m.Player.Y = -2f;
                    Frames(m, 5, direction[0], direction[1]);
                    Assert(Near(m.Player.X, direction[0] * 0.5f) && Near(m.Player.Y, -2f + direction[1] * 0.5f), "Movement delta");
                    float x = m.Player.X, y = m.Player.Y;
                    Frames(m, 5);
                    Assert(Near(x, m.Player.X) && Near(y, m.Player.Y), "Stop");
                }
            });
            Check("diagonal speed normalized", () => {
                var m = new ShooterModel(1); m.Player.Y = -2;
                Frames(m, 5, 1, 1);
                float distance = (float)Math.Sqrt(m.Player.X * m.Player.X + (m.Player.Y + 2) * (m.Player.Y + 2));
                Assert(Near(distance, 0.5f), "Diagonal speed boost");
            });
            Check("all player bounds", () => {
                foreach (var direction in new[] { new[] { 1f, 0f }, new[] { -1f, 0f }, new[] { 0f, 1f }, new[] { 0f, -1f } })
                {
                    var m = new ShooterModel(1); Frames(m, 90, direction[0], direction[1]);
                    Assert(Math.Abs(m.Player.X) <= 7.6f && m.Player.Y >= -4.2f && m.Player.Y <= -0.3f, "Out of bounds");
                }
            });
            Check("shot cadence and upward motion", () => {
                var m = new ShooterModel(1); Frames(m, 30, 0, 0, true);
                Assert(m.Bullets.Count == 3 && m.Bullets[0].Y > m.Bullets[2].Y, "Shot cadence");
                Assert(m.Score == 0, "Firing alone must not score");
            });
            Check("spawn interval, safe position and falling movement", () => {
                var m = new ShooterModel(1); Frames(m, 53);
                Assert(m.Enemies.Count == 0, "Premature spawn"); Frames(m, 2);
                Assert(m.Enemies.Count == 1 && Math.Abs(m.Enemies[0].X) <= 7.2f, "Spawn missing or offscreen");
                float y = m.Enemies[0].Y; Frames(m, 10);
                Assert(Near(y - m.Enemies[0].Y, 0.4f), "Wrong falling speed");
            });
            Check("swept collision prevents tunnelling", () => {
                var bullet = Body(1, 0, -2, 0.075f, 0.2f); bullet.Y = 2;
                var enemy = Body(2, 0, 0); enemy.Y = -0.2f;
                float time;
                Assert(ShooterModel.Sweep(bullet, enemy, out time) && time > 0 && time < 1, "Missed crossing");
                bullet.X = bullet.PreviousX = 2;
                Assert(!ShooterModel.Sweep(bullet, enemy, out time), "False collision");
            });
            Check("edge contact and existing overlap", () => {
                float time;
                var a = Body(1, 0, 0, 0.5f, 0.5f);
                var b = Body(2, 1, 0, 0.5f, 0.5f);
                Assert(ShooterModel.Sweep(a, b, out time) && Near(time, 0), "Touching edge");
                b.X = b.PreviousX = 0;
                Assert(ShooterModel.Sweep(a, b, out time), "Existing overlap");
            });
            Check("kill removes both bodies and awards ten points", () => {
                var m = new ShooterModel(1);
                m.Enemies.Add(Body(100, 0, 0)); m.Bullets.Add(Body(101, 0, -0.7f, 0.075f, 0.2f));
                Frames(m, 1);
                Assert(m.Score == 10 && m.Enemies.Count == 0 && m.Bullets.Count == 0 && !m.GameOver, "Kill result");
            });
            Check("one enemy cannot award twice", () => {
                var m = new ShooterModel(1); m.Enemies.Add(Body(100, 0, 0));
                m.Bullets.Add(Body(101, 0, -0.5f)); m.Bullets.Add(Body(102, 0, -0.5f));
                Frames(m, 1);
                Assert(m.Score == 10 && m.Bullets.Count == 1, "Duplicate hit score");
            });
            Check("one shot hits nearest enemy only", () => {
                var m = new ShooterModel(1);
                m.Enemies.Add(Body(100, 0, 0.15f)); m.Enemies.Add(Body(101, 0, 0));
                m.Bullets.Add(Body(102, 0, -0.7f, 0.075f, 0.2f)); m.Step(0.05f, 0, 0, false);
                Assert(m.Score == 10 && m.Enemies.Count == 1 && m.Enemies[0].Id == 100, "Wrong collision ordering");
            });
            Check("ship hit freezes simulation", () => {
                var m = new ShooterModel(1); m.Enemies.Add(Body(100, m.Player.X, m.Player.Y)); Frames(m, 1);
                Assert(m.GameOver && m.EndReason == "Your ship was hit.", "No game over");
                float y = m.Player.Y; Frames(m, 60, 1, 1, true);
                Assert(Near(m.Player.Y, y) && m.Bullets.Count == 0 && m.Score == 0, "Game continued");
            });
            Check("escaped enemy ends game", () => {
                var m = new ShooterModel(1); m.Enemies.Add(Body(100, 7, -4.9f)); Frames(m, 1);
                Assert(m.GameOver && m.EndReason == "An enemy got through.", "Escape not detected");
            });
            Check("idle run reaches game over", () => {
                var m = new ShooterModel(17); Frames(m, 420);
                Assert(m.GameOver, "Idling never loses");
            });
            Check("offscreen bullets removed", () => {
                var m = new ShooterModel(1); m.Bullets.Add(Body(100, 0, 4.8f, 0.075f, 0.2f)); Frames(m, 1);
                Assert(m.Bullets.Count == 0, "Bullet leak");
            });
            Check("restart clears score, game over, bodies and timers", () => {
                var m = new ShooterModel(1);
                for (int i = 0; i < 100; i++)
                {
                    m.Enemies.Add(Body(100, 0, 0)); m.Bullets.Add(Body(101, 0, -0.5f)); Frames(m, 1);
                    Assert(m.Score == 10, "Setup kill");
                    m.Enemies.Add(Body(102, m.Player.X, m.Player.Y)); Frames(m, 1);
                    m.Restart();
                    Assert(!m.GameOver && m.Score == 0 && m.Bullets.Count == 0 && m.Enemies.Count == 0
                        && Near(m.Player.Y, -3.4f) && m.EndReason == "", "Incomplete restart");
                }
                Frames(m, 1, 0, 0, true); Assert(m.Bullets.Count == 1, "Cannot shoot after restart");
            });
            Check("zero and negative timestep do nothing", () => {
                var m = new ShooterModel(1); m.Step(0, 1, 1, true); m.Step(-1, 1, 1, true);
                Assert(Near(m.Player.X, 0) && m.Bullets.Count == 0 && m.Enemies.Count == 0, "Invalid step mutated state");
            });
            Check("oversized timestep is bounded", () => {
                var m = new ShooterModel(1); m.Step(10, 1, 0, false);
                Assert(Near(m.Player.X, 0.3f) && m.Enemies.Count == 0, "Unbounded timestep");
            });
            Console.WriteLine("Passed " + passed + " model tests. Unity integration and Windows runtime were NOT tested.");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine("FAIL after " + passed + " tests: " + error.Message);
            return 1;
        }
    }
}
