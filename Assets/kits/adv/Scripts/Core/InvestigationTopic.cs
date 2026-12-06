using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    public sealed class InvestigationTopic
    {
        public InvestigationTopic(
            string id, string nameKey, string scriptId, string againScriptId = null, IReadOnlyList<StoryFlagCondition> conditions = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            NameKey = SpecLists.Id(nameKey, nameof(nameKey));
            ScriptId = SpecLists.Id(scriptId, nameof(scriptId));
            AgainScriptId = SpecGuard.ReferenceId(againScriptId);
            Conditions = InvestigationLists.Copy(conditions, nameof(conditions));
        }

        public string Id { get; }

        // 話題の一覧に出す名前のキー
        public string NameKey { get; }

        // 初めて聞いたときに流すスクリプト
        public string ScriptId { get; }

        // 2 回目からのスクリプト。空なら初回と同じものを流す。
        public string AgainScriptId { get; }

        // すべて満たすあいだだけ話題に出る。
        public IReadOnlyList<StoryFlagCondition> Conditions { get; }

        public string ScriptFor(int timesHeard)
        {
            return timesHeard > 0 && AgainScriptId.Length > 0 ? AgainScriptId : ScriptId;
        }
    }
}
