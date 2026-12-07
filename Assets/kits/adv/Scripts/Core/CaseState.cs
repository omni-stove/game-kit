using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    // 保存に書く事件の進み具合。章と段階は番号でなく Id で持ち、作り手が段階を書き足しても前の保存から続けられるようにする。
    public sealed class CaseState
    {
        public CaseState(
            string chapterId,
            string stageId,
            int position = 0,
            IReadOnlyDictionary<string, int> flags = null,
            IReadOnlyList<string> evidenceIds = null)
        {
            ChapterId = SpecGuard.ReferenceId(chapterId);
            StageId = SpecGuard.ReferenceId(stageId);
            Position = SpecGuard.NonNegative(position, nameof(position));
            if (ChapterId.Length == 0)
            {
                if (StageId.Length > 0 || Position != 0)
                {
                    throw new ArgumentException("a finished case has no stage or position", nameof(stageId));
                }
            }
            else if (StageId.Length == 0)
            {
                throw new ArgumentException("stageId must not be empty while a chapter is being played", nameof(stageId));
            }

            Flags = new StoryFlags(flags ?? new Dictionary<string, int>()).ToDictionary();

            var ids = new List<string>();
            if (evidenceIds != null)
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (var evidenceId in evidenceIds)
                {
                    var id = SpecLists.Id(evidenceId, nameof(evidenceIds));
                    if (!seen.Add(id))
                    {
                        throw new ArgumentException("evidenceIds contains the evidence '" + id + "' twice", nameof(evidenceIds));
                    }

                    ids.Add(id);
                }
            }

            EvidenceIds = ids.AsReadOnly();
        }

        // 空なら最後の章まで終えている。
        public string ChapterId { get; }

        public string StageId { get; }

        // 段階の中の位置を、段階の型が決めた意味の 1 つの数で持つ。型ごとに欄を足さず、ゲームが足した段階の型も同じ保存の形に載せるため。
        public int Position { get; }

        // 既定値 (0) のフラグは持たない。
        public IReadOnlyDictionary<string, int> Flags { get; }

        // 手に入れた順
        public IReadOnlyList<string> EvidenceIds { get; }

        public bool IsFinished => ChapterId.Length == 0;

        public static CaseState Finished(IReadOnlyDictionary<string, int> flags = null, IReadOnlyList<string> evidenceIds = null)
        {
            return new CaseState(null, null, 0, flags, evidenceIds);
        }
    }
}
