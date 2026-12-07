using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Shmup.Core
{
    public sealed class EnemyCatalog
    {
        public const string DroneId = "drone";
        public const string TurretId = "turret";
        public const string CoreId = "core";

        private readonly IdTable<EnemySpec> _table;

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
