using System;
using NUnit.Framework;
using RailShooter.Core;
using Vector2 = System.Numerics.Vector2;
using Vector3 = System.Numerics.Vector3;

namespace RailShooter.Tests
{
    public static class TestGames
    {
        public const float Step = 1f / 60f;

        public static readonly InputFrame Shoot = new InputFrame(Vector2.Zero, Vector2.Zero, true, false, false, false);
        public static readonly InputFrame RollOnly = new InputFrame(Vector2.Zero, Vector2.Zero, false, true, false, false);

        // +z へまっすぐ 1000 進む、出現表の無い道筋。的は AddTarget で置く。
        public static Game Straight()
        {
            return new Game(Spec.Default, new RailPath("line", new[] { Vector3.Zero, new Vector3(0f, 0f, 1000f) }, new[] { 10f }));
        }

        // 1 秒で道筋の終わりに着き、キットの既定のボスと戦うステージ。
        public static Game BossAtOnce()
        {
            var path = new RailPath("short", new[] { Vector3.Zero, new Vector3(0f, 0f, 10f) }, new[] { 10f });
            var stage = new StageSpec("short", "short", Array.Empty<SpawnSpec>(), Array.Empty<RingSpec>(), EnemyCatalog.WardenId);
            return new Game(Spec.Default, path, stage, EnemyCatalog.Default);
        }

        public static void Run(Game game, InputFrame input, float seconds)
        {
            for (var t = 0f; t < seconds && !game.IsOver; t += Step)
            {
                game.Step(input, Step);
            }
        }

        public static Enemy RunUntilAnEnemyAppears(Game game)
        {
            for (var i = 0; i < 60 * 30 && !game.IsOver; i++)
            {
                game.Step(InputFrame.None, Step);
                if (game.Enemies.Count > 0)
                {
                    return game.Enemies[0];
                }
            }

            Assert.Fail("no enemy appeared");
            return null;
        }
    }
}
