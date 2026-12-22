using System;
using SpaceShooter;

internal static class GameModelTests
{
    private const float Dt = 1f / 120f;
    private static int passed;

    private static void Check(string name, Action test)
    {
        test();
        passed++;
        Console.WriteLine("PASS: " + name);
    }
    private static void Assert(bool condition, string message)
    { if (!condition) throw new Exception(message); }
    private static void Near(float actual, float expected)
    { Assert(Math.Abs(actual - expected) < 0.001f, actual + " != " + expected); }
    private static GameModel Fresh() { return new GameModel(42); }
    private static void Advance(GameModel game, int count, float x = 0f, float y = 0f, bool shoot = false)
    { for (int i = 0; i < count; i++) game.Tick(Dt, x, y, shoot); }

    public static int Main()
    {
        try
        {
            Check("initial state", () => {
                var g = Fresh();
                Near(g.PlayerX, 0f); Near(g.PlayerY, -3.6f);
                Assert(g.Score == 0 && !g.GameOver && g.Enemies.Count == 0 && g.Bullets.Count == 0, "dirty start");
            });
            Check("four movement directions and immediate stop", () => {
                foreach (int sign in new[] { -1, 1 }) {
                    var g = Fresh(); Advance(g, 12, sign, 0f); Near(g.PlayerX, sign * 0.6f);
                    float x = g.PlayerX; Advance(g, 12); Near(g.PlayerX, x);
                    g = Fresh(); Advance(g, 12, 0f, sign); Near(g.PlayerY, -3.6f + sign * 0.6f);
                }
            });
            Check("normalized diagonal speed", () => {
                var g = Fresh(); Advance(g, 60, 1f, 1f);
                Near((float)Math.Sqrt(g.PlayerX * g.PlayerX + (g.PlayerY + 3.6f) * (g.PlayerY + 3.6f)), 3f);
            });
            Check("all four movement boundaries", () => {
                foreach (int sign in new[] { -1, 1 }) {
                    var g = Fresh(); Advance(g, 240, sign, 0f);
                    Near(g.PlayerX, sign * (GameModel.HalfWidth - GameModel.PlayerHalfWidth));
                    g = Fresh(); Advance(g, 240, 0f, sign);
                    Near(g.PlayerY, sign * (GameModel.HalfHeight - GameModel.PlayerHalfHeight));
                }
            });
            Check("shooting cooldown and upward travel", () => {
                var g = Fresh(); Advance(g, 1, 0f, 0f, true);
                Assert(g.Bullets.Count == 1, "first shot missing");
                float y = g.Bullets[0].Y; Advance(g, 10, 0f, 0f, true);
                Assert(g.Bullets.Count == 1, "cooldown ignored");
                Near(g.Bullets[0].Y - y, 10f * Dt * GameModel.BulletSpeed);
                Advance(g, 12, 0f, 0f, true); Assert(g.Bullets.Count == 2, "held fire failed");
            });
            Check("enemy spawn delay, interval, bounds and downward travel", () => {
                var g = Fresh(); Advance(g, 120); Assert(g.Enemies.Count == 0, "unsafe immediate spawn");
                Advance(g, 30); Assert(g.Enemies.Count == 1, "enemy not spawned");
                float y = g.Enemies[0].Y; Advance(g, 12);
                Near(y - g.Enemies[0].Y, 12f * Dt * GameModel.EnemySpeed);
                Advance(g, 100); Assert(g.Enemies.Count == 2, "spawn interval failed");
                foreach (var enemy in g.Enemies)
                    Assert(Math.Abs(enemy.X) <= GameModel.HalfWidth - GameModel.EnemyHalfSize, "spawn outside bounds");
            });
            Check("bullet collision scores once and removes both bodies", () => {
                var g = Fresh(); g.Enemies.Add(new GameModel.Body(0f, 0f));
                g.Bullets.Add(new GameModel.Body(0f, -0.1f)); Advance(g, 1);
                Assert(g.Score == 10 && g.Enemies.Count == 0 && g.Bullets.Count == 0, "hit resolution");
                Advance(g, 10); Assert(g.Score == 10, "duplicate score");
            });
            Check("one shot cannot kill two overlapping enemies", () => {
                var g = Fresh(); g.Enemies.Add(new GameModel.Body(0f, 0f));
                g.Enemies.Add(new GameModel.Body(0f, 0f)); g.Bullets.Add(new GameModel.Body(0f, 0f));
                Advance(g, 1); Assert(g.Score == 10 && g.Enemies.Count == 1, "double kill");
            });
            Check("multiple simultaneous hits do not skip list entries", () => {
                var g = Fresh();
                for (int i = 0; i < 3; i++) { g.Enemies.Add(new GameModel.Body(i * 2f, 0f)); g.Bullets.Add(new GameModel.Body(i * 2f, 0f)); }
                Advance(g, 1); Assert(g.Score == 30 && g.Enemies.Count == 0 && g.Bullets.Count == 0, "skipped hit");
            });
            Check("shot outside enemy bounds misses", () => {
                var g = Fresh(); g.Enemies.Add(new GameModel.Body(0f, 0f));
                g.Bullets.Add(new GameModel.Body(0.5f, 0f)); Advance(g, 1);
                Assert(g.Score == 0 && g.Enemies.Count == 1, "false collision");
            });
            Check("shot crossing an enemy cannot tunnel at fixed step", () => {
                var g = Fresh(); g.Enemies.Add(new GameModel.Body(0f, 0f));
                g.Bullets.Add(new GameModel.Body(0f, -1f)); Advance(g, 20);
                Assert(g.Score == 10, "tunnelled through enemy");
            });
            Check("contact game over freezes all simulation", () => {
                var g = Fresh(); g.Enemies.Add(new GameModel.Body(g.PlayerX, g.PlayerY)); Advance(g, 1);
                Assert(g.GameOver && g.EndReason == "Your ship was hit.", "no contact game over");
                float y = g.Enemies[0].Y; float x = g.PlayerX; Advance(g, 120, 1f, 1f, true);
                Near(g.Enemies[0].Y, y); Near(g.PlayerX, x); Assert(g.Bullets.Count == 0, "firing after death");
            });
            Check("escaped enemy game over", () => {
                var g = Fresh(); g.Enemies.Add(new GameModel.Body(5f, -5.4f)); Advance(g, 1);
                Assert(g.GameOver && g.EndReason == "An enemy got through.", "escape ignored");
            });
            Check("offscreen bullets removed", () => {
                var g = Fresh(); g.Bullets.Add(new GameModel.Body(0f, 5.3f)); Advance(g, 1);
                Assert(g.Bullets.Count == 0, "bullet leak");
            });
            Check("repeated restart resets state and firing timers", () => {
                var g = Fresh();
                for (int i = 0; i < 20; i++) {
                    g.Enemies.Add(new GameModel.Body(0f, 0f)); g.Bullets.Add(new GameModel.Body(0f, 0f)); Advance(g, 1);
                    g.Enemies.Add(new GameModel.Body(g.PlayerX, g.PlayerY)); Advance(g, 1);
                    g.Restart();
                    Assert(!g.GameOver && g.Score == 0 && g.Enemies.Count == 0 && g.Bullets.Count == 0 && g.EndReason == "", "dirty restart");
                    Near(g.PlayerX, 0f); Near(g.PlayerY, -3.6f);
                    Advance(g, 1, 0f, 0f, true); Assert(g.Bullets.Count == 1, "shot timer not reset"); g.Restart();
                }
            });
            Check("zero timestep and invalid timestep guard", () => {
                var g = Fresh(); g.Tick(0f, 1f, 1f, true); Near(g.PlayerX, 0f);
                foreach (float dt in new[] { -1f, 0.1f, float.NaN, float.PositiveInfinity }) {
                    bool rejected = false;
                    try { g.Tick(dt, 0f, 0f, false); } catch (ArgumentOutOfRangeException) { rejected = true; }
                    Assert(rejected, "invalid timestep accepted");
                }
            });
            Console.WriteLine(passed + " gameplay-rule checks passed. Unity integration and Windows build are NOT covered.");
            return 0;
        }
        catch (Exception exception) { Console.Error.WriteLine(exception); return 1; }
    }
}
