using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    // 調べて分かったことで証拠品の名前や説明を書き換える。条件をすべて満たすあいだだけ evidence.json の内容の代わりに使う。
    public sealed class EvidenceRevision
    {
        public EvidenceRevision(string evidenceId, string nameKey = null, string descriptionKey = null, IReadOnlyList<StoryFlagCondition> conditions = null)
        {
            EvidenceId = SpecLists.Id(evidenceId, nameof(evidenceId));
            NameKey = SpecGuard.NameKey(nameKey);
            DescriptionKey = SpecGuard.NameKey(descriptionKey);
            if (NameKey.Length == 0 && DescriptionKey.Length == 0)
            {
                throw new ArgumentException("the revision of evidence '" + EvidenceId + "' changes neither the name nor the description", nameof(descriptionKey));
            }

            Conditions = InvestigationLists.Copy(conditions, nameof(conditions));
        }

        public string EvidenceId { get; }

        // 空なら名前は変えない。
        public string NameKey { get; }

        // 空なら説明は変えない。
        public string DescriptionKey { get; }

        public IReadOnlyList<StoryFlagCondition> Conditions { get; }
    }
}
