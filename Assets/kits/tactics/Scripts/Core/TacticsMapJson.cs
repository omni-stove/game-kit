using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Tactics.Core
{
    public static class TacticsMapJson
    {
        public const string RowsItem = "rows";
        public const string LegendItem = "legend";
        public const string UnitsItem = "units";

        public const string UnitIdItem = "unitId";
        public const string TeamItem = "team";
        public const string CellItem = "cell";

        private const string _kind = "tactics map JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { RowsItem, LegendItem, UnitsItem };

        public static IReadOnlyList<string> UnitItemNames { get; } = new[] { UnitIdItem, TeamItem, CellItem };

        // 書かなかった項目は既定の地図のものを使う。空の units は「誰も置かない」と読み、両陣営がそろわないと TacticsContent が断る。
        public static TacticsMapSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var rows = SpecJsonReader.ReadStrings(fields, RowsItem);
                var legend = ReadLegend(fields);
                var units = SpecJsonReader.ReadList(fields, UnitsItem, UnitItemNames, ReadPlacement);
                return Build(fields, () => new TacticsMapSpec(rows, legend, units));
            });
        }

        // 凡例の鍵は地図の 1 文字なので、項目名の決まった Fields ではなく、生の鍵を 1 つずつ読む。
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

        private static TacticsPlacement ReadPlacement(ServerDataJson.Fields fields)
        {
            var unitId = SpecJsonReader.RequireText(fields, UnitIdItem);
            var team = fields.ToEnum<TacticsTeam>(fields.ItemPath(TeamItem), fields.Require(TeamItem));
            var cell = ToCell(fields, fields.ItemPath(CellItem), fields.Require(CellItem));
            return new TacticsPlacement(unitId, team, cell);
        }

        // { "x": .., "y": .. } でなく [x, y] で書かせるのは、配置を 1 行に並べて rows と見比べやすくするため。
        private static TacticsCell ToCell(ServerDataJson.Fields fields, string item, JsonNode node)
        {
            if (node.Kind != JsonNodeKind.Array || node.Elements.Count != 2)
            {
                throw fields.Invalid(item, node, "must be an array of 2 whole numbers (x, y), but is " + node.Describe());
            }

            return new TacticsCell(fields.ToInt(item + "[0]", node.Elements[0]), fields.ToInt(item + "[1]", node.Elements[1]));
        }

        // TacticsMapSpec は行・凡例・配置の 1 つを断るとき、引数名に項目のパス (rows[3] など) を入れる。
        // SpecJsonReader.Build は知っている項目名しか引数名から引かないので、パスの形の引数名はここでそのまま項目にする。
        private static TacticsMapSpec Build(ServerDataJson.Fields fields, Func<TacticsMapSpec> build)
        {
            try
            {
                return build();
            }
            catch (ArgumentException e) when (IsItemPath(e.ParamName))
            {
                throw fields.Rejected(fields.ItemPath(e.ParamName), e.Message, e);
            }
            catch (ArgumentException e)
            {
                throw SpecJsonReader.Rejected(fields, ItemNames, e);
            }
        }

        private static bool IsItemPath(string paramName)
        {
            return paramName != null
                && (paramName.StartsWith(RowsItem + "[", StringComparison.Ordinal)
                    || paramName.StartsWith(UnitsItem + "[", StringComparison.Ordinal)
                    || paramName.StartsWith(LegendItem + ".", StringComparison.Ordinal));
        }
    }
}
