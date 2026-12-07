using System;
using SpaceShooter;

// Outside Assets: this console harness is not included in the Unity player.
internal static class SimulationTests
{
    private static int passed;
    private static void Check(string name, Action test)
    {
        test();
        passed++;
        Console.WriteLine("PASS " + name);
    }
    private static void Assert(bool condition, string message)
    { if (!condition) throw new Exception(message); }
    private static void Near(float actual, float expected)
    { Assert(Math.Abs(actual - expected) < .002f, actual + " != " + expected); }
    private static void Advance(GameSimulation game, int frames, float x = 0f, float y = 0f, bool fire = false)
    { for (int i = 0; i < frames; i++) game.Tick(1f / 60f, x, y, fire); }

    private static void Main()
    {
        Check("initial state", () => {
            var g = new GameSimulation();
            Near(g.PlayerX, 0); Near(g.PlayerY, -4.5f);
            Assert(!g.IsGameOver && g.Score == 0 && g.Enemies.Count == 0 && g.Bullets.Count == 0, "Bad initial state");
        });
        Check("cardinal movement and immediate stop", () => {
            var g = new GameSimulation(); Advance(g, 30, 1);
            Near(g.PlayerX, 3.5f); Advance(g, 10); Near(g.PlayerX, 3.5f);
            Advance(g, 30, -1); Near(g.PlayerX, 0);
            Advance(g, 30, 0, 1); Near(g.PlayerY, -1);
        });
        Check("diagonal speed is normalized", () => {
            var g = new GameSimulation(); Advance(g, 30, 1, 1);
            float x = g.PlayerX, y = g.PlayerY + 4.5f;
            Near((float)Math.Sqrt(x * x + y * y), 3.5f);
        });
        Check("all four boundaries", () => {
            var g = new GameSimulation();
            Advance(g, 60, -1, -1); Near(g.PlayerY, -5.6f);
            g.Enemies.Clear(); Advance(g, 60, -1); Near(g.PlayerX, -7.55f);
            for (int i = 0; i < 4; i++) { g.Enemies.Clear(); Advance(g, 60, 1, 1); }
            Near(g.PlayerX, 7.55f); Near(g.PlayerY, 4.6f);
        });
        Check("shot spawns immediately and is rate limited", () => {
            var g = new GameSimulation(); g.Tick(.01f, 0, 0, true);
            Assert(g.Bullets.Count == 1, "First shot missing");
            Advance(g, 5, 0, 0, true); Assert(g.Bullets.Count == 1, "Cooldown ignored");
            Advance(g, 10, 0, 0, true); Assert(g.Bullets.Count == 2, "Held fire did not repeat");
        });
        Check("bullets move upward and are cleaned up", () => {
            var g = new GameSimulation(); g.Tick(.01f, 0, 0, true);
            float start = g.Bullets[0].Y; Advance(g, 10);
            Assert(g.Bullets[0].Y > start, "Bullet did not move up");
            Advance(g, 55); Assert(g.Bullets.Count == 0, "Offscreen bullet retained");
        });
        Check("delayed spawns and one downward enemy type", () => {
            var g = new GameSimulation(); Advance(g, 60);
            Assert(g.Enemies.Count == 0, "Spawn safety delay missing");
            Advance(g, 15); Assert(g.Enemies.Count == 1, "First spawn missing");
            float start = g.Enemies[0].Y; Advance(g, 10);
            Assert(g.Enemies[0].Y < start && Math.Abs(g.Enemies[0].X) <= 7.4f, "Invalid enemy motion or spawn");
        });
        Check("bullet collision scores and removes both", () => {
            var g = new GameSimulation();
            g.Enemies.Add(new GameSimulation.Body { X = 0, Y = 0 });
            g.Bullets.Add(new GameSimulation.Body { X = 0, Y = -.4f });
            g.Tick(.01f, 0, 0, false);
            Assert(g.Score == 10 && g.Enemies.Count == 0 && g.Bullets.Count == 0, "Hit resolution failed");
        });
        Check("one bullet cannot double-score overlapping enemies", () => {
            var g = new GameSimulation();
            g.Enemies.Add(new GameSimulation.Body { X = 0, Y = 0 });
            g.Enemies.Add(new GameSimulation.Body { X = 0, Y = 0 });
            g.Bullets.Add(new GameSimulation.Body { X = 0, Y = 0 });
            g.Tick(.01f, 0, 0, false);
            Assert(g.Score == 10 && g.Enemies.Count == 1, "Duplicate hit");
        });
        Check("substeps prevent fast-shot tunneling", () => {
            var g = new GameSimulation();
            g.Enemies.Add(new GameSimulation.Body { X = 0, Y = 0 });
            g.Bullets.Add(new GameSimulation.Body { X = 0, Y = -1 });
            g.Tick(.1f, 0, 0, false); Assert(g.Score == 10, "Bullet skipped target");
        });
        Check("ship collision ends and freezes game", () => {
            var g = new GameSimulation();
            g.Enemies.Add(new GameSimulation.Body { X = g.PlayerX, Y = g.PlayerY });
            g.Tick(.01f, 0, 0, false);
            Assert(g.IsGameOver && g.EndReason == "Your ship was hit.", "No collision loss");
            float x = g.PlayerX, y = g.Enemies[0].Y;
            Advance(g, 60, 1, 1, true);
            Near(g.PlayerX, x); Near(g.Enemies[0].Y, y); Assert(g.Bullets.Count == 0, "Game-over shooting");
        });
        Check("escaped enemy ends game", () => {
            var g = new GameSimulation();
            g.Enemies.Add(new GameSimulation.Body { X = 7, Y = -6.4f });
            g.Tick(.01f, 0, 0, false);
            Assert(g.IsGameOver && g.EndReason.Contains("passed"), "No escape loss");
        });
        Check("restart clears score, entities, loss and timers", () => {
            var g = new GameSimulation();
            g.Enemies.Add(new GameSimulation.Body { X = 0, Y = 0 });
            g.Bullets.Add(new GameSimulation.Body { X = 0, Y = 0 });
            g.Tick(.01f, 0, 0, false);
            g.Enemies.Add(new GameSimulation.Body { X = 7, Y = -7 });
            g.Tick(.01f, 0, 0, false); g.Restart();
            Assert(!g.IsGameOver && g.Score == 0 && g.Enemies.Count == 0 && g.Bullets.Count == 0 && g.EndReason == "", "Restart left stale state");
            Near(g.PlayerX, 0); Near(g.PlayerY, -4.5f);
            g.Tick(.01f, 0, 0, true); Assert(g.Bullets.Count == 1, "Restart cooldown not reset");
        });
        Check("zero time, stalled frame and invalid time", () => {
            var g = new GameSimulation(); g.Tick(0, 1, 1, true);
            Near(g.PlayerX, 0); Assert(g.Bullets.Count == 0, "Zero time mutated state");
            g.Tick(100, 1, 0, false); Near(g.PlayerX, .7f);
            foreach (float value in new[] { -1f, float.NaN, float.PositiveInfinity })
            {
                bool threw = false;
                try { g.Tick(value, 0, 0, false); } catch (ArgumentOutOfRangeException) { threw = true; }
                Assert(threw, "Invalid time accepted");
            }
        });
        Check("repeatable reset spawn sequence", () => {
            var g = new GameSimulation(); Advance(g, 80); float firstX = g.Enemies[0].X;
            g.Restart(); Advance(g, 80); Near(g.Enemies[0].X, firstX);
        });
        Console.WriteLine(passed + " simulation checks passed. This is not a Unity or Windows player test.");
    }
}
