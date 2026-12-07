using System.Collections.Generic;

namespace GameKit.Core
{
    // 1 本ずつの書き方は CutsceneJson と同じで、それを "cutscenes" の配列に並べる。
    public static class CutsceneCatalogJson
    {
        public const string ResourcePath = "Tuning/cutscenes";

        public const string CutscenesItem = "cutscenes";

        private const string _kind = "cutscene catalog JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { CutscenesItem };

        public static CutsceneCatalog Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                // 配列の書き忘れを空の一覧と取り違えないよう、項目は必ず書かせる。
                var cutscenes = SpecJsonReader.ReadUniqueList(
                    fields,
                    CutscenesItem,
                    CutsceneJson.ItemNames,
                    CutsceneJson.ReadFields,
                    c => c.Id,
                    "cutscene",
                    MissingList.Required);
                return SpecJsonReader.Build(fields, ItemNames, () => new CutsceneCatalog(cutscenes));
            });
        }
    }
}
