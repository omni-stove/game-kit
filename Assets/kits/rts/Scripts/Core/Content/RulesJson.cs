using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    public static class RulesJson
    {
        public const string TicksPerSecondItem = "ticksPerSecond";
        public const string MaxCatchUpTicksItem = "maxCatchUpTicks";
        public const string StartingStockItem = "startingStock";
        public const string DefeatItem = "defeat";

        public const string KindItem = "kind";
        public const string IdsItem = "ids";

        private const string _kind = "rts rules JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { TicksPerSecondItem, MaxCatchUpTicksItem, StartingStockItem, DefeatItem };

        public static IReadOnlyList<string> DefeatItemNames { get; } = new[] { KindItem, IdsItem };

        // 資源・ユニット・建物の一覧と負けの条件の種類を受け取り、知らない Id をこのファイルの場所を添えて断る。
        public static RulesSpec Parse(
            string text,
            string sourceName,
            Catalog<ResourceSpec> resources,
            Catalog<UnitSpec> units,
            Catalog<BuildingSpec> buildings,
            DefeatKinds defeatKinds)
        {
            if (resources == null)
            {
                throw new ArgumentNullException(nameof(resources));
            }

            if (units == null)
            {
                throw new ArgumentNullException(nameof(units));
            }

            if (buildings == null)
            {
                throw new ArgumentNullException(nameof(buildings));
            }

            if (defeatKinds == null)
            {
                throw new ArgumentNullException(nameof(defeatKinds));
            }

            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var ticksPerSecond = fields.ReadInt(TicksPerSecondItem, RulesSpec.DefaultTicksPerSecond);
                var maxCatchUp = fields.ReadInt(MaxCatchUpTicksItem, RulesSpec.DefaultMaxCatchUpTicks);
                var stock = ReadStock(fields, resources);
                var defeat = ReadDefeat(fields, units, buildings, defeatKinds);
                return SpecJsonReader.Build(fields, ItemNames, () => new RulesSpec(ticksPerSecond, maxCatchUp, stock, defeat));
            });
        }

        // 鍵が資源の Id なので、項目名の決まった Fields ではなく、生の鍵を 1 つずつ読む。
        private static Dictionary<string, int> ReadStock(ServerDataJson.Fields fields, Catalog<ResourceSpec> resources)
        {
            var node = fields.Find(StartingStockItem);
            if (node == null)
            {
                return null;
            }

            var item = fields.ItemPath(StartingStockItem);
            if (node.Kind != JsonNodeKind.Object)
            {
                throw fields.Invalid(item, node, "must be an object from a resource id to a whole number, but is " + node.Describe());
            }

            var stock = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var member in node.Members)
            {
                var path = item + "." + member.Key;
                if (!resources.Contains(member.Key))
                {
                    throw fields.Invalid(
                        path, member.Value, "names the resource '" + member.Key + "', which is not in the resources (known: "
                        + string.Join(", ", RtsJson.IdsOf(resources)) + ")");
                }

                var amount = fields.ToInt(path, member.Value);
                if (amount < 0)
                {
                    throw fields.Invalid(path, member.Value, "must not be negative");
                }

                stock.Add(member.Key, amount);
            }

            return stock;
        }

        private static List<DefeatSpec> ReadDefeat(
            ServerDataJson.Fields fields, Catalog<UnitSpec> units, Catalog<BuildingSpec> buildings, DefeatKinds defeatKinds)
        {
            return SpecJsonReader.ReadList(fields, DefeatItem, DefeatItemNames, entry =>
            {
                var kindPath = entry.ItemPath(KindItem);
                var kind = SpecJsonReader.RequireText(entry, KindItem).Trim();
                if (!defeatKinds.Contains(kind))
                {
                    throw entry.Rejected(kindPath, "'" + kind + "' is not a registered defeat kind (known: " + string.Join(", ", defeatKinds.Ids) + ")");
                }

                var ids = SpecJsonReader.ReadStrings(entry, IdsItem) ?? new List<string>();
                for (var i = 0; i < ids.Count; i++)
                {
                    ids[i] = ids[i].Trim();
                    if (!units.Contains(ids[i]) && !buildings.Contains(ids[i]))
                    {
                        throw entry.Rejected(entry.ElementPath(IdsItem, i), "'" + ids[i] + "' is in neither the units nor the buildings");
                    }
                }

                var spec = new DefeatSpec(kind, ids);

                // 種類ごとの ids の決まり (要る・要らない) は種類が知っているので、ここで一度作らせて、断られたらこの要素の場所で知らせる。
                try
                {
                    defeatKinds.Create(spec);
                }
                catch (ArgumentException e)
                {
                    throw entry.Rejected(entry.Path, e.Message, e);
                }

                return spec;
            });
        }
    }
}
