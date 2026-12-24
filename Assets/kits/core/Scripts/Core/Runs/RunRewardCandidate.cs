using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 強化の効き目はゲームが Id から決めるので、出し方だけを持つ。
    public sealed class RunRewardCandidate
    {
        public const double DefaultWeight = 1.0;
        public const int DefaultMaxCount = 1;

        public RunRewardCandidate(
            string id,
            double weight = DefaultWeight,
            string rarity = null,
            int maxCount = DefaultMaxCount,
            IReadOnlyList<string> requires = null,
            string unlock = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            if (!(weight >= 0.0) || double.IsInfinity(weight))
            {
                throw new ArgumentOutOfRangeException(nameof(weight), weight, "weight must be a finite non-negative number");
            }

            Weight = weight;
            Rarity = SpecGuard.ReferenceId(rarity);
            MaxCount = SpecGuard.AtLeast(maxCount, 1, nameof(maxCount));
            Requires = SpecLists.UniqueIds(requires, nameof(requires));
            Unlock = SpecGuard.ReferenceId(unlock);
        }

        public string Id { get; }

        // 0 なら出さない。
        public double Weight { get; }

        // 空なら珍しさを分けない。
        public string Rarity { get; }

        // 1 周の間に取れる数。
        public int MaxCount { get; }

        // 同じ周回でどれも 1 つ以上取っていれば出せる。
        public IReadOnlyList<string> Requires { get; }

        // 空なら解放を待たずに出せる。
        public string Unlock { get; }
    }
}
