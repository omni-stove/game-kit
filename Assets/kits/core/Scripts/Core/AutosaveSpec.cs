using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class AutosaveSpec
    {
        public const float DefaultIntervalSeconds = 300f;
        public const float DefaultMinGapSeconds = 60f;

        // 何が保存を止めるか (戦闘・カット・落下など) はジャンルで変わるので、キットは理由を持たずにゲームのデータに任せる。
        public static IReadOnlyList<string> DefaultBlockingReasons { get; } = Array.Empty<string>();

        public static AutosaveSpec Default { get; } = new AutosaveSpec();

        public AutosaveSpec(
            float intervalSeconds = DefaultIntervalSeconds,
            float minGapSeconds = DefaultMinGapSeconds,
            IReadOnlyList<string> blockingReasons = null)
        {
            IntervalSeconds = SpecGuard.NonNegativeFinite(intervalSeconds, nameof(intervalSeconds));
            MinGapSeconds = SpecGuard.NonNegativeFinite(minGapSeconds, nameof(minGapSeconds));
            BlockingReasons = blockingReasons == null ? DefaultBlockingReasons : Normalize(blockingReasons, nameof(blockingReasons));
        }

        public float IntervalSeconds { get; }

        public float MinGapSeconds { get; }

        public IReadOnlyList<string> BlockingReasons { get; }

        public bool SavesOnInterval => IntervalSeconds > 0f;

        public bool Blocks(string reasonId)
        {
            if (string.IsNullOrWhiteSpace(reasonId))
            {
                return false;
            }

            var id = reasonId.Trim();
            foreach (var reason in BlockingReasons)
            {
                if (string.Equals(reason, id, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static string[] Normalize(IReadOnlyList<string> reasons, string paramName)
        {
            var copy = new List<string>(reasons.Count);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var reason in reasons)
            {
                if (string.IsNullOrWhiteSpace(reason))
                {
                    throw new ArgumentException(paramName + " must not contain an empty Id", paramName);
                }

                var id = reason.Trim();
                if (seen.Add(id))
                {
                    copy.Add(id);
                }
            }

            return copy.ToArray();
        }
    }
}
