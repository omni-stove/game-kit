using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Tactics.Core
{
    public static class TacticsTerrainJson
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

        // terrain を書かなければ既定の地形を使う。空の配列は「地形無し」と読み、地図が使う地形が無いと TacticsContent が断る。
        public static TacticsTerrainCatalog Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var kinds = SpecJsonReader.ReadList(fields, TerrainItem, TerrainItemNames, ReadKind);
                if (kinds == null)
                {
                    return TacticsTerrainCatalog.Default;
                }

                var ids = new HashSet<string>(StringComparer.Ordinal);
                for (var i = 0; i < kinds.Count; i++)
                {
                    if (!ids.Add(kinds[i].Id))
                    {
                        throw fields.Rejected(fields.ElementPath(TerrainItem, i) + "." + IdItem, "id '" + kinds[i].Id + "' is used by more than one terrain");
                    }
                }

                return new TacticsTerrainCatalog(kinds);
            });
        }

        private static TacticsTerrainSpec ReadKind(ServerDataJson.Fields fields)
        {
            return new TacticsTerrainSpec(
                SpecJsonReader.RequireText(fields, IdItem),
                fields.ReadInt(MoveCostItem, TacticsTerrainSpec.DefaultMoveCost),
                fields.ReadBool(PassableItem, TacticsTerrainSpec.DefaultPassable),
                fields.ReadInt(DefenseItem, TacticsTerrainSpec.DefaultDefense),
                fields.ReadString(VisualIdItem, null));
        }
    }
}
