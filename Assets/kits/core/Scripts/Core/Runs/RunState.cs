using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 1 周の進み。部屋のつながりは種と始まりの解放から作り直せるので持たず、通った部屋・引いた回数・取った報酬の Id と数だけを持つ。
    public sealed class RunState
    {
        private readonly List<int> _path = new List<int>();
        private readonly List<string> _rewardOrder = new List<string>();
        private readonly Dictionary<string, int> _counts = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<string> _offer = new List<string>();

        private RunState(RunSpec spec, int seed, RunUnlockSet unlocked)
        {
            Spec = spec;
            Seed = seed;
            Unlocked = unlocked;
            Map = RunMap.Generate(spec.Map, seed, unlocked);
            _path.Add(Map.Start.Id);
        }

        public RunSpec Spec { get; }

        public int Seed { get; }

        // 周回の始まりに開いていた解放。
        public RunUnlockSet Unlocked { get; }

        public RunMap Map { get; }

        // 始まりの部屋から今の部屋まで、通った部屋の Id。
        public IReadOnlyList<int> Path => Array.AsReadOnly(_path.ToArray());

        public RunRoom Current => Map.Room(_path[_path.Count - 1]);

        public bool IsFinished => Current.Id == Map.End.Id;

        // これまでに報酬の候補を引いた回数。次に引く候補はこの回数で決まる。
        public int OffersDrawn { get; private set; }

        // 今見せていて、まだ取るか見送るかを決めていない候補。無ければ空。
        // 写しを返すのは、取ったり見送ったりした後も、ゲームが受け取った候補の一覧が手元で変わらないようにするため。
        public IReadOnlyList<string> Offer => Array.AsReadOnly(_offer.ToArray());

        // 取った報酬の Id。初めて取った順。
        public IReadOnlyList<string> Rewards => Array.AsReadOnly(_rewardOrder.ToArray());

        public static RunState Start(RunSpec spec, int seed, RunUnlockSet unlocked)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (unlocked == null)
            {
                throw new ArgumentNullException(nameof(unlocked));
            }

            foreach (var id in unlocked.Ids)
            {
                if (spec.FindUnlock(id) == null)
                {
                    throw new ArgumentException("unlocked names the unknown unlock '" + id + "'", nameof(unlocked));
                }
            }

            return new RunState(spec, seed, unlocked);
        }

        public static RunState Start(RunSpec spec, int seed, RunMetaProgress meta)
        {
            if (meta == null)
            {
                throw new ArgumentNullException(nameof(meta));
            }

            return Start(spec, seed, meta.Unlocked);
        }

        public int CountOf(string rewardId)
        {
            return rewardId != null && _counts.TryGetValue(rewardId, out var count) ? count : 0;
        }

        public RunRefusal CheckMove(int roomId)
        {
            if (IsFinished)
            {
                return RunRefusal.Finished;
            }

            return Current.LeadsTo(roomId) ? RunRefusal.None : RunRefusal.NotLinked;
        }

        public RunRefusal MoveTo(int roomId)
        {
            var refusal = CheckMove(roomId);
            if (refusal == RunRefusal.None)
            {
                _path.Add(roomId);
            }

            return refusal;
        }

        // 見送るか取るまでは同じ候補を返し、読み直しや開き直しで引き直せないようにする。
        public IReadOnlyList<string> DrawOffer()
        {
            if (_offer.Count == 0)
            {
                _offer.AddRange(RunRewardPick.Offer(Spec.Rewards, Seed, OffersDrawn, CountOf, Unlocked));
                OffersDrawn++;
            }

            return Offer;
        }

        public void DeclineOffer()
        {
            _offer.Clear();
        }

        public RunRefusal CheckTake(string rewardId)
        {
            if (!_offer.Contains(rewardId))
            {
                return Spec.Rewards.Find(rewardId) == null ? RunRefusal.UnknownReward : RunRefusal.NotOffered;
            }

            return CheckGrant(rewardId);
        }

        public RunRefusal Take(string rewardId)
        {
            var refusal = CheckTake(rewardId);
            if (refusal == RunRefusal.None)
            {
                Add(rewardId);
                _offer.Clear();
            }

            return refusal;
        }

        // 候補を見せずに渡す報酬 (店や出来事) も、上限・前提・解放には従わせる。
        public RunRefusal CheckGrant(string rewardId)
        {
            var candidate = Spec.Rewards.Find(rewardId);
            if (candidate == null)
            {
                return RunRefusal.UnknownReward;
            }

            if (CountOf(candidate.Id) >= candidate.MaxCount)
            {
                return RunRefusal.AtLimit;
            }

            if (candidate.Unlock.Length > 0 && !Unlocked.Contains(candidate.Unlock))
            {
                return RunRefusal.Locked;
            }

            foreach (var required in candidate.Requires)
            {
                if (CountOf(required) <= 0)
                {
                    return RunRefusal.MissingPrerequisite;
                }
            }

            return RunRefusal.None;
        }

        public RunRefusal Grant(string rewardId)
        {
            var refusal = CheckGrant(rewardId);
            if (refusal == RunRefusal.None)
            {
                Add(rewardId);
            }

            return refusal;
        }

        internal static RunState Restore(
            RunSpec spec,
            int seed,
            RunUnlockSet unlocked,
            List<int> path,
            int offersDrawn,
            List<string> offer,
            List<KeyValuePair<string, int>> rewards,
            out string problem)
        {
            foreach (var id in unlocked.Ids)
            {
                if (spec.FindUnlock(id) == null)
                {
                    problem = "the saved run names the unknown unlock '" + id + "'";
                    return null;
                }
            }

            var state = new RunState(spec, seed, unlocked);
            if (path.Count == 0 || path[0] != state.Map.Start.Id)
            {
                problem = "the saved run path does not begin at the start room";
                return null;
            }

            for (var i = 1; i < path.Count; i++)
            {
                if (state.MoveTo(path[i]) != RunRefusal.None)
                {
                    problem = "the saved run path cannot move from room " + path[i - 1] + " to room " + path[i];
                    return null;
                }
            }

            foreach (var reward in rewards)
            {
                var candidate = spec.Rewards.Find(reward.Key);
                if (candidate == null)
                {
                    problem = "the saved run has the unknown reward '" + reward.Key + "'";
                    return null;
                }

                if (state._counts.ContainsKey(candidate.Id))
                {
                    problem = "the saved run has the reward '" + reward.Key + "' twice";
                    return null;
                }

                if (reward.Value < 1 || reward.Value > candidate.MaxCount)
                {
                    problem = "the saved run has " + reward.Value + " of the reward '" + reward.Key + "', outside 1 to " + candidate.MaxCount;
                    return null;
                }

                state._rewardOrder.Add(candidate.Id);
                state._counts.Add(candidate.Id, reward.Value);
            }

            foreach (var id in offer)
            {
                if (spec.Rewards.Find(id) == null)
                {
                    problem = "the saved run offers the unknown reward '" + id + "'";
                    return null;
                }

                if (state._offer.Contains(id))
                {
                    problem = "the saved run offers the reward '" + id + "' twice";
                    return null;
                }

                state._offer.Add(id);
            }

            if (offersDrawn < 0 || (offer.Count > 0 && offersDrawn == 0))
            {
                problem = "the saved run has drawn offers " + offersDrawn + " times, which does not fit its offer";
                return null;
            }

            state.OffersDrawn = offersDrawn;
            problem = null;
            return state;
        }

        private void Add(string rewardId)
        {
            if (_counts.TryGetValue(rewardId, out var count))
            {
                _counts[rewardId] = count + 1;
            }
            else
            {
                _counts.Add(rewardId, 1);
                _rewardOrder.Add(rewardId);
            }
        }
    }
}
