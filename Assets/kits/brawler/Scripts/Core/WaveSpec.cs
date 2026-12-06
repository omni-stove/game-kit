using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Brawler.Core
{
    public sealed class WaveSpec
    {
        public WaveSpec(IReadOnlyList<SpawnSpec> enemies)
        {
            if (enemies == null)
            {
                throw new ArgumentNullException(nameof(enemies));
            }

            // 敵のいない波は倒す相手がいないまま区画を抜けさせてしまい、波を分けた意味が無いので断る。
            if (enemies.Count == 0)
            {
                throw new ArgumentException("a wave must have at least one enemy", nameof(enemies));
            }

            var copy = new SpawnSpec[enemies.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = enemies[i] ?? throw new ArgumentException("enemies must not contain null", nameof(enemies));
            }

            Enemies = new ReadOnlyCollection<SpawnSpec>(copy);
        }

        public IReadOnlyList<SpawnSpec> Enemies { get; }
    }
}
