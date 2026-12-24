using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class RunRewardSpec
    {
        public const int DefaultOfferCount = 3;

        // 報酬はゲームの強化で決まり、キットに既定の強化は無いので、空を既定にする。
        public static IReadOnlyList<RunRewardCandidate> DefaultCandidates { get; } = Array.AsReadOnly(Array.Empty<RunRewardCandidate>());

        public static IReadOnlyList<string> DefaultRarities { get; } = Array.AsReadOnly(Array.Empty<string>());

        public static RunRewardSpec Default { get; } = new RunRewardSpec();

        public RunRewardSpec(IReadOnlyList<RunRewardCandidate> candidates = null, IReadOnlyList<string> rarities = null, int offerCount = DefaultOfferCount)
        {
            OfferCount = SpecGuard.AtLeast(offerCount, 1, nameof(offerCount));
            Rarities = rarities == null ? DefaultRarities : SpecLists.UniqueIds(rarities, nameof(rarities));
            Candidates = candidates == null ? DefaultCandidates : Array.AsReadOnly(SpecLists.UniqueById(candidates, c => c.Id, nameof(candidates)));

            var problem = FindRarityProblem(Candidates, Rarities) ?? FindPrerequisiteProblem(Candidates);
            if (problem != null)
            {
                throw problem.ToException(nameof(candidates));
            }
        }

        // 一度に見せる候補の数。
        public int OfferCount { get; }

        // 候補の珍しさに書いてよい Id。
        public IReadOnlyList<string> Rarities { get; }

        public IReadOnlyList<RunRewardCandidate> Candidates { get; }

        public RunRewardCandidate Find(string id)
        {
            return SpecLists.FindById(Candidates, c => c.Id, id);
        }

        internal static RunReferenceProblem FindRarityProblem(IReadOnlyList<RunRewardCandidate> candidates, IReadOnlyList<string> rarities)
        {
            return RunReferenceProblem.FindUnknown(
                candidates, c => c.Id, c => c.Rarity, new HashSet<string>(rarities, StringComparer.Ordinal), RunJson.RarityItem, "rarity");
        }

        internal static RunReferenceProblem FindPrerequisiteProblem(IReadOnlyList<RunRewardCandidate> candidates)
        {
            return RunReferenceProblem.FindPrerequisite(candidates, c => c.Id, c => c.Requires, RunJson.RequiresItem, "reward");
        }
    }
}
