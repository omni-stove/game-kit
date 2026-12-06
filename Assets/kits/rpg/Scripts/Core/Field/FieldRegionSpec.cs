using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // 前に出会ってからの歩数で確率を上げ、出会った直後に続けて出会いにくくする。safeSteps 歩までは出会わず、その先は 1 歩ごとに chancePerStep ずつ
    // maxChance まで上がる。群れが 1 つも無い地域では出会わない。
    public sealed class FieldRegionSpec
    {
        public const int DefaultSafeSteps = 3;
        public const float DefaultChancePerStep = 0.03f;
        public const float DefaultMaxChance = 0.25f;

        public FieldRegionSpec(
            string id,
            IReadOnlyList<FieldTroopWeight> troops = null,
            int safeSteps = DefaultSafeSteps,
            float chancePerStep = DefaultChancePerStep,
            float maxChance = DefaultMaxChance)
        {
            Id = SpecLists.Id(id, nameof(id));
            Troops = ContentGuard.List(troops, nameof(troops));

            // 重みの合計を乱数の幅に使うので、int に収まらない合計は断る。
            long total = 0;
            foreach (var troop in Troops)
            {
                total += troop.Weight;
            }

            if (total > int.MaxValue)
            {
                throw new ArgumentException(nameof(troops) + " weights add up to " + total + ", above " + int.MaxValue, nameof(troops));
            }

            TotalWeight = (int)total;
            SafeSteps = SpecGuard.NonNegative(safeSteps, nameof(safeSteps));
            ChancePerStep = SpecGuard.Fraction(chancePerStep, nameof(chancePerStep));
            MaxChance = SpecGuard.Fraction(maxChance, nameof(maxChance));
        }

        public string Id { get; }

        public IReadOnlyList<FieldTroopWeight> Troops { get; }

        public int TotalWeight { get; }

        public int SafeSteps { get; }

        public float ChancePerStep { get; }

        public float MaxChance { get; }

        // steps は前に出会ってから、この地域のマスを歩いた数 (今の 1 歩を含む)。
        public float ChanceAt(int steps)
        {
            if (Troops.Count == 0 || steps <= SafeSteps)
            {
                return 0f;
            }

            return (float)Math.Min(MaxChance, (double)(steps - SafeSteps) * ChancePerStep);
        }
    }
}
