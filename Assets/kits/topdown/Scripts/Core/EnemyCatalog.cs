using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace TopDown.Core
{
    public sealed class EnemyCatalog
    {
        public const string GruntId = "grunt";
        public const string StalkerId = "stalker";

        private readonly Dictionary<string, EnemySpec> _byId = new Dictionary<string, EnemySpec>(StringComparer.Ordinal);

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
