using System;
using System.Collections.Generic;
using System.Numerics;

namespace Shmup.Core.Tests
{
    // 既定の画面 (384 × 448、自機は (192, 48) から) のまま、敵と弾幕だけをテストごとに小さく組む。
    internal static class TestContent
    {
        public const string BossId = "boss";
        public const string GruntId = "grunt";
        public const string DownId = "down";
        public const string RingId = "ring";

        // ボスは道中の後から数えて出るので、テストの長さより十分に遠くしてボスを出さない。
        public const float Never = 10000f;

        public static readonly PatternCatalog Patterns = new PatternCatalog(new[]
        {
            new Pattern(DownId, PatternKind.Fan, count: 1, angle: 270f, speed: 120f, radius: 2f),
            new Pattern(RingId, PatternKind.Ring, count: 8, speed: 60f, radius: 2f),
        });

        public static readonly InputFrame Bomb = new InputFrame(Vector2.Zero, false, false, true);

        public static EnemySpec Kind(string id, params PhaseSpec[] phases)
        {
            return new EnemySpec(id, phases, radius: 10f, speed: 60f, score: 100);
        }

        public static SpawnSpec Spawn(float at, string enemyId, params Vector2[] path)
        {
            return new SpawnSpec(at, enemyId, path);
        }

        public static Content Make(IEnumerable<SpawnSpec> spawns, SpawnSpec boss, IEnumerable<EnemySpec> kinds, Spec spec = null)
        {
            return new Content(spec ?? Spec.Default, Patterns, new EnemyCatalog(kinds), new StageSpec(spawns, boss));
        }

        public static Game BossOnly(EnemySpec boss, Vector2 at, Spec spec = null)
        {
            return new Game(Make(Array.Empty<SpawnSpec>(), Spawn(0f, boss.Id, at), new[] { boss }, spec));
        }

        public static Game Empty(Spec spec = null)
        {
            var idle = Kind(BossId, new PhaseSpec());
            return new Game(Make(Array.Empty<SpawnSpec>(), Spawn(Never, BossId, new Vector2(192f, 400f)), new[] { idle }, spec));
        }

        public static void Run(Game game, InputFrame input, int steps)
        {
            for (var i = 0; i < steps; i++)
            {
                game.Step(input);
            }
        }

        public static InputFrame Move(float x, float y, bool focus = false)
        {
            return new InputFrame(new Vector2(x, y), focus, false, false);
        }

        public static InputFrame Shoot(bool focus)
        {
            return new InputFrame(Vector2.Zero, focus, true, false);
        }
    }
}
