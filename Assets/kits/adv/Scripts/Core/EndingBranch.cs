using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    public sealed class EndingBranch
    {
        public EndingBranch(string id, string scriptId, IReadOnlyList<StoryFlagCondition> conditions = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            ScriptId = SpecLists.Id(scriptId, nameof(scriptId));
            if (conditions == null)
            {
                Conditions = Array.Empty<StoryFlagCondition>();
                return;
            }

            var copy = new StoryFlagCondition[conditions.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = conditions[i] ?? throw new ArgumentException("conditions must not contain null", nameof(conditions));
            }

            Conditions = Array.AsReadOnly(copy);
        }

        public string Id { get; }

        public string ScriptId { get; }

        // 空ならいつも選ぶ。すべてを満たすときだけ選ぶ。
        public IReadOnlyList<StoryFlagCondition> Conditions { get; }
    }
}
