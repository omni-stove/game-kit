using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    // 引数名を JSON の項目名と同じにするのは、ChapterJson が断った引数名からどの項目の誤りかを示すため。
    public sealed class InvestigationStage
    {
        public InvestigationStage(
            IReadOnlyList<InvestigationPlace> places,
            IReadOnlyList<string> requiredEvidence = null,
            IReadOnlyList<StoryFlagCondition> requiredFlags = null,
            IReadOnlyList<EvidenceRevision> evidenceRevisions = null,
            string flagPrefix = null)
        {
            if (places == null)
            {
                throw new ArgumentNullException(nameof(places));
            }

            // 始めにいる場所が無いと調査を始められない。
            if (places.Count == 0)
            {
                throw new ArgumentException("places must have at least one place", nameof(places));
            }

            Places = InvestigationLists.Unique(places, p => p.PlaceId, nameof(places));
            RequiredEvidence = InvestigationLists.UniqueIds(requiredEvidence, nameof(requiredEvidence));
            RequiredFlags = InvestigationLists.Copy(requiredFlags, nameof(requiredFlags));
            EvidenceRevisions = InvestigationLists.Copy(evidenceRevisions, nameof(evidenceRevisions));
            FlagPrefix = SpecGuard.ReferenceId(flagPrefix);
        }

        // 最初の場所から調べ始める。
        public IReadOnlyList<InvestigationPlace> Places { get; }

        // 調査を終えるのに持っていなければならない証拠品
        public IReadOnlyList<string> RequiredEvidence { get; }

        // 調査を終えるのに満たさなければならないフラグの条件
        public IReadOnlyList<StoryFlagCondition> RequiredFlags { get; }

        // 同じ証拠品に条件を満たすものが複数あれば、後に書いたものを使う。
        public IReadOnlyList<EvidenceRevision> EvidenceRevisions { get; }

        // 調べた回数と聞いた回数を覚えるフラグのキーの頭。空なら章の Id と段階の Id をつないだものを使う。
        // 段階ごとに頭を分けるのは、同じ場所を別の章でまた調べるときに初回のスクリプトから流すため。
        public string FlagPrefix { get; }

        public InvestigationPlace FindPlace(string placeId)
        {
            return SpecLists.FindById(Places, p => p.PlaceId, placeId);
        }

        // 無ければ -1
        public int IndexOfPlace(string placeId)
        {
            if (placeId == null)
            {
                return -1;
            }

            for (var i = 0; i < Places.Count; i++)
            {
                if (string.Equals(Places[i].PlaceId, placeId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        public string FlagPrefixFor(string chapterId, StageSpec stage)
        {
            if (stage == null)
            {
                throw new ArgumentNullException(nameof(stage));
            }

            // 段階の Id は章の中でしか重ならないので、章の Id も頭に含める。
            return FlagPrefix.Length > 0 ? FlagPrefix : SpecLists.Id(chapterId, nameof(chapterId)) + "." + stage.Id;
        }

        // 回数をフラグに置くのは、保存にそのまま載り、スクリプトや条件からも「もう調べたか」を見られるようにするため。
        public static string ExaminedFlag(string prefix, string placeId, string spotId)
        {
            return SpecLists.Id(prefix, nameof(prefix)) + ".examined." + SpecLists.Id(placeId, nameof(placeId)) + "." + SpecLists.Id(spotId, nameof(spotId));
        }

        public static string HeardFlag(string prefix, string characterId, string topicId)
        {
            return SpecLists.Id(prefix, nameof(prefix)) + ".heard." + SpecLists.Id(characterId, nameof(characterId)) + "." + SpecLists.Id(topicId, nameof(topicId));
        }
    }
}
