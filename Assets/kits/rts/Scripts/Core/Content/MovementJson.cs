using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    public static class MovementJson
    {
        public const string ArriveDistanceItem = "arriveDistance";
        public const string SettleDistanceItem = "settleDistance";
        public const string StuckSecondsItem = "stuckSeconds";
        public const string GiveUpSecondsItem = "giveUpSeconds";
        public const string SeparationRadiusItem = "separationRadius";
        public const string SeparationStrengthItem = "separationStrength";
        public const string MaxNeighborsItem = "maxNeighbors";
        public const string MaxFlowFieldsItem = "maxFlowFields";
        public const string MaxUnitsItem = "maxUnits";
        public const string DefaultFormationIdItem = "defaultFormationId";
        public const string FormationsItem = "formations";
        public const string ProgressStepItem = "progressStep";
        public const string ApproachCellsItem = "approachCells";
        public const string SlotSearchRadiusItem = "slotSearchRadius";
        public const string DirectRangeItem = "directRange";
        public const string MaxFlowFieldBuildsPerUpdateItem = CrowdJson.MaxFlowFieldBuildsPerUpdateItem;
        public const string MaxSightLooksPerUpdateItem = CrowdJson.MaxSightLooksPerUpdateItem;

        public const string ShapeItem = "shape";
        public const string SpacingItem = "spacing";
        public const string WidthItem = "width";

        private const string _kind = "rts movement JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            ArriveDistanceItem, SettleDistanceItem, StuckSecondsItem, GiveUpSecondsItem, SeparationRadiusItem, SeparationStrengthItem,
            MaxNeighborsItem, MaxFlowFieldsItem, MaxUnitsItem, DefaultFormationIdItem, FormationsItem,
            ProgressStepItem, ApproachCellsItem, SlotSearchRadiusItem, DirectRangeItem, MaxFlowFieldBuildsPerUpdateItem, MaxSightLooksPerUpdateItem,
        };

        public static IReadOnlyList<string> FormationItemNames { get; } = new[] { RtsJson.IdItem, RtsJson.NameKeyItem, ShapeItem, SpacingItem, WidthItem };

        public static MovementSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var arrive = fields.ReadFloat(ArriveDistanceItem, MovementSpec.DefaultArriveDistance);
                var settle = fields.ReadFloat(SettleDistanceItem, MovementSpec.DefaultSettleDistance);
                var stuck = fields.ReadFloat(StuckSecondsItem, MovementSpec.DefaultStuckSeconds);
                var giveUp = fields.ReadFloat(GiveUpSecondsItem, MovementSpec.DefaultGiveUpSeconds);
                var radius = fields.ReadFloat(SeparationRadiusItem, MovementSpec.DefaultSeparationRadius);
                var strength = fields.ReadFloat(SeparationStrengthItem, MovementSpec.DefaultSeparationStrength);
                var neighbors = fields.ReadInt(MaxNeighborsItem, MovementSpec.DefaultMaxNeighbors);
                var flowFields = fields.ReadInt(MaxFlowFieldsItem, MovementSpec.DefaultMaxFlowFields);
                var units = fields.ReadInt(MaxUnitsItem, MovementSpec.DefaultMaxUnits);
                var defaultFormation = fields.ReadString(DefaultFormationIdItem, MovementSpec.DefaultFormationId);
                var formations = RtsJson.ReadCatalog(
                    fields, FormationsItem, FormationItemNames, ReadFormation, formation => formation.Id, FormationSpec.Create, FormationSpec.Defaults);
                var progress = fields.ReadFloat(ProgressStepItem, MovementSpec.DefaultProgressStep);
                var approach = fields.ReadInt(ApproachCellsItem, MovementSpec.DefaultApproachCells);
                var slotSearch = fields.ReadInt(SlotSearchRadiusItem, MovementSpec.DefaultSlotSearchRadius);
                var direct = fields.ReadFloat(DirectRangeItem, MovementSpec.DefaultDirectRange);
                var flowBuilds = fields.ReadInt(MaxFlowFieldBuildsPerUpdateItem, MovementSpec.DefaultMaxFlowFieldBuildsPerUpdate);
                var sightLooks = fields.ReadInt(MaxSightLooksPerUpdateItem, MovementSpec.DefaultMaxSightLooksPerUpdate);
                return SpecJsonReader.Build(fields, ItemNames, () => new MovementSpec(
                    arrive, settle, stuck, giveUp, radius, strength, neighbors, flowFields, units, defaultFormation, formations, progress, approach, slotSearch,
                    direct, flowBuilds, sightLooks));
            });
        }

        private static FormationSpec ReadFormation(ServerDataJson.Fields fields)
        {
            var shape = FormationShape.Cluster;
            var node = fields.Find(ShapeItem);
            if (node != null)
            {
                var name = fields.ToName(fields.ItemPath(ShapeItem), node, FormationSpec.ShapeNames);
                shape = (FormationShape)IndexOf(FormationSpec.ShapeNames, name);
            }

            return new FormationSpec(
                SpecJsonReader.RequireText(fields, RtsJson.IdItem),
                fields.ReadString(RtsJson.NameKeyItem, null),
                shape,
                fields.ReadFloat(SpacingItem, FormationSpec.DefaultSpacing),
                fields.ReadInt(WidthItem, FormationSpec.DefaultWidth));
        }

        private static int IndexOf(IReadOnlyList<string> names, string name)
        {
            for (var i = 0; i < names.Count; i++)
            {
                if (string.Equals(names[i], name, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
