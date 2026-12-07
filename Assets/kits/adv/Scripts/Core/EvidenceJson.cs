using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    public static class EvidenceJson
    {
        public const string EvidenceItem = "evidence";

        public const string IdItem = SpecJsonReader.IdItem;
        public const string NameKeyItem = "nameKey";
        public const string DescriptionKeyItem = "descriptionKey";

        private const string _kind = "adv evidence JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { EvidenceItem };

        public static IReadOnlyList<string> EvidenceItemNames { get; } = new[] { IdItem, NameKeyItem, DescriptionKeyItem };

        public static IReadOnlyList<EvidenceSpec> Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
                SpecJsonReader.ReadUniqueList(fields, EvidenceItem, EvidenceItemNames, ReadEvidence, e => e.Id, "piece of evidence", MissingList.Required));
        }

        private static EvidenceSpec ReadEvidence(ServerDataJson.Fields fields)
        {
            var id = SpecJsonReader.RequireText(fields, IdItem);
            var nameKey = SpecJsonReader.RequireText(fields, NameKeyItem);
            var descriptionKey = fields.ReadString(DescriptionKeyItem, null);
            return new EvidenceSpec(id, nameKey, descriptionKey);
        }
    }
}
