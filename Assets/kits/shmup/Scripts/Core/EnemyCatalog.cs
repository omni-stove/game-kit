using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Shmup.Core
{
    public sealed class EnemyCatalog
    {
        public const string DroneId = "drone";
        public const string TurretId = "turret";
        public const string CoreId = "core";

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
                DroneId,
                new[] { new PhaseSpec(health: 4, patternId: PatternCatalog.AimedId, rest: 1.5f) },
                nameKey: "shmup.enemy.drone",
                visualId: "enemy.drone",
                radius: 10f,
                speed: 90f,
                score: 100),
            new EnemySpec(
                TurretId,
                new[] { new PhaseSpec(health: 12, patternId: PatternCatalog.FanId, rest: 1f) },
                nameKey: "shmup.enemy.turret",
                visualId: "enemy.turret",
                radius: 14f,
                speed: 60f,
                score: 300),
            new EnemySpec(
                CoreId,
                new[]
                {
                    new PhaseSpec(health: 60, patternId: PatternCatalog.OpeningId, seconds: 20f, rest: 0.5f),
                    new PhaseSpec(health: 80, patternId: PatternCatalog.SpiralId, seconds: 20f, rest: 0.2f),
                    new PhaseSpec(health: 100, patternId: PatternCatalog.RingId, seconds: 25f, rest: 0.3f),
                },
                nameKey: "shmup.enemy.core",
                visualId: "enemy.core",
                radius: 24f,
                speed: 80f,
                score: 5000),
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
