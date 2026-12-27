using System;
using SpaceShooter;

internal static class GameModelTests
{
    private static int passed;
    private static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception("FAIL: " + name);
        passed++;
        Console.WriteLine("PASS: " + name);
    }
    private static void Near(float expected, float actual, string name)
    { Check(Math.Abs(expected - actual) < 0.002f, name); }
    private static void Steps(GameModel game, int count, float x = 0, float y = 0, bool fire = false)
    { for (int i = 0; i < count; i++) game.Tick(GameModel.FixedStep, x, y, fire); }
    private static GameModel WithEnemy()
    {
        var game = new GameModel();
        Steps(game, 121);
        Check(game.Enemies.Count == 1, "one enemy spawns after one second");
        return game;
    }
    public static int Main()
    {
        try
        {
            var game = new GameModel();
            Check(game.Score == 0 && !game.IsGameOver && game.Enemies.Count == 0 && game.Bullets.Count == 0,
                "initial state is empty and playing");
            Near(-3.8f, game.PlayerY, "initial player position");
            Steps(game, 60, 1);
            Near(3, game.PlayerX, "right movement speed");
            Steps(game, 60, -1);
            Near(0, game.PlayerX, "left movement speed");
            game.Restart();
            Steps(game, 30, 0, 1);
            Near(-2.3f, game.PlayerY, "up movement speed");
            Steps(game, 30, 0, -1);
            Near(-3.8f, game.PlayerY, "down movement speed");
            Steps(game, 20);
            Near(-3.8f, game.PlayerY, "release stops immediately");
            game.Restart();
            Steps(game, 60, 1, 1);
            Near(3, (float)Math.Sqrt(game.PlayerX * game.PlayerX +
                (game.PlayerY + 3.8f) * (game.PlayerY + 3.8f)), "diagonal speed normalized");
            game.Restart();
            Steps(game, 240, 1);
            Near(GameModel.HalfWidth - GameModel.PlayerWidth / 2, game.PlayerX, "right boundary");
            game.Restart();
            Steps(game, 240, -1);
            Near(-GameModel.HalfWidth + GameModel.PlayerWidth / 2, game.PlayerX, "left boundary");
            game.Restart();
            Steps(game, 20, 0, -1);
            Near(-GameModel.HalfHeight + GameModel.PlayerHeight / 2, game.PlayerY, "bottom boundary");
            game.Restart();
            Steps(game, 190, 0, 1);
            Near(GameModel.HalfHeight - GameModel.PlayerHeight / 2, game.PlayerY, "top boundary");
            game.Restart();
            Steps(game, 1, 0, 0, true);
            Check(game.Bullets.Count == 1, "shoot creates a bullet");
            float bulletY = game.Bullets[0].Y;
            Steps(game, 1);
            Check(game.Bullets[0].Y > bulletY, "bullets move upward");
            Steps(game, 8, 0, 0, true);
            Check(game.Bullets.Count == 1, "shot cooldown blocks rapid duplicate shots");
            Steps(game, 14, 0, 0, true);
            Check(game.Bullets.Count == 2, "held fire repeats after cooldown");
            game.Restart();
            Steps(game, 1, 0, 0, true);
            Steps(game, 100);
            Check(game.Bullets.Count == 0, "offscreen bullets are removed");

            game = WithEnemy();
            float enemyY = game.Enemies[0].Y;
            Steps(game, 10);
            Check(game.Enemies[0].Y < enemyY, "enemy moves down");
            Check(Math.Abs(game.Enemies[0].X) <= GameModel.HalfWidth - GameModel.EnemyWidth / 2,
                "spawn is inside horizontal bounds");
            game.Enemies[0].X = game.PlayerX;
            game.Enemies[0].Y = game.PlayerY + 1.5f;
            Steps(game, 15, 0, 0, true);
            Check(game.Score == 10 && game.Enemies.Count == 0 && game.Bullets.Count == 0,
                "bullet collision removes both bodies and awards ten points exactly once");
            Check(!game.IsGameOver, "shooting an enemy does not end the game");

            game = WithEnemy();
            game.Enemies[0].X = game.PlayerX;
            game.Enemies[0].Y = game.PlayerY;
            Steps(game, 1);
            Check(game.IsGameOver && game.GameOverReason.Contains("hit"), "player collision ends the game");
            enemyY = game.Enemies[0].Y;
            float playerX = game.PlayerX;
            Steps(game, 60, 1, 1, true);
            Near(enemyY, game.Enemies[0].Y, "enemies freeze on game over");
            Near(playerX, game.PlayerX, "player freezes on game over");
            Check(game.Bullets.Count == 0, "no shooting after game over");
            game.Restart();
            Check(!game.IsGameOver && game.Score == 0 && game.Enemies.Count == 0 && game.Bullets.Count == 0 &&
                game.GameOverReason == string.Empty, "restart clears game-over state, score and bodies");
            Near(0, game.PlayerX, "restart restores player x");
            Near(-3.8f, game.PlayerY, "restart restores player y");
            Steps(game, 1, 0, 0, true);
            Check(game.Bullets.Count == 1, "restart resets shooting cooldown");
            game = WithEnemy();
            game.Enemies[0].Y = -GameModel.HalfHeight - GameModel.EnemyHeight;
            Steps(game, 1);
            Check(game.IsGameOver && game.GameOverReason.Contains("escaped"), "escaped enemy ends the game");
            game.Restart();
            Steps(game, 800);
            Check(game.IsGameOver, "idling eventually loses");

            game.Restart();
            game.Tick(0, 1, 1, true);
            Check(game.PlayerX == 0 && game.Bullets.Count == 0, "zero timestep does nothing");
            bool rejected = false;
            try { game.Tick(1, 0, 0, false); } catch (ArgumentOutOfRangeException) { rejected = true; }
            Check(rejected, "unsafe large timestep is rejected");
            rejected = false;
            try { game.Tick(float.NaN, 0, 0, false); } catch (ArgumentOutOfRangeException) { rejected = true; }
            Check(rejected, "NaN timestep is rejected");
            rejected = false;
            try { game.Tick(GameModel.FixedStep, float.NaN, 0, false); } catch (ArgumentException) { rejected = true; }
            Check(rejected, "invalid movement is rejected");
            // Exercise shot interception at the largest accepted timestep.
            game = WithEnemy();
            game.Enemies[0].X = game.PlayerX;
            game.Enemies[0].Y = game.PlayerY + 1.3f;
            for (int i = 0; i < 8; i++) game.Tick(1f / 60f, 0, 0, true);
            Check(game.Score == 10, "projectile collision at largest allowed step");
            Console.WriteLine("All " + passed + " assertions passed.");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}
