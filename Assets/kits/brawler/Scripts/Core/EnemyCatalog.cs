using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Brawler.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class EnemyCatalog
    {
        public const int DefaultAttackers = 2;
        public const float DefaultWaitDistance = 2.5f;
        public const float DefaultSeparationRadius = 1f;
        public const float DefaultSeparationStrength = 1f;

        private readonly IdTable<EnemySpec> _enemies;

        public EnemyCatalog(
            IReadOnlyList<EnemySpec> enemies,
            int attackers = DefaultAttackers,
            float waitDistance = DefaultWaitDistance,
            float separationRadius = DefaultSeparationRadius,
            float separationStrength = DefaultSeparationStrength)
        {
            if (enemies == null)
            {
                throw new ArgumentNullException(nameof(enemies));
            }

            // 空でも断らないのは、波が出す敵が無ければ Content が、どの波のどの敵が無いかを示して断るため。
            _enemies = new IdTable<EnemySpec>(enemies, e => e.Id, nameof(enemies), true);
            Attackers = SpecGuard.AtLeast(attackers, 1, nameof(attackers));
            WaitDistance = SpecGuard.PositiveFinite(waitDistance, nameof(waitDistance));
            SeparationRadius = SpecGuard.NonNegativeFinite(separationRadius, nameof(separationRadius));
            SeparationStrength = SpecGuard.NonNegativeFinite(separationStrength, nameof(separationStrength));
        }

        public static EnemyCatalog Default { get; } = new EnemyCatalog(new[]
        {
            new EnemySpec("grunt", 30, "jab1", 0.6f, true, 100, 60, "brawler.enemy.grunt"),
            new EnemySpec("brute", 60, "jab3", 0.45f, true, 300, 90, "brawler.enemy.brute"),
            new EnemySpec("boss", 200, "dashAttack", 0.5f, false, 5000, 75, "brawler.enemy.boss"),
        });

        public IReadOnlyList<EnemySpec> Enemies => _enemies.Items;

        public int Attackers { get; }

        public float WaitDistance { get; }

        public float SeparationRadius { get; }

        public float SeparationStrength { get; }

        public EnemySpec Find(string id)
        {
            return _enemies.TryFind(id, out var enemy) ? enemy : null;
        }
    }
}
