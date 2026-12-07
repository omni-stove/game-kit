using System.Collections.Generic;
using GameKit.Core;

namespace Tactics.Core
{
    public static class TerrainJson
    {
        public const string TerrainItem = "terrain";

        public const string IdItem = "id";
        public const string MoveCostItem = "moveCost";
        public const string PassableItem = "passable";
        public const string DefenseItem = "defense";
        public const string VisualIdItem = "visualId";

        private const string _kind = "tactics terrain JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { TerrainItem };

        public static IReadOnlyList<string> TerrainItemNames { get; } = new[]
        {
            IdItem, MoveCostItem, PassableItem, DefenseItem, VisualIdItem,
        };

        // terrain を書かなければ既定の地形を使う。空の配列は「地形無し」と読み、地図が使う地形が無いと Content が断る。
        public static TerrainCatalog Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var kinds = SpecJsonReader.ReadUniqueList(
                    fields, TerrainItem, IdItem, TerrainItemNames, ReadKind, kind => kind.Id, "terrain", MissingList.UseDefault);
                return kinds == null ? TerrainCatalog.Default : new TerrainCatalog(kinds);
            });
        }

        private static TerrainSpec ReadKind(ServerDataJson.Fields fields)
        {
            return new TerrainSpec(
                SpecJsonReader.RequireText(fields, IdItem),
                fields.ReadInt(MoveCostItem, TerrainSpec.DefaultMoveCost),
                fields.ReadBool(PassableItem, TerrainSpec.DefaultPassable),
                fields.ReadInt(DefenseItem, TerrainSpec.DefaultDefense),
                fields.ReadString(VisualIdItem, null));
        }
    }
}
