using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    public sealed class ChapterSpec
    {
        public ChapterSpec(string id, string nameKey, IReadOnlyList<StageSpec> stages)
        {
            Id = SpecLists.Id(id, nameof(id));
            NameKey = SpecLists.Id(nameKey, nameof(nameKey));
            if (stages == null)
            {
                throw new ArgumentNullException(nameof(stages));
            }

            // 段階の無い章は始めた途端に終わり、作り手の書き忘れに気づけない。
            if (stages.Count == 0)
            {
                throw new ArgumentException("chapter '" + Id + "' must have at least one stage", nameof(stages));
            }

            Stages = Array.AsReadOnly(SpecLists.UniqueById(stages, s => s.Id, nameof(stages)));
        }

        public string Id { get; }

        public string NameKey { get; }

        public IReadOnlyList<StageSpec> Stages { get; }

        // 無ければ -1
        public int IndexOf(string stageId)
        {
            if (stageId == null)
            {
                return -1;
            }

            for (var i = 0; i < Stages.Count; i++)
            {
                if (string.Equals(Stages[i].Id, stageId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
