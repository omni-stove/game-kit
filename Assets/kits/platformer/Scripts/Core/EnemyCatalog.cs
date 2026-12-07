using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Platformer.Core
{
    public sealed class EnemyCatalog
    {
        public const string WalkerId = "walker";
        public const string ChaserId = "chaser";
        public const string ShooterId = "shooter";

        private readonly IdTable<EnemySpec> _table;

        // 空を許すのは、JSON の空の配列を「種類無し」と読み、敵を置かない部屋だけで遊べるようにするため。
        public EnemyCatalog(IEnumerable<EnemySpec> kinds)
        {
            if (kinds == null)
            {
                throw new ArgumentNullException(nameof(kinds));
            }

            _table = new IdTable<EnemySpec>(new List<EnemySpec>(kinds), kind => kind.Id, "enemy kinds", true);
        }

        public static EnemyCatalog Default { get; } = new EnemyCatalog(new[]
        {
            new EnemySpec(
                WalkerId,
                nameKey: "platformer.enemy.walker",
                visualId: "enemy.walker",
                maxHealth: 2,
                width: 0.9f,
                height: 0.9f,
                moveSpeed: 2f,
                contactDamage: 1),
            new EnemySpec(
                ChaserId,
                nameKey: "platformer.enemy.chaser",
                visualId: "enemy.chaser",
                maxHealth: 3,
                width: 0.8f,
                height: 1.2f,
                moveSpeed: 3.5f,
                contactDamage: 1),
            new EnemySpec(
                ShooterId,
                nameKey: "platformer.enemy.shooter",
                visualId: "enemy.shooter",
                maxHealth: 2,
                width: 0.9f,
                height: 1.2f,
                moveSpeed: 0f,
                contactDamage: 1,
                shotSpeed: 7f,
                shotDamage: 1,
                shotCooldownSeconds: 1.5f,
                shotRange: 12f,
                shotSize: 0.3f),
        });

        public IReadOnlyList<EnemySpec> Kinds => _table.Items;

        public bool Contains(string id)
        {
            return _table.Contains(id);
        }

        public EnemySpec Find(string id)
        {
            return _table.Find(id);
        }
    }
}
