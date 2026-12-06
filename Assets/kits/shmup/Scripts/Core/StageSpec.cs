using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Numerics;

namespace Shmup.Core
{
    // 1 ステージの敵の出し方。道中の敵 (spawns) をステージの始めからの時刻で出し、道中の敵がみな倒れるか去ってから boss.at 秒でボスを出す。
    // ボスの時刻を道中の後からにするのは、道中で手間取ってもボスが道中の敵と重なって出てこないようにするため。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class StageSpec
    {
        public StageSpec(IEnumerable<SpawnSpec> spawns, SpawnSpec boss)
        {
            if (spawns == null)
            {
                throw new ArgumentNullException(nameof(spawns));
            }

            Boss = boss ?? throw new ArgumentNullException(nameof(boss));

            var list = new List<SpawnSpec>();
            foreach (var spawn in spawns)
            {
                if (spawn == null)
                {
                    throw new ArgumentException("spawns must not contain null", nameof(spawns));
                }

                // 道中の敵は道筋の終わりで去るので、点が 1 つだと現れたその場で去ってしまう。
                if (spawn.Path.Count < 2)
                {
                    throw new ArgumentException("spawn " + list.Count.ToString(CultureInfo.InvariantCulture) + " ('" + spawn.EnemyId + "') needs at least two path points to move along", nameof(spawns));
                }

                list.Add(spawn);
            }

            // Game は先頭から時刻の来た敵を出すので、書いた順ではなく時刻の順に並べておく。同じ時刻は書いた順を保つ。
            var ordered = new List<SpawnSpec>(list.Count);
            foreach (var spawn in list)
            {
                var at = ordered.Count;
                while (at > 0 && ordered[at - 1].At > spawn.At)
                {
                    at--;
                }

                ordered.Insert(at, spawn);
            }

            Spawns = new ReadOnlyCollection<SpawnSpec>(ordered);
        }

        public static StageSpec Default { get; } = new StageSpec(
            new[]
            {
                Drone(1f, 96f, -1f),
                Drone(1.6f, 96f, -1f),
                Drone(2.2f, 96f, -1f),
                Drone(4f, 288f, 1f),
                Drone(4.6f, 288f, 1f),
                Drone(5.2f, 288f, 1f),
                new SpawnSpec(7f, EnemyCatalog.TurretId, new[] { new Vector2(192f, 480f), new Vector2(192f, 320f), new Vector2(192f, 500f) }),
                Drone(10f, 64f, 1f),
                Drone(10f, 320f, -1f),
                Drone(11f, 64f, 1f),
                Drone(11f, 320f, -1f),
            },
            new SpawnSpec(2f, EnemyCatalog.CoreId, new[] { new Vector2(192f, 520f), new Vector2(192f, 340f) }));

        public IReadOnlyList<SpawnSpec> Spawns { get; }

        public SpawnSpec Boss { get; }

        private static SpawnSpec Drone(float at, float x, float side)
        {
            return new SpawnSpec(at, EnemyCatalog.DroneId, new[]
            {
                new Vector2(x, 480f),
                new Vector2(x, 340f),
                new Vector2(192f + (side * 240f), 260f),
            });
        }
    }
}
