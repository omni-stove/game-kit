using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    public static class FieldJson
    {
        public const string FacingFlagItem = "facingFlag";
        public const string MoveDeadZoneItem = "moveDeadZone";
        public const string RegionsItem = "regions";
        public const string MapsItem = "maps";

        public const string TroopsItem = "troops";
        public const string TroopIdItem = "troopId";
        public const string WeightItem = "weight";
        public const string SafeStepsItem = "safeSteps";
        public const string ChancePerStepItem = "chancePerStep";
        public const string MaxChanceItem = "maxChance";

        public const string RowsItem = "rows";
        public const string LegendItem = "legend";
        public const string NpcsItem = "npcs";
        public const string ThingsItem = "things";
        public const string ChestsItem = "chests";
        public const string EntrancesItem = "entrances";
        public const string ExitsItem = "exits";

        public const string SymbolItem = "symbol";
        public const string PassableItem = "passable";
        public const string RegionIdItem = "regionId";

        public const string XItem = "x";
        public const string YItem = "y";
        public const string FacingItem = "facing";
        public const string ScriptIdItem = "scriptId";
        public const string RouteItem = "route";
        public const string StepSecondsItem = "stepSeconds";
        public const string TriggerItem = "trigger";
        public const string SolidItem = "solid";
        public const string ItemsItem = "items";
        public const string MoneyItem = "money";
        public const string FlagItem = "flag";
        public const string ToMapIdItem = "toMapId";
        public const string ToEntranceIdItem = "toEntranceId";

        private const string _kind = "rpg field JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { FacingFlagItem, MoveDeadZoneItem, RegionsItem, MapsItem };

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> RegionItemNames { get; } = new[]
        {
            ContentJsonParts.IdItem, TroopsItem, SafeStepsItem, ChancePerStepItem, MaxChanceItem,
        };

        public static IReadOnlyList<string> TroopWeightItemNames { get; } = new[] { TroopIdItem, WeightItem };

        public static IReadOnlyList<string> MapItemNames { get; } = new[]
        {
            ContentJsonParts.IdItem, RowsItem, LegendItem, NpcsItem, ThingsItem, ChestsItem, EntrancesItem, ExitsItem,
        };

        public static IReadOnlyList<string> TileItemNames { get; } = new[] { SymbolItem, PassableItem, RegionIdItem, ContentJsonParts.VisualIdItem };

        public static IReadOnlyList<string> NpcItemNames { get; } = new[]
        {
            ContentJsonParts.IdItem, XItem, YItem, FacingItem, ScriptIdItem, RouteItem, StepSecondsItem, ContentJsonParts.NameKeyItem,
            ContentJsonParts.VisualIdItem,
        };

        public static IReadOnlyList<string> ThingItemNames { get; } = new[]
        {
            ContentJsonParts.IdItem, XItem, YItem, ScriptIdItem, TriggerItem, SolidItem, ContentJsonParts.VisualIdItem,
        };

        public static IReadOnlyList<string> ChestItemNames { get; } = new[]
        {
            ContentJsonParts.IdItem, XItem, YItem, ItemsItem, MoneyItem, FlagItem, ContentJsonParts.VisualIdItem,
        };

        public static IReadOnlyList<string> EntranceItemNames { get; } = new[] { ContentJsonParts.IdItem, XItem, YItem, FacingItem };

        public static IReadOnlyList<string> ExitItemNames { get; } = new[] { ContentJsonParts.IdItem, XItem, YItem, ToMapIdItem, ToEntranceIdItem };

        public static FieldSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var facingFlag = fields.ReadString(FacingFlagItem, FieldSpec.DefaultFacingFlag);
                var moveDeadZone = fields.ReadFloat(MoveDeadZoneItem, FieldSpec.DefaultMoveDeadZone);
                var regions = SpecJsonReader.ReadUniqueList(fields, RegionsItem, RegionItemNames, ReadRegion, r => r.Id, "region", MissingList.Empty);
                var maps = SpecJsonReader.ReadUniqueList(fields, MapsItem, MapItemNames, ReadMap, m => m.Id, "map", MissingList.Empty);
                try
                {
                    return new FieldSpec(facingFlag, regions, maps, moveDeadZone);
                }
                catch (ContentReferenceProblem e)
                {
                    throw fields.Rejected(e.Item, e.Problem, e);
                }
                catch (ArgumentException e)
                {
                    throw SpecJsonReader.Rejected(fields, ItemNames, e);
                }
            });
        }

        private static FieldRegionSpec ReadRegion(ServerDataJson.Fields entry)
        {
            return new FieldRegionSpec(
                SpecJsonReader.RequireText(entry, ContentJsonParts.IdItem),
                SpecJsonReader.ReadList(entry, TroopsItem, TroopWeightItemNames, troop => new FieldTroopWeight(
                    SpecJsonReader.RequireText(troop, TroopIdItem),
                    troop.ReadInt(WeightItem, FieldTroopWeight.DefaultWeight))),
                entry.ReadInt(SafeStepsItem, FieldRegionSpec.DefaultSafeSteps),
                entry.ReadFloat(ChancePerStepItem, FieldRegionSpec.DefaultChancePerStep),
                entry.ReadFloat(MaxChanceItem, FieldRegionSpec.DefaultMaxChance));
        }

        private static FieldMapSpec ReadMap(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, ContentJsonParts.IdItem);
            entry.Require(RowsItem);
            entry.Require(LegendItem);
            return new FieldMapSpec(
                id,
                SpecJsonReader.ReadStrings(entry, RowsItem),
                SpecJsonReader.ReadList(entry, LegendItem, TileItemNames, ReadTile),
                SpecJsonReader.ReadList(entry, NpcsItem, NpcItemNames, ReadNpc),
                SpecJsonReader.ReadList(entry, ThingsItem, ThingItemNames, ReadThing),
                SpecJsonReader.ReadList(entry, ChestsItem, ChestItemNames, ReadChest),
                SpecJsonReader.ReadList(entry, EntrancesItem, EntranceItemNames, ReadEntrance),
                SpecJsonReader.ReadList(entry, ExitsItem, ExitItemNames, ReadExit));
        }

        private static FieldTileSpec ReadTile(ServerDataJson.Fields entry)
        {
            return new FieldTileSpec(
                SpecJsonReader.RequireText(entry, SymbolItem),
                entry.ReadBool(PassableItem, FieldTileSpec.DefaultPassable),
                entry.ReadString(RegionIdItem, null),
                entry.ReadString(ContentJsonParts.VisualIdItem, null));
        }

        private static FieldNpcSpec ReadNpc(ServerDataJson.Fields entry)
        {
            return new FieldNpcSpec(
                SpecJsonReader.RequireText(entry, ContentJsonParts.IdItem),
                RequireInt(entry, XItem),
                RequireInt(entry, YItem),
                entry.ReadEnum(FacingItem, FieldDirection.Down),
                entry.ReadString(ScriptIdItem, null),
                entry.ReadEnumArray<FieldDirection>(RouteItem, null),
                entry.ReadFloat(StepSecondsItem, FieldNpcSpec.DefaultStepSeconds),
                entry.ReadString(ContentJsonParts.NameKeyItem, null),
                entry.ReadString(ContentJsonParts.VisualIdItem, null));
        }

        private static FieldThingSpec ReadThing(ServerDataJson.Fields entry)
        {
            return new FieldThingSpec(
                SpecJsonReader.RequireText(entry, ContentJsonParts.IdItem),
                RequireInt(entry, XItem),
                RequireInt(entry, YItem),
                SpecJsonReader.RequireText(entry, ScriptIdItem),
                entry.ReadEnum(TriggerItem, FieldThingSpec.DefaultTrigger),
                entry.ReadBool(SolidItem, FieldThingSpec.DefaultSolid),
                entry.ReadString(ContentJsonParts.VisualIdItem, null));
        }

        private static FieldChestSpec ReadChest(ServerDataJson.Fields entry)
        {
            return new FieldChestSpec(
                SpecJsonReader.RequireText(entry, ContentJsonParts.IdItem),
                RequireInt(entry, XItem),
                RequireInt(entry, YItem),
                ContentJsonParts.ReadItemCounts(entry, ItemsItem),
                entry.ReadInt(MoneyItem, 0),
                entry.ReadString(FlagItem, null),
                entry.ReadString(ContentJsonParts.VisualIdItem, null));
        }

        private static FieldEntranceSpec ReadEntrance(ServerDataJson.Fields entry)
        {
            var facing = entry.Find(FacingItem);
            return new FieldEntranceSpec(
                SpecJsonReader.RequireText(entry, ContentJsonParts.IdItem),
                RequireInt(entry, XItem),
                RequireInt(entry, YItem),
                facing == null ? (FieldDirection?)null : entry.ToEnum<FieldDirection>(entry.ItemPath(FacingItem), facing));
        }

        private static FieldExitSpec ReadExit(ServerDataJson.Fields entry)
        {
            return new FieldExitSpec(
                SpecJsonReader.RequireText(entry, ContentJsonParts.IdItem),
                RequireInt(entry, XItem),
                RequireInt(entry, YItem),
                SpecJsonReader.RequireText(entry, ToMapIdItem),
                SpecJsonReader.RequireText(entry, ToEntranceIdItem));
        }

        private static int RequireInt(ServerDataJson.Fields entry, string name)
        {
            return entry.ToInt(entry.ItemPath(name), entry.Require(name));
        }
    }
}
