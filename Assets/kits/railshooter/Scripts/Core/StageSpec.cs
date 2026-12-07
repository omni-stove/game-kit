using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace RailShooter.Core
{
    // 1 つのステージ。PathId の道筋を飛び、出現表の敵と輪を道のりの順に出し、終わりで BossId のボスと戦う。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class StageSpec
    {
        public StageSpec(string id, string pathId, IEnumerable<SpawnSpec> spawns, IEnumerable<RingSpec> rings, string bossId)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("id must not be empty", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(pathId))
            {
                throw new ArgumentException("pathId must not be empty", nameof(pathId));
            }

            Id = id.Trim();
            PathId = pathId.Trim();
            Spawns = SortedByAt(spawns, s => s.At, nameof(spawns));
            Rings = SortedByAt(rings, r => r.At, nameof(rings));
            BossId = string.IsNullOrWhiteSpace(bossId) ? null : bossId.Trim();
        }

        public string Id { get; }

        public string PathId { get; }

        // At の順に並ぶ。同じ At の行は書いた順に出す。
        public IReadOnlyList<SpawnSpec> Spawns { get; }

        public IReadOnlyList<RingSpec> Rings { get; }

        // null ならボスがおらず、道筋の終わりに着けば勝ち。
        public string BossId { get; }

        public bool HasBoss => BossId != null;

        internal static StageSpec Bare(RailPath path)
        {
            return new StageSpec(path.Id, path.Id, Array.Empty<SpawnSpec>(), Array.Empty<RingSpec>(), null);
        }

        // 出現表とボスが引く Id が enemies に全部あるかを確かめる。遊んでいる途中で引けずに止まらないよう、始める前に断る。
        internal void CheckAgainst(EnemyCatalog enemies, string paramName)
        {
            foreach (var spawn in Spawns)
            {
                if (!enemies.ContainsEnemy(spawn.EnemyId))
                {
                    throw new ArgumentException("stage '" + Id + "' spawns enemy '" + spawn.EnemyId + "', which is not an enemy kind", paramName);
                }
            }

            if (HasBoss && !enemies.ContainsBoss(BossId))
            {
                throw new ArgumentException("stage '" + Id + "' ends with boss '" + BossId + "', which is not a boss", paramName);
            }
        }

        // 道筋の終わりより先の at は着く前に道筋が終わり、出ない敵や輪になるため、始める前に断る。
        internal void CheckAgainst(RailPath path, string paramName)
        {
            foreach (var spawn in Spawns)
            {
                if (spawn.At > path.Length)
                {
                    throw new ArgumentException("stage '" + Id + "' spawns '" + spawn.EnemyId + "' at " + spawn.At + ", past the end of path '" + path.Id + "' (" + path.Length + ")", paramName);
                }
            }

            foreach (var ring in Rings)
            {
                if (ring.At > path.Length)
                {
                    throw new ArgumentException("stage '" + Id + "' places a ring at " + ring.At + ", past the end of path '" + path.Id + "' (" + path.Length + ")", paramName);
                }
            }
        }

        private static ReadOnlyCollection<T> SortedByAt<T>(IEnumerable<T> items, Func<T, float> atOf, string paramName)
            where T : class
        {
            if (items == null)
            {
                throw new ArgumentNullException(paramName);
            }

            // null を StableOrder に任せず先に断るのは、どの項目の誤りかを paramName で示すため。
            var written = new List<T>(items);
            if (written.Contains(null))
            {
                throw new ArgumentException(paramName + " must not contain null", paramName);
            }

            return new ReadOnlyCollection<T>(StableOrder.By(written, item => atOf(item)));
        }
    }
}
