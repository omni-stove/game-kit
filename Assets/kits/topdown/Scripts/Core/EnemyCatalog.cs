using System;
using System.Collections.Generic;
using GameKit.Core;

namespace TopDown.Core
{
    public sealed class EnemyCatalog
    {
        public const string GruntId = "grunt";
        public const string StalkerId = "stalker";

        public static readonly EnemyCatalog Default = new EnemyCatalog(new[]
        {
            new EnemySpec(
                GruntId,
                nameKey: "topdown.enemy.grunt",
                visualId: "enemy.grunt",
                maxHealth: 68,
                radius: 0.45f,
                height: 1.6f,
                moveSpeed: 3.2f,
                attack: new AttackSpec(1.4f, 90f, 12, 0.45f, 1.2f)),
            new EnemySpec(
                StalkerId,
                nameKey: "topdown.enemy.stalker",
                visualId: "enemy.stalker",
                maxHealth: 40,
                radius: 0.35f,
                height: 1.4f,
                moveSpeed: 4f,
                attack: new AttackSpec(1.3f, 100f, 6, 0.2f, 1.6f, new StatusEffectSpec("poison", 3f, 0.5f, 2, "fx.poison"))),
        });

        private readonly IdTable<EnemySpec> _kinds;

        // 空の一覧を受け付けるのは、敵を置かない部屋だけで遊べるようにするため。
        public EnemyCatalog(IEnumerable<EnemySpec> kinds)
        {
            if (kinds == null)
            {
                throw new ArgumentNullException(nameof(kinds));
            }

            _kinds = new IdTable<EnemySpec>(new List<EnemySpec>(kinds), kind => kind.Id, "enemy kinds", true);
        }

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
