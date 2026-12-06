using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace Rts.Core
{
    public sealed class RulesSpec
    {
        public const int DefaultTicksPerSecond = 20;
        public const int DefaultMaxCatchUpTicks = 5;
        public const int DefaultStartingOre = 200;

        public static readonly IReadOnlyDictionary<string, int> DefaultStartingStock = new ReadOnlyDictionary<string, int>(
            new Dictionary<string, int>(StringComparer.Ordinal) { { ResourceSpec.OreId, DefaultStartingOre } });

        public static readonly IReadOnlyList<DefeatSpec> DefaultDefeat = Array.AsReadOnly(new[] { new DefeatSpec(DefeatKinds.BasesLostId) });

        public RulesSpec(
            int ticksPerSecond = DefaultTicksPerSecond,
            int maxCatchUpTicks = DefaultMaxCatchUpTicks,
            IReadOnlyDictionary<string, int> startingStock = null,
            IReadOnlyList<DefeatSpec> defeat = null)
        {
            TicksPerSecond = SpecGuard.AtLeast(ticksPerSecond, 1, nameof(ticksPerSecond));
            MaxCatchUpTicks = SpecGuard.AtLeast(maxCatchUpTicks, 1, nameof(maxCatchUpTicks));

            var stock = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var entry in startingStock ?? DefaultStartingStock)
            {
                stock.Add(SpecLists.Id(entry.Key, nameof(startingStock)), SpecGuard.NonNegative(entry.Value, nameof(startingStock)));
            }

            StartingStock = new ReadOnlyDictionary<string, int>(stock);

            var conditions = new List<DefeatSpec>();
            foreach (var condition in defeat ?? DefaultDefeat)
            {
                conditions.Add(condition ?? throw new ArgumentException(nameof(defeat) + " must not contain null", nameof(defeat)));
            }

            // 条件が 1 つも無いと誰も負けず、試合が終わらない。
            if (conditions.Count == 0)
            {
                throw new ArgumentException(nameof(defeat) + " must list at least one condition", nameof(defeat));
            }

            Defeat = conditions.AsReadOnly();
        }

        public static RulesSpec Default { get; } = new RulesSpec();

        // 試合を進める固定の刻みの数。描画のフレームの長さで結果が変わらないよう、試合はこの刻みでだけ進める。
        public int TicksPerSecond { get; }

        // 1 フレームに追いつく刻みの上限。重いフレームの後に刻みを溜めて、次のフレームがさらに重くなるのを防ぐ。
        public int MaxCatchUpTicks { get; }

        public IReadOnlyDictionary<string, int> StartingStock { get; }

        // どれか 1 つを満たした陣営が負ける。
        public IReadOnlyList<DefeatSpec> Defeat { get; }

        public float TickSeconds => 1f / TicksPerSecond;
    }
}
