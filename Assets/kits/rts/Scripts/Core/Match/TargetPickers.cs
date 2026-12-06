using System;
using System.Collections.Generic;

namespace Rts.Core
{
    // 狙う相手の選び方を Id で引く登録簿。ゲームは Register で選び方を足し、combat の武器の targetingId に書いて使う。
    public sealed class TargetPickers
    {
        public const string NearestId = "nearest";
        public const string WeakestId = "weakest";
        public const string AttackerId = "attacker";

        private readonly Dictionary<string, ITargetPicker> _pickers = new Dictionary<string, ITargetPicker>(StringComparer.Ordinal);
        private readonly List<string> _ids = new List<string>();

        public IReadOnlyList<string> Ids => _ids;

        // キットが持つ選び方を登録した登録簿。呼ぶたびに新しく作るのは、ゲームが足した選び方を他の試合と分け合わないため。
        public static TargetPickers Standard()
        {
            return new TargetPickers()
                .Register(NearestId, new Nearest())
                .Register(WeakestId, new Weakest())
                .Register(AttackerId, new Attacker());
        }

        public TargetPickers Register(string id, ITargetPicker picker)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("the targeting id must not be empty", nameof(id));
            }

            if (picker == null)
            {
                throw new ArgumentNullException(nameof(picker));
            }

            var trimmed = id.Trim();
            if (!_pickers.TryAdd(trimmed, picker))
            {
                throw new ArgumentException("the targeting '" + trimmed + "' is already registered", nameof(id));
            }

            _ids.Add(trimmed);
            return this;
        }

        public bool Contains(string id)
        {
            return id != null && _pickers.ContainsKey(id);
        }

        public ITargetPicker Find(string id)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (!_pickers.TryGetValue(id, out var picker))
            {
                throw new ArgumentOutOfRangeException(nameof(id), id, "no targeting is registered with this id (known: " + string.Join(", ", _ids) + ")");
            }

            return picker;
        }

        // 近さが同じなら Id の小さいほう。候補の並びが変わっても同じ相手を選ぶため。
        private static bool Closer(TargetCandidate a, TargetCandidate b)
        {
            return a.Gap < b.Gap || (a.Gap == b.Gap && a.EntityId < b.EntityId);
        }

        private static int NearestOf(IReadOnlyList<TargetCandidate> candidates)
        {
            var best = 0;
            for (var i = 1; i < candidates.Count; i++)
            {
                if (Closer(candidates[i], candidates[best]))
                {
                    best = i;
                }
            }

            return best;
        }

        private sealed class Nearest : ITargetPicker
        {
            public int Pick(IReadOnlyList<TargetCandidate> candidates)
            {
                return NearestOf(candidates);
            }
        }

        // 残りの体力が最も少ない相手。倒しきれる相手から減らすため。
        private sealed class Weakest : ITargetPicker
        {
            public int Pick(IReadOnlyList<TargetCandidate> candidates)
            {
                var best = 0;
                for (var i = 1; i < candidates.Count; i++)
                {
                    var candidate = candidates[i];
                    var current = candidates[best];
                    if (candidate.Health < current.Health || (candidate.Health == current.Health && Closer(candidate, current)))
                    {
                        best = i;
                    }
                }

                return best;
            }
        }

        // 最も近ごろ撃ってきた相手。撃ってきた者がいなければ最も近い相手。
        private sealed class Attacker : ITargetPicker
        {
            public int Pick(IReadOnlyList<TargetCandidate> candidates)
            {
                var best = -1;
                for (var i = 0; i < candidates.Count; i++)
                {
                    var candidate = candidates[i];
                    if (candidate.LastHitTick <= 0)
                    {
                        continue;
                    }

                    if (best < 0
                        || candidate.LastHitTick > candidates[best].LastHitTick
                        || (candidate.LastHitTick == candidates[best].LastHitTick && Closer(candidate, candidates[best])))
                    {
                        best = i;
                    }
                }

                return best >= 0 ? best : NearestOf(candidates);
            }
        }
    }
}
