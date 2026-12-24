using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public static class RunRewardPick
    {
        // drawIndex はその周回で何度目に引くか。同じ種と回数からは同じ候補が出る。
        public static IReadOnlyList<string> Offer(RunRewardSpec spec, int seed, int drawIndex, Func<string, int> countOf, RunUnlockSet unlocked)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            return Offer(spec, spec.OfferCount, seed, drawIndex, countOf, unlocked);
        }

        public static IReadOnlyList<string> Offer(RunRewardSpec spec, int offerCount, int seed, int drawIndex, Func<string, int> countOf, RunUnlockSet unlocked)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (countOf == null)
            {
                throw new ArgumentNullException(nameof(countOf));
            }

            if (unlocked == null)
            {
                throw new ArgumentNullException(nameof(unlocked));
            }

            SpecGuard.AtLeast(offerCount, 1, nameof(offerCount));
            SpecGuard.NonNegative(drawIndex, nameof(drawIndex));

            var open = new List<RunRewardCandidate>();
            foreach (var candidate in spec.Candidates)
            {
                if (CanOffer(candidate, countOf, unlocked))
                {
                    open.Add(candidate);
                }
            }

            var picked = new List<string>();
            for (var pick = 0; pick < offerCount && open.Count > 0; pick++)
            {
                var total = 0.0;
                foreach (var candidate in open)
                {
                    total += candidate.Weight;
                }

                var point = HashRandom.Sample(seed, drawIndex, pick, RunRandom.RewardStream) * total;
                var index = WeightedPick.Index(open, c => c.Weight, point);
                picked.Add(open[index].Id);
                open.RemoveAt(index);
            }

            return picked.AsReadOnly();
        }

        public static bool CanOffer(RunRewardCandidate candidate, Func<string, int> countOf, RunUnlockSet unlocked)
        {
            if (candidate == null)
            {
                throw new ArgumentNullException(nameof(candidate));
            }

            if (countOf == null)
            {
                throw new ArgumentNullException(nameof(countOf));
            }

            if (candidate.Weight <= 0.0 || countOf(candidate.Id) >= candidate.MaxCount)
            {
                return false;
            }

            if (candidate.Unlock.Length > 0 && (unlocked == null || !unlocked.Contains(candidate.Unlock)))
            {
                return false;
            }

            foreach (var required in candidate.Requires)
            {
                if (countOf(required) <= 0)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
