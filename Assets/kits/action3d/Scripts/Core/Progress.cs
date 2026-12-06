using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace Action3D.Core
{
    // セーブに残す進み具合。取った星の Id と、ステージごとに 1 回で取ったコインの最高数。
    public sealed class Progress
    {
        public static readonly Progress Empty = new Progress(Array.Empty<string>(), new Dictionary<string, int>());

        public Progress(IEnumerable<string> stars, IReadOnlyDictionary<string, int> bestCoins)
        {
            if (stars == null)
            {
                throw new ArgumentNullException(nameof(stars));
            }

            if (bestCoins == null)
            {
                throw new ArgumentNullException(nameof(bestCoins));
            }

            // 並べ直すのは、同じ進み具合からいつも同じセーブの文が書かれるようにするため。HashSet と Dictionary の並びは足した順に頼れない。
            var sortedStars = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var star in stars)
            {
                sortedStars.Add(Ids.Required(star, nameof(stars)));
            }

            var sortedCoins = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var pair in bestCoins)
            {
                sortedCoins[Ids.Required(pair.Key, nameof(bestCoins))] = SpecGuard.NonNegative(pair.Value, nameof(bestCoins));
            }

            Stars = new ReadOnlyCollection<string>(new List<string>(sortedStars));
            BestCoins = new ReadOnlyDictionary<string, int>(new Dictionary<string, int>(sortedCoins, StringComparer.Ordinal));
            StageIds = new ReadOnlyCollection<string>(new List<string>(sortedCoins.Keys));
        }

        public IReadOnlyList<string> Stars { get; }

        public IReadOnlyDictionary<string, int> BestCoins { get; }

        // BestCoins を書いたステージの Id を、書く順に並べたもの。
        public IReadOnlyList<string> StageIds { get; }

        public int BestCoinsOf(string stageId)
        {
            return stageId != null && BestCoins.TryGetValue(stageId, out var coins) ? coins : 0;
        }
    }
}
