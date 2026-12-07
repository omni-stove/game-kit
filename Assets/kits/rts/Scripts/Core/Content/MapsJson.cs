using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    public static class MapsJson
    {
        public const string MapsItem = "maps";

        public const string RowsItem = "rows";
        public const string LegendItem = "legend";
        public const string SitesItem = "sites";
        public const string StartsItem = "starts";
        public const string LandmarksItem = "landmarks";

        public const string ResourceIdItem = "resourceId";
        public const string AmountItem = "amount";

        public const string FactionIdItem = "factionId";
        public const string BuildingsItem = "buildings";
        public const string UnitsItem = "units";
        public const string BuildingIdItem = "buildingId";
        public const string UnitIdItem = "unitId";

        public const string ReadingItem = "reading";
        public const string AliasesItem = "aliases";

        private const string _kind = "rts maps JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { MapsItem };

        public static IReadOnlyList<string> MapItemNames { get; } = new[]
        {
            RtsJson.IdItem, RtsJson.NameKeyItem, RowsItem, LegendItem, SitesItem, StartsItem, LandmarksItem,
        };

        public static IReadOnlyList<string> SiteItemNames { get; } = new[] { ResourceIdItem, RtsJson.CellItem, AmountItem };

        public static IReadOnlyList<string> StartItemNames { get; } = new[] { FactionIdItem, BuildingsItem, UnitsItem };

        public static IReadOnlyList<string> BuildingPlacementItemNames { get; } = new[] { BuildingIdItem, RtsJson.CellItem };

        public static IReadOnlyList<string> UnitPlacementItemNames { get; } = new[] { UnitIdItem, RtsJson.CellItem };

        public static IReadOnlyList<string> LandmarkItemNames { get; } = new[]
        {
            RtsJson.IdItem, RtsJson.NameKeyItem, RtsJson.CellItem, ReadingItem, AliasesItem,
        };

        public static IReadOnlyList<MapSpec> Defaults { get; } = Array.AsReadOnly(new[] { MapSpec.Default, MapSpec.Frontier });

        // 地形・陣営・資源・ユニット・建物の一覧を受け取り、知らない Id や置けない場所を、このファイルの場所を添えて断る。
        // maps を書かなければ既定のマップを使い、それが一覧と合うかは Content が確かめる。
        public static IReadOnlyList<MapSpec> Parse(
            string text,
            string sourceName,
            Catalog<TerrainSpec> terrain,
            Catalog<FactionSpec> factions,
            Catalog<ResourceSpec> resources,
            Catalog<UnitSpec> units,
            Catalog<BuildingSpec> buildings)
        {
            NotNull(terrain, nameof(terrain));
            NotNull(factions, nameof(factions));
            NotNull(resources, nameof(resources));
            NotNull(units, nameof(units));
            NotNull(buildings, nameof(buildings));

            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var maps = SpecJsonReader.ReadList(fields, MapsItem, MapItemNames, entry =>
                {
                    var map = ReadMap(entry);
                    var problem = MapCheck.Find(map, terrain, factions, resources, units, buildings);
                    if (problem != null)
                    {
                        throw entry.Rejected(entry.ItemPath(problem.Path), problem.Message);
                    }

                    return map;
                });

                if (maps == null)
                {
                    return Defaults;
                }

                if (maps.Count == 0)
                {
                    throw fields.Rejected(fields.ItemPath(MapsItem), "maps must list at least one map");
                }

                var ids = new HashSet<string>(StringComparer.Ordinal);
                for (var i = 0; i < maps.Count; i++)
                {
                    if (!ids.Add(maps[i].Id))
                    {
                        throw fields.Rejected(fields.ElementPath(MapsItem, i) + "." + RtsJson.IdItem, "id '" + maps[i].Id + "' is used by more than one map");
                    }
                }

                return (IReadOnlyList<MapSpec>)maps.AsReadOnly();
            });
        }

        private static void NotNull(object value, string paramName)
        {
            if (value == null)
            {
                throw new ArgumentNullException(paramName);
            }
        }

        private static MapSpec ReadMap(ServerDataJson.Fields fields)
        {
            // 地形と初期の拠点は既定のマップから借りさせない。借りると、書いた行と既定の拠点の位置が合わずに分かりにくい誤りになるため。
            // 置き場と目印は書かなければ「無し」と読む。
            var id = SpecJsonReader.RequireText(fields, RtsJson.IdItem);
            var nameKey = fields.ReadString(RtsJson.NameKeyItem, null);
            fields.Require(RowsItem);
            fields.Require(LegendItem);
            fields.Require(StartsItem);
            var rows = SpecJsonReader.ReadStrings(fields, RowsItem);
            var legend = ReadLegend(fields);
            var sites = SpecJsonReader.ReadList(fields, SitesItem, SiteItemNames, ReadSite) ?? new List<SiteSpec>();
            var starts = SpecJsonReader.ReadList(fields, StartsItem, StartItemNames, ReadStart);
            var landmarks = SpecJsonReader.ReadList(fields, LandmarksItem, LandmarkItemNames, ReadLandmark) ?? new List<LandmarkSpec>();

            // MapSpec は引数名に項目のパス (rows[3] など) を入れて断るので、知っている項目名だけを引く SpecJsonReader.Build ではなく、引数名をそのまま場所にする。
            try
            {
                return new MapSpec(id, nameKey, rows, legend, sites, starts, landmarks);
            }
            catch (ArgumentException e) when (!string.IsNullOrEmpty(e.ParamName))
            {
                throw fields.Rejected(fields.ItemPath(e.ParamName), e.Message, e);
            }
        }

        // 凡例の鍵はマップの 1 文字なので、項目名の決まった Fields ではなく、生の鍵を 1 つずつ読む。
        private static Dictionary<char, string> ReadLegend(ServerDataJson.Fields fields)
        {
            var node = fields.Find(LegendItem);
            if (node == null)
            {
                return null;
            }

            var item = fields.ItemPath(LegendItem);
            if (node.Kind != JsonNodeKind.Object)
            {
                throw fields.Invalid(item, node, "must be an object from 1 map character to a terrain id, but is " + node.Describe());
            }

            var legend = new Dictionary<char, string>();
            foreach (var member in node.Members)
            {
                var path = item + "." + member.Key;
                if (member.Key.Length != 1)
                {
                    throw fields.Invalid(path, member.Value, "has the key \"" + member.Key + "\", but a legend key must be exactly 1 character");
                }

                legend.Add(member.Key[0], fields.ToText(path, member.Value));
            }

            return legend;
        }

        private static SiteSpec ReadSite(ServerDataJson.Fields fields)
        {
            return new SiteSpec(
                SpecJsonReader.RequireText(fields, ResourceIdItem),
                RtsJson.ReadCell(fields, RtsJson.CellItem),
                fields.ReadInt(AmountItem, SiteSpec.DefaultAmount));
        }

        private static StartSpec ReadStart(ServerDataJson.Fields fields)
        {
            var factionId = SpecJsonReader.RequireText(fields, FactionIdItem);
            var buildings = SpecJsonReader.ReadList(fields, BuildingsItem, BuildingPlacementItemNames, entry => ReadPlacement(entry, BuildingIdItem));
            var units = SpecJsonReader.ReadList(fields, UnitsItem, UnitPlacementItemNames, entry => ReadPlacement(entry, UnitIdItem));
            return new StartSpec(factionId, buildings, units);
        }

        private static PlacementSpec ReadPlacement(ServerDataJson.Fields fields, string typeItem)
        {
            var typeId = SpecJsonReader.RequireText(fields, typeItem);
            var cell = RtsJson.ReadCell(fields, RtsJson.CellItem);

            // PlacementSpec は引数名 typeId で断るが、JSON では buildingId か unitId と書くので、その項目の場所で知らせる。
            try
            {
                return new PlacementSpec(typeId, cell);
            }
            catch (ArgumentException e)
            {
                throw fields.Rejected(fields.ItemPath(typeItem), e.Message, e);
            }
        }

        private static LandmarkSpec ReadLandmark(ServerDataJson.Fields fields)
        {
            return new LandmarkSpec(
                SpecJsonReader.RequireText(fields, RtsJson.IdItem),
                RtsJson.ReadCell(fields, RtsJson.CellItem),
                SpecJsonReader.RequireText(fields, ReadingItem),
                SpecJsonReader.ReadStrings(fields, AliasesItem),
                fields.ReadString(RtsJson.NameKeyItem, null));
        }
    }
}
