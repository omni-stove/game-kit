using System.Collections.Generic;

namespace GameKit.Core
{
    // 項目の名前を CodexSpec・CodexEntryDefinition のコンストラクターの引数名にそろえるのは、値の検査を型に任せたまま、
    // 引っかかった項目 (entries[2].category など) を例外の引数名から示せるようにするため。
    public static class CodexJson
    {
        public const string ResourcePath = "Tuning/codex";

        public const string StagesItem = "stages";
        public const string EntriesItem = "entries";

        public const string IdItem = "id";
        public const string CategoryItem = "category";
        public const string NameKeyItem = "nameKey";
        public const string DescriptionKeyItem = "descriptionKey";
        public const string IconIdItem = "iconId";
        public const string CompleteStageItem = "completeStage";

        private const string _kind = "codex JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { StagesItem, EntriesItem };

        public static IReadOnlyList<string> EntryItemNames { get; } = new[]
        {
            IdItem,
            CategoryItem,
            NameKeyItem,
            DescriptionKeyItem,
            IconIdItem,
            CompleteStageItem,
        };

        public static CodexSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var stages = SpecJsonReader.ReadStrings(fields, StagesItem);
                var entries = SpecJsonReader.ReadList(fields, EntriesItem, EntryItemNames, ReadEntry);
                return SpecJsonReader.Build(fields, ItemNames, () => new CodexSpec(entries, stages));
            });
        }

        private static CodexEntryDefinition ReadEntry(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var category = SpecJsonReader.RequireText(entry, CategoryItem);
            var nameKey = entry.ReadString(NameKeyItem, null);
            var descriptionKey = entry.ReadString(DescriptionKeyItem, null);
            var iconId = entry.ReadString(IconIdItem, null);
            var completeStage = entry.ReadString(CompleteStageItem, null);
            return new CodexEntryDefinition(id, category, nameKey, descriptionKey, iconId, completeStage);
        }
    }
}
