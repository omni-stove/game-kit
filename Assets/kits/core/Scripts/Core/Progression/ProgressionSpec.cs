using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace GameKit.Core
{
    public sealed class ProgressionSpec
    {
        public const int DefaultKillXp = 100;
        public const int DefaultAssistXp = 50;
        public const int DefaultMatchXp = 250;
        public const int DefaultWinXp = 500;

        private static readonly int[] _defaultLevels = { 0, 500, 1500, 3000, 5000, 7500, 10500, 14000, 18000, 22500 };

        // キルのタグはジャンルが決めるので、既定ではどのタグにも経験値を足さない。
        public static readonly ProgressionSpec Default = new ProgressionSpec(
            DefaultKillXp, DefaultAssistXp, DefaultMatchXp, DefaultWinXp, _defaultLevels, Array.Empty<ProgressionUnlock>());

        private readonly IdTable<ProgressionKillTag> _killTags;

        public ProgressionSpec(
            int killXp,
            int assistXp,
            int matchXp,
            int winXp,
            IEnumerable<int> levels,
            IEnumerable<ProgressionUnlock> unlocks,
            IEnumerable<ProgressionKillTag> killTags = null)
        {
            SpecGuard.NonNegative(killXp, nameof(killXp));
            SpecGuard.NonNegative(assistXp, nameof(assistXp));
            SpecGuard.NonNegative(matchXp, nameof(matchXp));
            SpecGuard.NonNegative(winXp, nameof(winXp));
            if (levels == null)
            {
                throw new ArgumentNullException(nameof(levels));
            }

            if (unlocks == null)
            {
                throw new ArgumentNullException(nameof(unlocks));
            }

            var levelList = new List<int>(levels);
            if (levelList.Count == 0)
            {
                throw new ArgumentException("levels must have at least level 1", nameof(levels));
            }

            if (levelList[0] != 0)
            {
                throw new ArgumentException(
                    $"levels must start at 0 xp for level 1, but start at {levelList[0].ToString(CultureInfo.InvariantCulture)}", nameof(levels));
            }

            for (var i = 1; i < levelList.Count; i++)
            {
                if (levelList[i] <= levelList[i - 1])
                {
                    throw new ArgumentException(
                        $"levels must rise: level {(i + 1).ToString(CultureInfo.InvariantCulture)} needs {levelList[i].ToString(CultureInfo.InvariantCulture)} xp, "
                        + $"not more than level {i.ToString(CultureInfo.InvariantCulture)} ({levelList[i - 1].ToString(CultureInfo.InvariantCulture)})",
                        nameof(levels));
                }
            }

            var unlockTable = new IdTable<ProgressionUnlock>(
                new List<ProgressionUnlock>(unlocks), unlock => unlock.Id, "unlocks", true, nameof(unlocks));
            foreach (var unlock in unlockTable.Items)
            {
                if (unlock.Level > levelList.Count)
                {
                    throw new ArgumentException(
                        $"unlock '{unlock.Id}' needs level {unlock.Level.ToString(CultureInfo.InvariantCulture)}, "
                        + $"but the levels end at {levelList.Count.ToString(CultureInfo.InvariantCulture)}",
                        nameof(unlocks));
                }
            }

            _killTags = new IdTable<ProgressionKillTag>(
                new List<ProgressionKillTag>(killTags ?? Array.Empty<ProgressionKillTag>()), tag => tag.Tag, "killTags", true, nameof(killTags));

            KillXp = killXp;
            AssistXp = assistXp;
            MatchXp = matchXp;
            WinXp = winXp;
            Levels = new ReadOnlyCollection<int>(levelList);
            Unlocks = unlockTable.Items;
        }

        public int KillXp { get; }

        // キルに付いたタグごとに KillXp へ足す分。並びは書いた順。
        public IReadOnlyList<ProgressionKillTag> KillTags => _killTags.Items;

        public int AssistXp { get; }

        public int MatchXp { get; }

        public int WinXp { get; }

        public IReadOnlyList<int> Levels { get; }

        public int MaxLevel => Levels.Count;

        public IReadOnlyList<ProgressionUnlock> Unlocks { get; }

        // 書いていないタグは 0。
        public int XpOfKillTag(string tag)
        {
            return _killTags.TryFind(tag, out var killTag) ? killTag.Xp : 0;
        }

        public override string ToString()
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "kill={0} tags={1} assist={2} match={3} win={4} levels={5} maxXp={6} unlocks={7}",
                KillXp, string.Join(",", KillTags), AssistXp, MatchXp, WinXp, Levels.Count, Levels[Levels.Count - 1], Unlocks.Count);
        }
    }
}
