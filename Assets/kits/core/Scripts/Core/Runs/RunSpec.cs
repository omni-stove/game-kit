using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class RunSpec
    {
        public static IReadOnlyList<RunUnlock> DefaultUnlocks { get; } = Array.AsReadOnly(Array.Empty<RunUnlock>());

        public static RunSpec Default { get; } = new RunSpec();

        public RunSpec(RunMapSpec map = null, RunRewardSpec rewards = null, IReadOnlyList<RunUnlock> unlocks = null)
        {
            Map = map ?? RunMapSpec.Default;
            Rewards = rewards ?? RunRewardSpec.Default;
            Unlocks = unlocks == null ? DefaultUnlocks : Array.AsReadOnly(SpecLists.UniqueById(unlocks, u => u.Id, nameof(unlocks)));

            var problem = FindUnlockPrerequisiteProblem(Unlocks);
            if (problem != null)
            {
                throw problem.ToException(nameof(unlocks));
            }

            var ids = UnlockIds(Unlocks);
            problem = FindKindUnlockProblem(Map.Kinds, ids);
            if (problem != null)
            {
                throw problem.ToException(nameof(map) + "." + RunJson.KindsItem, nameof(map));
            }

            problem = FindCandidateUnlockProblem(Rewards.Candidates, ids);
            if (problem != null)
            {
                throw problem.ToException(nameof(rewards) + "." + RunJson.CandidatesItem, nameof(rewards));
            }
        }

        public RunMapSpec Map { get; }

        public RunRewardSpec Rewards { get; }

        public IReadOnlyList<RunUnlock> Unlocks { get; }

        public RunUnlock FindUnlock(string id)
        {
            return SpecLists.FindById(Unlocks, u => u.Id, id);
        }

        internal static HashSet<string> UnlockIds(IReadOnlyList<RunUnlock> unlocks)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var unlock in unlocks)
            {
                ids.Add(unlock.Id);
            }

            return ids;
        }

        internal static RunReferenceProblem FindUnlockPrerequisiteProblem(IReadOnlyList<RunUnlock> unlocks)
        {
            return RunReferenceProblem.FindPrerequisite(unlocks, u => u.Id, u => u.Requires, RunJson.RequiresItem, "unlock");
        }

        internal static RunReferenceProblem FindKindUnlockProblem(IReadOnlyList<RunRoomKind> kinds, HashSet<string> unlockIds)
        {
            return RunReferenceProblem.FindUnknown(kinds, k => k.Id, k => k.Unlock, unlockIds, RunJson.UnlockItem, "unlock");
        }

        internal static RunReferenceProblem FindCandidateUnlockProblem(IReadOnlyList<RunRewardCandidate> candidates, HashSet<string> unlockIds)
        {
            return RunReferenceProblem.FindUnknown(candidates, c => c.Id, c => c.Unlock, unlockIds, RunJson.UnlockItem, "unlock");
        }
    }
}
