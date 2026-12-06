using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class InvestigationSpot
    {
        public InvestigationSpot(
            string id, InvestigationArea area, string scriptId, string againScriptId = null, IReadOnlyList<StoryFlagCondition> conditions = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            Area = area ?? throw new ArgumentNullException(nameof(area));
            ScriptId = SpecLists.Id(scriptId, nameof(scriptId));
            AgainScriptId = SpecGuard.ReferenceId(againScriptId);
            Conditions = InvestigationLists.Copy(conditions, nameof(conditions));
        }

        public string Id { get; }

        public InvestigationArea Area { get; }

        // 初めて調べたときに流すスクリプト
        public string ScriptId { get; }

        // 2 回目からのスクリプト。空なら初回と同じものを流す。
        public string AgainScriptId { get; }

        // すべて満たすあいだだけ調べられる。
        public IReadOnlyList<StoryFlagCondition> Conditions { get; }

        public string ScriptFor(int timesExamined)
        {
            return timesExamined > 0 && AgainScriptId.Length > 0 ? AgainScriptId : ScriptId;
        }
    }
}
