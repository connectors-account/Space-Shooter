using System;
using TinySpaceShooter;

internal static class SimulationTests
{
    private static int passed;
    private static void Check(string name, bool condition)
    {
        if (!condition) throw new Exception("FAIL: " + name);
        Console.WriteLine("PASS: " + name);
        passed++;
    }
    private static bool Near(float a, float b) { return Math.Abs(a - b) < 0.002f; }
    private static ShooterSimulation Fresh() { return new ShooterSimulation(42); }
    private static void Step(ShooterSimulation game, int ticks, float x = 0, float y = 0, bool fire = false)
    { for (int i = 0; i < ticks; i++) game.Tick(ShooterSimulation.FixedStep, x, y, fire); }

    public static int Main()
    {
        try
        {
            var game = Fresh();
            Check("initial state", !game.GameOver && game.Score == 0 && game.Enemies.Count == 0 && game.Bullets.Count == 0 && Near(game.PlayerY, -3.6f));
            Step(game, 120, 1);
            Check("movement speed", Near(game.PlayerX, 6f));
            float x = game.PlayerX;
            Step(game, 5);
            Check("release stops immediately", Near(game.PlayerX, x));
            game = Fresh();
            Step(game, 60, 1, 1);
            Check("diagonal normalized", Near((float)Math.Sqrt(game.PlayerX * game.PlayerX + (game.PlayerY + 3.6f) * (game.PlayerY + 3.6f)), 3f));
            game = Fresh();
            Step(game, 200, 1);
            Check("right bound", Near(game.PlayerX, 7.55f));
            Step(game, 400, -1);
            Check("left bound", Near(game.PlayerX, -7.55f));
            game = Fresh(); Step(game, 200, 0, 1);
            Check("top bound", Near(game.PlayerY, 4.6f));
            game = Fresh(); Step(game, 200, 0, -1);
            Check("bottom bound", Near(game.PlayerY, -4.6f));
            game = Fresh(); Step(game, 120, 0, 0, true);
            Check("held fire cooldown", game.Bullets.Count >= 3 && game.Bullets.Count <= 6);
            Step(game, 120);
            Check("offscreen bullets removed", game.Bullets.Count == 0);
            game = Fresh(); Step(game, 150);
            Check("one descending enemy type spawns", game.Enemies.Count == 1 && game.Enemies[0].Y < 5.35f && Math.Abs(game.Enemies[0].X) <= 7.5f);
            float oldY = game.Enemies[0].Y;
            Step(game, 10);
            Check("enemy speed", Near(oldY - game.Enemies[0].Y, 2f * 10f / 120f));
            game = Fresh();
            game.Enemies.Add(new ShooterSimulation.Body(100, 0, 0));
            game.Bullets.Add(new ShooterSimulation.Body(101, 0, -0.6f));
            Step(game, 1);
            Check("swept bullet hit scores ten", game.Score == 10 && game.Enemies.Count == 0 && game.Bullets.Count == 0);
            game = Fresh();
            game.Enemies.Add(new ShooterSimulation.Body(100, 0, 0));
            game.Bullets.Add(new ShooterSimulation.Body(101, 2, -0.6f));
            Step(game, 1);
            Check("bullet miss does not score", game.Score == 0 && game.Enemies.Count == 1);
            game = Fresh();
            game.Enemies.Add(new ShooterSimulation.Body(100, 0, 0));
            game.Enemies.Add(new ShooterSimulation.Body(102, 0, 0));
            game.Bullets.Add(new ShooterSimulation.Body(101, 0, -0.6f));
            Step(game, 1);
            Check("one bullet hits only one enemy", game.Score == 10 && game.Enemies.Count == 1);
            game = Fresh();
            game.Enemies.Add(new ShooterSimulation.Body(100, game.PlayerX, game.PlayerY));
            Step(game, 1);
            Check("ship collision ends game", game.GameOver && game.EndReason == "Your ship was hit.");
            x = game.PlayerX;
            Step(game, 120, 1, 1, true);
            Check("game over freezes simulation", Near(x, game.PlayerX) && game.Bullets.Count == 0);
            game.Reset();
            Check("restart resets all gameplay state", !game.GameOver && game.Score == 0 && game.EndReason == "" && game.Enemies.Count == 0 && game.Bullets.Count == 0 && Near(game.PlayerX, 0) && Near(game.PlayerY, -3.6f));
            Step(game, 1, 0, 0, true);
            Check("restart can fire immediately", game.Bullets.Count == 1);
            game = Fresh();
            game.Enemies.Add(new ShooterSimulation.Body(100, 7, -5.36f));
            Step(game, 1);
            Check("escaped enemy ends game", game.GameOver && game.EndReason == "An enemy got through.");
            game = Fresh(); Step(game, 1200);
            Check("idle has reachable lose condition", game.GameOver);
            game = Fresh();
            game.Tick(0, 1, 1, true); game.Tick(-1, 1, 1, true); game.Tick(float.NaN, 1, 1, true);
            Check("invalid delta ignored", Near(game.PlayerX, 0) && game.Bullets.Count == 0);
            game.Tick(10, 1, 0, false);
            Check("large delta clamped", Near(game.PlayerX, 0.05f));
            Console.WriteLine("All " + passed + " simulation checks passed.");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error.Message); return 1; }
    }
}
