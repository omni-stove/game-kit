using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Numerics;
using GameKit.World;

namespace TopDown.Core
{
    // 床・壁・扉の当たりと、見た目を置く箱を同じ一覧から作る。見た目と当たりがずれないよう、正本をここ 1 か所にする。
    public sealed class TopDownArena
    {
        public const int StaticGroup = WorldCollider.StaticGroup;

        // 扉 i (部屋 i と i + 1 の間) の組。扉ごとに組を分けるのは、片付けた部屋の扉だけを SetGroupEnabled で開けるため。
        public const int FirstDoorGroup = 1;

        private const int _layer = 0;

        public TopDownArena(TopDownLayoutSpec layout)
        {
            Layout = layout ?? throw new ArgumentNullException(nameof(layout));

            var floors = new List<TopDownBox>();
            var walls = new List<TopDownBox>();
            var doors = new List<TopDownBox>();
            var colliders = new List<WorldCollider>();
            var nextId = 0;

            var rooms = layout.Rooms;
            var height = layout.WallHeight;
            var thickness = layout.WallThickness;
            var halfHeight = height * 0.5f;
            var halfThickness = thickness * 0.5f;
            var floorHalf = layout.FloorThickness * 0.5f;

            for (var i = 0; i < rooms.Count; i++)
            {
                var room = rooms[i];
                var centerZ = (layout.RoomStart(i) + layout.RoomEnd(i)) * 0.5f;
                var halfLength = room.Length * 0.5f;
                var halfWidth = room.Width * 0.5f;
                floors.Add(Add(colliders, ref nextId, StaticGroup, new Vector3(0f, -floorHalf, centerZ), new Vector3(halfWidth, floorHalf, halfLength)));
                walls.Add(Add(colliders, ref nextId, StaticGroup, new Vector3(-halfWidth - halfThickness, halfHeight, centerZ), new Vector3(halfThickness, halfHeight, halfLength)));
                walls.Add(Add(colliders, ref nextId, StaticGroup, new Vector3(halfWidth + halfThickness, halfHeight, centerZ), new Vector3(halfThickness, halfHeight, halfLength)));
            }

            // 手前と奥の端の壁。角に隙間が残らないよう、横の壁の厚みの分まで伸ばす。
            var firstHalf = (rooms[0].Width * 0.5f) + thickness;
            walls.Add(Add(colliders, ref nextId, StaticGroup, new Vector3(0f, halfHeight, layout.RoomStart(0) - halfThickness), new Vector3(firstHalf, halfHeight, halfThickness)));
            var last = rooms.Count - 1;
            var lastHalf = (rooms[last].Width * 0.5f) + thickness;
            walls.Add(Add(colliders, ref nextId, StaticGroup, new Vector3(0f, halfHeight, layout.RoomEnd(last) + halfThickness), new Vector3(lastHalf, halfHeight, halfThickness)));

            // 部屋の間の壁は広い方の部屋に合わせ、狭い方の部屋の横の壁より外まで塞ぐ。
            var halfDoor = layout.DoorWidth * 0.5f;
            for (var i = 0; i < last; i++)
            {
                var z = layout.RoomEnd(i);
                var outer = (Math.Max(rooms[i].Width, rooms[i + 1].Width) * 0.5f) + thickness;
                var segment = (outer - halfDoor) * 0.5f;
                var segmentCenter = halfDoor + segment;
                walls.Add(Add(colliders, ref nextId, StaticGroup, new Vector3(-segmentCenter, halfHeight, z), new Vector3(segment, halfHeight, halfThickness)));
                walls.Add(Add(colliders, ref nextId, StaticGroup, new Vector3(segmentCenter, halfHeight, z), new Vector3(segment, halfHeight, halfThickness)));
                doors.Add(Add(colliders, ref nextId, DoorGroup(i), new Vector3(0f, halfHeight, z), new Vector3(halfDoor, halfHeight, halfThickness)));
            }

            Floors = new ReadOnlyCollection<TopDownBox>(floors);
            Walls = new ReadOnlyCollection<TopDownBox>(walls);
            Doors = new ReadOnlyCollection<TopDownBox>(doors);
            Map = new WorldMap(colliders);
        }

        public TopDownLayoutSpec Layout { get; }

        public IReadOnlyList<TopDownBox> Floors { get; }

        public IReadOnlyList<TopDownBox> Walls { get; }

        // 扉 i は部屋 i と i + 1 の間にあり、部屋 i を片付けると開く。部屋の数より 1 つ少ない。
        public IReadOnlyList<TopDownBox> Doors { get; }

        public WorldMap Map { get; }

        public static int DoorGroup(int doorIndex)
        {
            if (doorIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(doorIndex), doorIndex, "doorIndex must not be negative");
            }

            return FirstDoorGroup + doorIndex;
        }

        private static TopDownBox Add(List<WorldCollider> colliders, ref int nextId, int group, Vector3 center, Vector3 halfExtents)
        {
            var id = nextId++;
            colliders.Add(WorldCollider.Box(id, _layer, group, center, halfExtents, Quaternion.Identity));
            return new TopDownBox(id, center, halfExtents);
        }
    }
}
