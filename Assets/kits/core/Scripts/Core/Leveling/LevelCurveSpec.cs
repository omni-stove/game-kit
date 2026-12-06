using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class LevelCurveSpec
    {
        public const int DefaultMaxLevel = 99;

        public const float DefaultBaseExperience = 10f;

        public const float DefaultExponent = 2f;

        // どのステータスがどう伸びるかはゲームが決めるので、キットは空の一覧を既定にする。
        public static IReadOnlyList<LevelGrowthSpec> DefaultGrowth { get; } = Array.AsReadOnly(Array.Empty<LevelGrowthSpec>());

        public static LevelCurveSpec Default { get; } = new LevelCurveSpec();

        private readonly int[] _table;
        private readonly long[] _totals;
        private readonly LevelGrowthSpec[] _growth;

        public LevelCurveSpec(
            int maxLevel = DefaultMaxLevel,
            float baseExperience = DefaultBaseExperience,
            float exponent = DefaultExponent,
            IReadOnlyList<int> experienceTable = null,
            IReadOnlyList<LevelGrowthSpec> growth = null)
        {
            MaxLevel = SpecGuard.AtLeast(maxLevel, 1, nameof(maxLevel));
            BaseExperience = SpecGuard.PositiveFinite(baseExperience, nameof(baseExperience));
            Exponent = SpecGuard.NonNegativeFinite(exponent, nameof(exponent));
            _table = CopyTable(experienceTable, maxLevel);
            _totals = Totals(maxLevel, baseExperience, exponent, _table);
            _growth = SpecLists.UniqueById(growth ?? DefaultGrowth, g => g.StatId, nameof(growth));
            foreach (var entry in _growth)
            {
                if (entry.Gains.Count != 1 && entry.Gains.Count != maxLevel - 1)
                {
                    throw new ArgumentException(
                        "growth of the stat '" + entry.StatId + "' must have 1 value or " + (maxLevel - 1) + " values (one per level up), but has " + entry.Gains.Count,
                        nameof(growth));
                }
            }
        }

        public int MaxLevel { get; }

        public float BaseExperience { get; }

        public float Exponent { get; }

        public bool UsesTable => _table != null;

        public IReadOnlyList<int> ExperienceTable => _table;

        public IReadOnlyList<LevelGrowthSpec> Growth => _growth;

        public long TotalExperienceFor(int level)
        {
            return _totals[RequireLevel(level, nameof(level)) - 1];
        }

        public long ExperienceToNext(int level)
        {
            RequireLevel(level, nameof(level));
            return level == MaxLevel ? 0L : _totals[level] - _totals[level - 1];
        }

        public int LevelFor(long experience)
        {
            if (experience < 0L)
            {
                throw new ArgumentOutOfRangeException(nameof(experience), experience, nameof(experience) + " must not be negative");
            }

            var level = 1;
            while (level < MaxLevel && experience >= _totals[level])
            {
                level++;
            }

            return level;
        }

        public LevelGrowthSpec FindGrowth(string statId)
        {
            return SpecLists.FindById(_growth, g => g.StatId, statId);
        }

        public float GrowthBetween(string statId, int fromLevel, int toLevel)
        {
            RequireLevel(fromLevel, nameof(fromLevel));
            RequireLevel(toLevel, nameof(toLevel));
            if (toLevel < fromLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(toLevel), toLevel, nameof(toLevel) + " must not be below " + nameof(fromLevel));
            }

            var growth = FindGrowth(statId);
            if (growth == null)
            {
                return 0f;
            }

            var sum = 0f;
            for (var level = fromLevel + 1; level <= toLevel; level++)
            {
                sum += growth.GainOnReaching(level);
            }

            return sum;
        }

        private int RequireLevel(int level, string paramName)
        {
            if (level < 1 || level > MaxLevel)
            {
                throw new ArgumentOutOfRangeException(paramName, level, paramName + " must be between 1 and " + MaxLevel);
            }

            return level;
        }

        private static int[] CopyTable(IReadOnlyList<int> experienceTable, int maxLevel)
        {
            if (experienceTable == null)
            {
                return null;
            }

            // 足りなければ上限まで上がれず、余れば読まれない値になるので、上限に合う数だけを受け付ける。
            if (experienceTable.Count != maxLevel - 1)
            {
                throw new ArgumentException(
                    nameof(experienceTable) + " must have " + (maxLevel - 1) + " values (one per level up), but has " + experienceTable.Count,
                    nameof(experienceTable));
            }

            var copy = new int[experienceTable.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                // 0 の段があると経験値を足さずに上がるので断る。
                if (experienceTable[i] <= 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(experienceTable), experienceTable[i], nameof(experienceTable) + " must hold positive values");
                }

                copy[i] = experienceTable[i];
            }

            return copy;
        }

        private static long[] Totals(int maxLevel, float baseExperience, float exponent, int[] experienceTable)
        {
            // 経験値を足す側が上限を超えて溢れないよう、合計に余白を残す。
            const long limit = long.MaxValue / 2;
            var totals = new long[maxLevel];
            var sum = 0L;
            for (var level = 1; level < maxLevel; level++)
            {
                long step;
                if (experienceTable != null)
                {
                    step = experienceTable[level - 1];
                }
                else
                {
                    // 0 の段があると経験値を足さずに上がるので、式でも 1 段に少なくとも 1 は要るようにする。
                    var exact = Math.Max(1d, Math.Round(baseExperience * Math.Pow(level, exponent), MidpointRounding.AwayFromZero));
                    if (exact > limit)
                    {
                        throw new ArgumentOutOfRangeException(nameof(exponent), exponent, "the experience to reach level " + (level + 1) + " is too large");
                    }

                    step = (long)exact;
                }

                if (step > limit - sum)
                {
                    throw new ArgumentOutOfRangeException(
                        experienceTable != null ? nameof(experienceTable) : nameof(exponent), step, "the experience to reach level " + (level + 1) + " is too large");
                }

                sum += step;
                totals[level] = sum;
            }

            return totals;
        }
    }
}
