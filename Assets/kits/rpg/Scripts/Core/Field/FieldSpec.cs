using System;
using System.Collections.Generic;
using System.Globalization;
using GameKit.Core;

namespace Rpg.Core
{
    // 全マップの地形と、敵に出会う地域。マップをまたぐ参照 (出口の行き先・凡例の地域・宝箱のフラグ) はここで確かめる。
    // 向きは進行のフラグ facingFlag に入れ、進行の保存に載せる。
    public sealed class FieldSpec
    {
        public const string DefaultFacingFlag = "rpg.field.facing";
        public const float DefaultMoveDeadZone = 0.5f;

        public static FieldSpec Empty { get; } = new FieldSpec();

        public FieldSpec(
            string facingFlag = DefaultFacingFlag,
            IReadOnlyList<FieldRegionSpec> regions = null,
            IReadOnlyList<FieldMapSpec> maps = null,
            float moveDeadZone = DefaultMoveDeadZone)
        {
            FacingFlag = SpecLists.Id(facingFlag, nameof(facingFlag));
            MoveDeadZone = SpecGuard.Fraction(moveDeadZone, nameof(moveDeadZone));
            if (MoveDeadZone >= 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(moveDeadZone), moveDeadZone, "moveDeadZone must be below 1, or a full tilt of the stick never walks");
            }

            Regions = Array.AsReadOnly(SpecLists.UniqueById(regions ?? Array.Empty<FieldRegionSpec>(), r => r.Id, nameof(regions)));
            Maps = Array.AsReadOnly(SpecLists.UniqueById(maps ?? Array.Empty<FieldMapSpec>(), m => m.Id, nameof(maps)));

            CheckRegions();
            CheckExits();
            CheckChestFlags();
        }

        public string FacingFlag { get; }

        // スティックを少し倒しただけで歩き出さないよう、この長さ未満の傾きは押していないとみなす。0 以上 1 未満
        public float MoveDeadZone { get; }

        public IReadOnlyList<FieldRegionSpec> Regions { get; }

        public IReadOnlyList<FieldMapSpec> Maps { get; }

        public FieldRegionSpec FindRegion(string id) => SpecLists.FindById(Regions, r => r.Id, id);

        public FieldMapSpec FindMap(string id) => SpecLists.FindById(Maps, m => m.Id, id);

        internal static string At(string arrayName, int index)
        {
            return arrayName + "[" + index.ToString(CultureInfo.InvariantCulture) + "]";
        }

        private void CheckRegions()
        {
            for (var i = 0; i < Maps.Count; i++)
            {
                var legend = Maps[i].Legend;
                for (var j = 0; j < legend.Count; j++)
                {
                    var regionId = legend[j].RegionId;
                    if (regionId.Length > 0 && FindRegion(regionId) == null)
                    {
                        throw new ContentReferenceProblem(
                            FieldFiles.NameOf(FieldFile.Field),
                            At(At(FieldJson.MapsItem, i) + "." + FieldJson.LegendItem, j) + "." + FieldJson.RegionIdItem,
                            "uses the region '" + regionId + "', which is not in the regions");
                    }
                }
            }
        }

        private void CheckExits()
        {
            for (var i = 0; i < Maps.Count; i++)
            {
                var exits = Maps[i].Exits;
                for (var j = 0; j < exits.Count; j++)
                {
                    var exit = exits[j];
                    var at = At(At(FieldJson.MapsItem, i) + "." + FieldJson.ExitsItem, j) + ".";
                    var target = FindMap(exit.ToMapId);
                    if (target == null)
                    {
                        throw new ContentReferenceProblem(
                            FieldFiles.NameOf(FieldFile.Field), at + FieldJson.ToMapIdItem, "leads to the map '" + exit.ToMapId + "', which has no field map");
                    }

                    if (target.FindEntrance(exit.ToEntranceId) == null)
                    {
                        throw new ContentReferenceProblem(
                            FieldFiles.NameOf(FieldFile.Field),
                            at + FieldJson.ToEntranceIdItem,
                            "leads to the entrance '" + exit.ToEntranceId + "', which the map '" + target.Id + "' does not have");
                    }
                }
            }
        }

        // 2 つの宝箱が同じフラグを使うと片方を開けたときにもう片方も開いたことになり、向きのフラグと重なると向きを変えるたびに開け閉めされる。
        private void CheckChestFlags()
        {
            var owners = new Dictionary<string, string>(StringComparer.Ordinal);
            for (var i = 0; i < Maps.Count; i++)
            {
                var map = Maps[i];
                for (var j = 0; j < map.Chests.Count; j++)
                {
                    var chest = map.Chests[j];
                    var flag = map.FlagOf(chest);
                    var item = At(At(FieldJson.MapsItem, i) + "." + FieldJson.ChestsItem, j) + "." + FieldJson.FlagItem;
                    if (string.Equals(flag, FacingFlag, StringComparison.Ordinal))
                    {
                        throw new ContentReferenceProblem(FieldFiles.NameOf(FieldFile.Field), item, "uses the flag '" + flag + "', which also holds the facing");
                    }

                    var owner = map.Id + "/" + chest.Id;
                    if (owners.TryGetValue(flag, out var other))
                    {
                        throw new ContentReferenceProblem(
                            FieldFiles.NameOf(FieldFile.Field), item, "uses the flag '" + flag + "', which the chest " + other + " also uses");
                    }

                    owners.Add(flag, owner);
                }
            }
        }
    }
}
