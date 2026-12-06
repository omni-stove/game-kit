using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // 同じ敵を何体も並べる群れがあるので、enemyIds は重なりを許す。
    public sealed class TroopSpec
    {
        public TroopSpec(string id, IReadOnlyList<string> enemyIds, string nameKey = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            EnemyIds = ContentGuard.Ids(enemyIds, true, nameof(enemyIds));

            // 敵のいない戦闘は始めた時点で終わってしまうので、読み込みで断る。
            if (EnemyIds.Count == 0)
            {
                throw new ArgumentException(nameof(enemyIds) + " must name at least one enemy", nameof(enemyIds));
            }

            NameKey = SpecGuard.NameKey(nameKey);
        }

        public string Id { get; }

        public IReadOnlyList<string> EnemyIds { get; }

        public string NameKey { get; }
    }
}
