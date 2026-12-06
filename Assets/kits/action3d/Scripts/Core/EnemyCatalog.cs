using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Action3D.Core
{
    public sealed class EnemyCatalog
    {
        public const string WalkerId = "walker";
        public const string SpinyId = "spiny";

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
