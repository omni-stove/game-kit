using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    public sealed class StatementSpec
    {
        public StatementSpec(string id, string lineKey, string shakeScriptId, string speakerKey = null, IReadOnlyList<StoryFlagCondition> conditions = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            LineKey = SpecLists.Id(lineKey, nameof(lineKey));
            ShakeScriptId = SpecLists.Id(shakeScriptId, nameof(shakeScriptId));
            SpeakerKey = SpecGuard.NameKey(speakerKey);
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

        public string LineKey { get; }

        // 空なら話し手を出さない。
        public string SpeakerKey { get; }

        // 揺さぶったときに流すスクリプト。スクリプトがフラグを立てると、そのフラグを条件に持つ文が証言に加わる。
        public string ShakeScriptId { get; }

        // 空ならいつも見せる。すべてを満たすときだけ証言に並ぶ。
        public IReadOnlyList<StoryFlagCondition> Conditions { get; }
    }
}
