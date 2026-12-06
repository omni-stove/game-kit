using System.Collections.Generic;
using GameKit.Core;

namespace Platformer.Core
{
    // rooms.json の読み方。部屋のタイルは上の行から書く文字列の配列、置いたものの位置は [列, 行] (行は下から) で書く。
    public static class MapJson
    {
        public const string TileSizeItem = "tileSize";
        public const string StartRoomItem = "startRoom";
        public const string StartItem = "start";
        public const string GoalItem = "goal";
        public const string RoomsItem = "rooms";

        public const string IdItem = "id";
        public const string NameKeyItem = "nameKey";
        public const string VisualIdItem = "visualId";
        public const string TilesItem = "tiles";
        public const string ExitsItem = "exits";
        public const string PickupsItem = "pickups";
        public const string SavePointsItem = "savePoints";
        public const string EnemiesItem = "enemies";

        public const string SideItem = "side";
        public const string StartIndexItem = "start";
        public const string LengthItem = "length";
        public const string ToItem = "to";
        public const string ToExitItem = "toExit";

        public const string AbilityItem = "ability";
        public const string KindItem = "kind";
        public const string AtItem = "at";

        private const string _kind = "platformer rooms JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { TileSizeItem, StartRoomItem, StartItem, GoalItem, RoomsItem };

        public static IReadOnlyList<string> RoomItemNames { get; } = new[]
        {
            IdItem, NameKeyItem, VisualIdItem, TilesItem, ExitsItem, PickupsItem, SavePointsItem, EnemiesItem,
        };

        public static IReadOnlyList<string> ExitItemNames { get; } = new[] { IdItem, SideItem, StartIndexItem, LengthItem, ToItem, ToExitItem };

        public static IReadOnlyList<string> PickupItemNames { get; } = new[] { IdItem, AbilityItem, AtItem };

        public static IReadOnlyList<string> SavePointItemNames { get; } = new[] { IdItem, AtItem };

        public static IReadOnlyList<string> EnemyItemNames { get; } = new[] { KindItem, AtItem };

        // rooms を書かなければ既定のマップを使う。始まりとゴールは部屋の Id を指すので、部屋だけを既定に戻すとつながらなくなるため。
        public static MapSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var rooms = SpecJsonReader.ReadList(fields, RoomsItem, RoomItemNames, ReadRoom);
                if (rooms == null)
                {
                    return MapSpec.Default;
                }

                var startRoom = SpecJsonReader.RequireText(fields, StartRoomItem);
                var start = ReadSpot(fields, StartItem);
                var goal = SpecJsonReader.RequireText(fields, GoalItem);
                var tileSize = fields.ReadFloat(TileSizeItem, MapSpec.DefaultTileSize);
                return SpecJsonReader.Build(fields, ItemNames, () => new MapSpec(rooms, startRoom, start, goal, tileSize));
            });
        }

        // [列, 行] の 2 つの整数で書く。
        public static Spot ReadSpot(ServerDataJson.Fields fields, string name)
        {
            var item = fields.ItemPath(name);
            var node = fields.Require(name);
            if (node.Kind != JsonNodeKind.Array || node.Elements.Count != 2)
            {
                throw fields.Invalid(item, node, "must be an array of 2 whole numbers (column, row), but is " + node.Describe());
            }

            var column = fields.ToInt(item + "[0]", node.Elements[0]);
            var row = fields.ToInt(item + "[1]", node.Elements[1]);
            if (column < 0 || row < 0)
            {
                throw fields.Invalid(item, node, "must not be negative; columns count from the left and rows from the bottom, both from 0");
            }

            return new Spot(column, row);
        }

        private static RoomSpec ReadRoom(ServerDataJson.Fields fields)
        {
            var id = SpecJsonReader.RequireText(fields, IdItem);
            fields.Require(TilesItem);
            var tiles = SpecJsonReader.ReadStrings(fields, TilesItem);
            var exits = SpecJsonReader.ReadList(fields, ExitsItem, ExitItemNames, ReadExit);
            var pickups = SpecJsonReader.ReadList(fields, PickupsItem, PickupItemNames, entry => new PickupSpec(
                SpecJsonReader.RequireText(entry, IdItem), SpecJsonReader.RequireText(entry, AbilityItem), ReadSpot(entry, AtItem)));
            var savePoints = SpecJsonReader.ReadList(fields, SavePointsItem, SavePointItemNames, entry => new SavePointSpec(
                SpecJsonReader.RequireText(entry, IdItem), ReadSpot(entry, AtItem)));
            var enemies = SpecJsonReader.ReadList(fields, EnemiesItem, EnemyItemNames, entry => new RoomEnemySpec(
                SpecJsonReader.RequireText(entry, KindItem), ReadSpot(entry, AtItem)));
            return new RoomSpec(
                id,
                tiles,
                fields.ReadString(NameKeyItem, null),
                fields.ReadString(VisualIdItem, null),
                exits,
                pickups,
                savePoints,
                enemies);
        }

        private static ExitSpec ReadExit(ServerDataJson.Fields fields)
        {
            return new ExitSpec(
                SpecJsonReader.RequireText(fields, IdItem),
                fields.ToEnum<ExitSide>(fields.ItemPath(SideItem), fields.Require(SideItem)),
                fields.ToInt(fields.ItemPath(StartIndexItem), fields.Require(StartIndexItem)),
                fields.ToInt(fields.ItemPath(LengthItem), fields.Require(LengthItem)),
                SpecJsonReader.RequireText(fields, ToItem),
                SpecJsonReader.RequireText(fields, ToExitItem));
        }
    }
}
