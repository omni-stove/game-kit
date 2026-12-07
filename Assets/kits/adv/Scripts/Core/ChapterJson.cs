using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    public static class ChapterJson
    {
        public const string ChaptersItem = "chapters";

        public const string IdItem = SpecJsonReader.IdItem;
        public const string NameKeyItem = "nameKey";
        public const string StagesItem = "stages";

        public const string TypeItem = "type";

        // 根から段階のオブジェクトまで 5 段になり、段階の種類が中身をさらに入れ子にしても読めるよう余裕を持たせる。
        public const int MaxDepth = 16;

        private const string _kind = "adv chapters JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { ChaptersItem };

        public static IReadOnlyList<string> ChapterItemNames { get; } = new[] { IdItem, NameKeyItem, StagesItem };

        public static IReadOnlyList<string> StageItemNames { get; } = new[] { IdItem, TypeItem };

        // 段階が指す先は catalog で確かめるので、人物・場所・証拠品・スクリプトを先に読んでから渡す。
        public static IReadOnlyList<ChapterSpec> Parse(string text, string sourceName, CaseCatalog catalog, StoryTypeSet<IStageType> stageTypes = null)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            var types = stageTypes ?? StageTypeSets.Default;
            return SpecJsonReader.Read(text, sourceName, _kind, MaxDepth, ItemNames, fields =>
            {
                var chapters = SpecJsonReader.ReadUniqueList(
                    fields, ChaptersItem, ChapterItemNames, entry => ReadChapter(entry, types, catalog), c => c.Id, "chapter", MissingList.Required);
                if (chapters.Count == 0)
                {
                    throw fields.Rejected(ChaptersItem, "there must be at least one chapter");
                }

                return chapters;
            });
        }

        private static ChapterSpec ReadChapter(ServerDataJson.Fields entry, StoryTypeSet<IStageType> types, CaseCatalog catalog)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var nameKey = SpecJsonReader.RequireText(entry, NameKeyItem);
            entry.Require(StagesItem);
            var nodes = entry.Array(StagesItem);
            var anyItem = AllItemNames(types);
            var stages = new List<StageSpec>(nodes.Count);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < nodes.Count; i++)
            {
                var stage = ReadStage(entry, nodes[i], i, anyItem, types, catalog);
                if (!ids.Add(stage.Id))
                {
                    throw entry.Rejected(entry.ElementPath(StagesItem, i) + "." + IdItem, "id '" + stage.Id + "' is used by more than one stage of the chapter");
                }

                stages.Add(stage);
            }

            return new ChapterSpec(id, nameKey, stages);
        }

        private static StageSpec ReadStage(
            ServerDataJson.Fields chapter, JsonNode node, int index, List<string> anyItem, StoryTypeSet<IStageType> types, CaseCatalog catalog)
        {
            // 種類によって書ける項目が違うので、まずどの種類の項目も通して type だけを読み、その種類の項目で読み直す。
            var head = chapter.Element(node, StagesItem, index, anyItem);
            var typeId = head.ToName(head.ItemPath(TypeItem), head.Require(TypeItem), types.Ids);
            var type = types.Find(typeId);

            var known = new List<string>(StageItemNames);
            known.AddRange(type.ItemNames);
            var fields = chapter.Element(node, StagesItem, index, known);
            var id = SpecJsonReader.RequireText(fields, IdItem);
            var data = SpecJsonReader.Build(fields, known, () => type.Read(fields));
            var stage = SpecJsonReader.Build(fields, known, () => new StageSpec(id, typeId, data));
            return SpecJsonReader.Build(fields, known, () =>
            {
                type.Check(new StageCheck(stage, catalog));
                return stage;
            });
        }

        private static List<string> AllItemNames(StoryTypeSet<IStageType> types)
        {
            var names = new List<string>(StageItemNames);
            foreach (var id in types.Ids)
            {
                foreach (var name in types.Find(id).ItemNames)
                {
                    if (!names.Contains(name))
                    {
                        names.Add(name);
                    }
                }
            }

            return names;
        }
    }
}
