using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public static class ConsentJson
    {
        public const string ResourcePath = "Tuning/consent";

        public const string DocumentsItem = "documents";

        public const string IdItem = "id";
        public const string VersionItem = "version";
        public const string TitleKeyItem = "titleKey";
        public const string BodyKeyItem = "bodyKey";
        public const string RequiredItem = "required";

        private const string _kind = "consent JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { DocumentsItem };

        public static IReadOnlyList<string> DocumentItemNames { get; } = new[] { IdItem, VersionItem, TitleKeyItem, BodyKeyItem, RequiredItem };

        public static ConsentSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var documents = SpecJsonReader.ReadList(fields, DocumentsItem, DocumentItemNames, ReadDocument);
                if (documents == null)
                {
                    return ConsentSpec.Empty;
                }

                var ids = new HashSet<string>(StringComparer.Ordinal);
                for (var i = 0; i < documents.Count; i++)
                {
                    if (!ids.Add(documents[i].Id))
                    {
                        var item = fields.ElementPath(DocumentsItem, i) + "." + IdItem;
                        throw fields.Rejected(item, $"id '{documents[i].Id}' is used by more than one consent document");
                    }
                }

                return new ConsentSpec(documents);
            });
        }

        private static ConsentDocument ReadDocument(ServerDataJson.Fields fields)
        {
            var id = SpecJsonReader.RequireText(fields, IdItem);

            // 版を書き忘れて 1 と読むと、版を上げたつもりの文書で同意し直しを求めないので、ここは必ず書かせる。
            var version = fields.ToInt(fields.ItemPath(VersionItem), fields.Require(VersionItem));
            var titleKey = SpecJsonReader.RequireText(fields, TitleKeyItem);
            var bodyKey = SpecJsonReader.RequireText(fields, BodyKeyItem);
            var required = fields.ReadBool(RequiredItem, ConsentDocument.DefaultRequired);
            return new ConsentDocument(id, version, titleKey, bodyKey, required);
        }
    }
}
