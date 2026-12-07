using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Action3D.Core
{
    public sealed class EnemyCatalog
    {
        public const string WalkerId = "walker";
        public const string SpinyId = "spiny";

        private readonly IdTable<EnemySpec> _kinds;

        // 空の一覧も受けるのは、敵を置かないステージだけで遊ぶ JSON を enemies: [] で書けるようにするため。
        public EnemyCatalog(IEnumerable<EnemySpec> kinds)
        {
            if (kinds == null)
            {
                throw new ArgumentNullException(nameof(kinds));
            }

            _kinds = new IdTable<EnemySpec>(new List<EnemySpec>(kinds), kind => kind.Id, "enemy kinds", true);
        }

        public static EnemyCatalog Default { get; } = new EnemyCatalog(new[]
        {
            new EnemySpec(
                WalkerId,
                nameKey: "action3d.enemy.walker",
                visualId: "enemy.walker",
                radius: 0.5f,
                height: 1f,
                patrolSpeed: 2f,
                chaseSpeed: 4f,
                sightRange: 6f,
                stompable: true,
                damage: 1),
            new EnemySpec(
                SpinyId,
                nameKey: "action3d.enemy.spiny",
                visualId: "enemy.spiny",
                radius: 0.5f,
                height: 0.75f,
                patrolSpeed: 1.5f,
                chaseSpeed: 3f,
                sightRange: 5f,
                stompable: false,
                damage: 1),
        });

        public IReadOnlyList<EnemySpec> Kinds => _kinds.Items;

        public bool Contains(string id)
        {
            return _kinds.Contains(id);
        }

        public EnemySpec Find(string id)
        {
            return _kinds.Find(id);
        }
    }
}
