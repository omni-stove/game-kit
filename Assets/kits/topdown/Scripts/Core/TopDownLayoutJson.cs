using System.Collections.Generic;
using GameKit.Core;

namespace TopDown.Core
{
    public static class TopDownLayoutJson
    {
        public const string RoomsItem = "rooms";
        public const string PlayerSpawnItem = "playerSpawn";
        public const string DoorWidthItem = "doorWidth";
        public const string WallHeightItem = "wallHeight";
        public const string WallThicknessItem = "wallThickness";
        public const string FloorThicknessItem = "floorThickness";

        public const string IdItem = "id";
        public const string WidthItem = "width";
        public const string LengthItem = "length";
        public const string EnemiesItem = "enemies";

        public const string KindItem = "kind";
        public const string PositionItem = "position";

        private const string _kind = "top-down rooms JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            RoomsItem, PlayerSpawnItem, DoorWidthItem, WallHeightItem, WallThicknessItem, FloorThicknessItem,
        };

        public static IReadOnlyList<string> RoomItemNames { get; } = new[] { IdItem, WidthItem, LengthItem, EnemiesItem };

        public static IReadOnlyList<string> EnemyItemNames { get; } = new[] { KindItem, PositionItem };

        public static TopDownLayoutSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var rooms = SpecJsonReader.ReadList(fields, RoomsItem, RoomItemNames, ReadRoom);
                var spawn = TopDownJsonParts.ReadPoint(fields, PlayerSpawnItem);
                return SpecJsonReader.Build(fields, ItemNames, () => new TopDownLayoutSpec(
                    rooms,
                    spawn,
                    fields.ReadFloat(DoorWidthItem, TopDownLayoutSpec.DefaultDoorWidth),
                    fields.ReadFloat(WallHeightItem, TopDownLayoutSpec.DefaultWallHeight),
                    fields.ReadFloat(WallThicknessItem, TopDownLayoutSpec.DefaultWallThickness),
                    fields.ReadFloat(FloorThicknessItem, TopDownLayoutSpec.DefaultFloorThickness)));
            });
        }

        private static TopDownRoomSpec ReadRoom(ServerDataJson.Fields fields)
        {
            var id = SpecJsonReader.RequireText(fields, IdItem);
            var width = fields.ToFloat(fields.ItemPath(WidthItem), fields.Require(WidthItem));
            var length = fields.ToFloat(fields.ItemPath(LengthItem), fields.Require(LengthItem));
            var enemies = SpecJsonReader.ReadList(fields, EnemiesItem, EnemyItemNames, ReadEnemy);
            return new TopDownRoomSpec(id, width, length, enemies);
        }

        private static TopDownRoomEnemy ReadEnemy(ServerDataJson.Fields fields)
        {
            var kind = SpecJsonReader.RequireText(fields, KindItem);
            var position = TopDownJsonParts.ToPoint(fields, fields.ItemPath(PositionItem), fields.Require(PositionItem));
            return new TopDownRoomEnemy(kind, position);
        }
    }
}
