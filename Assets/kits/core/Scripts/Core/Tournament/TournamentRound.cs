using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace GameKit.Core
{
    // 勝ち抜き戦の 1 回。相手・味方・ステージ・報酬を id だけで持ち、一覧と照らすのは読み込み (TournamentJson) と Tournament.Check に任せる。
    public sealed class TournamentRound
    {
        private static readonly IReadOnlyList<string> _none = new ReadOnlyCollection<string>(new List<string>());

        // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
        public TournamentRound(IEnumerable<string> opponentIds, IEnumerable<string> allyIds, string stageId, string rewardItemId = null)
        {
            if (opponentIds == null)
            {
                throw new ArgumentNullException(nameof(opponentIds));
            }

            OpponentIds = IdsOf(opponentIds, nameof(opponentIds));

            // 相手の居ない回は戦わずに勝ったことになり、報酬だけを配ってしまうので断る。
            if (OpponentIds.Count == 0)
            {
                throw new ArgumentException("a round needs at least one opponent", nameof(opponentIds));
            }

            AllyIds = allyIds == null ? _none : IdsOf(allyIds, nameof(allyIds));

            StageId = SpecGuard.ReferenceId(stageId);
            if (StageId.Length == 0)
            {
                throw new ArgumentException("stageId must not be empty", nameof(stageId));
            }

            RewardItemId = SpecGuard.ReferenceId(rewardItemId);
        }

        // 同じ id を重ねて書けば、同じ種類の相手と同時に戦う。
        public IReadOnlyList<string> OpponentIds { get; }

        // 味方の居ない回は空。
        public IReadOnlyList<string> AllyIds { get; }

        public string StageId { get; }

        // 報酬の無い回は空。
        public string RewardItemId { get; }

        public bool HasReward => RewardItemId.Length > 0;

        private static IReadOnlyList<string> IdsOf(IEnumerable<string> ids, string paramName)
        {
            var list = new List<string>();
            foreach (var id in ids)
            {
                var trimmed = SpecGuard.ReferenceId(id);
                if (trimmed.Length == 0)
                {
                    throw new ArgumentException(paramName + "[" + list.Count + "] must not be empty", paramName);
                }

                list.Add(trimmed);
            }

            return list.Count == 0 ? _none : new ReadOnlyCollection<string>(list);
        }
    }
}
