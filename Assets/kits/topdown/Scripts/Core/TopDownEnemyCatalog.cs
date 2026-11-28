using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace TopDown.Core
{
    public sealed class TopDownEnemyCatalog
    {
        public const string GruntId = "grunt";
        public const string StalkerId = "stalker";

        private readonly Dictionary<string, TopDownEnemySpec> _byId = new Dictionary<string, TopDownEnemySpec>(StringComparer.Ordinal);

        public static readonly TopDownEnemyCatalog Default = new TopDownEnemyCatalog(new[]
        {
            new TopDownEnemySpec(
                GruntId,
                nameKey: "topdown.enemy.grunt",
                visualId: "enemy.grunt",
                maxHealth: 68,
                radius: 0.45f,
                height: 1.6f,
                moveSpeed: 3.2f,
                attack: new TopDownAttackSpec(1.4f, 90f, 12, 0.45f, 1.2f)),
            new TopDownEnemySpec(
                StalkerId,
                nameKey: "topdown.enemy.stalker",
                visualId: "enemy.stalker",
                maxHealth: 40,
                radius: 0.35f,
                height: 1.4f,
                moveSpeed: 4f,
                attack: new TopDownAttackSpec(1.3f, 100f, 6, 0.2f, 1.6f, new StatusEffectSpec("poison", 3f, 0.5f, 2, "fx.poison"))),
        });

        public TopDownEnemyCatalog(IEnumerable<TopDownEnemySpec> kinds)
        {
            if (kinds == null)
            {
                throw new ArgumentNullException(nameof(kinds));
            }

            var list = new List<TopDownEnemySpec>();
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

            Kinds = new ReadOnlyCollection<TopDownEnemySpec>(list);
        }

        public IReadOnlyList<TopDownEnemySpec> Kinds { get; }

        public bool Contains(string id)
        {
            return id != null && _byId.ContainsKey(id);
        }

        public TopDownEnemySpec Find(string id)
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
