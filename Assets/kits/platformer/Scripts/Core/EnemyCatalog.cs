using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Platformer.Core
{
    public sealed class EnemyCatalog
    {
        public const string WalkerId = "walker";
        public const string ChaserId = "chaser";
        public const string ShooterId = "shooter";

        private readonly Dictionary<string, EnemySpec> _byId = new Dictionary<string, EnemySpec>(StringComparer.Ordinal);

        public EnemyCatalog(IEnumerable<EnemySpec> kinds)
        {
            if (kinds == null)
            {
                throw new ArgumentNullException(nameof(kinds));
            }

            var list = new List<EnemySpec>();
            foreach (var kind in kinds)
            {
                if (kind == null)
                {
                    throw new ArgumentException("kinds must not contain null", nameof(kinds));
                }

                if (!_byId.TryAdd(kind.Id, kind))
                {
                    throw new ArgumentException("enemy id '" + kind.Id + "' is used by more than one kind", nameof(kinds));
                }

                list.Add(kind);
            }

            Kinds = new ReadOnlyCollection<EnemySpec>(list);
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

        public IReadOnlyList<EnemySpec> Kinds { get; }

        public bool Contains(string id)
        {
            return id != null && _byId.ContainsKey(id);
        }

        public EnemySpec Find(string id)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (!_byId.TryGetValue(id, out var kind))
            {
                throw new ArgumentOutOfRangeException(nameof(id), id, "no enemy kind with this id");
            }

            return kind;
        }
    }
}
