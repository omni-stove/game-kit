using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Numerics;
using GameKit.Core;

namespace TopDown.Core
{
    // 部屋は書いた順に奥 (+z) へ隙間なく並べ、となり合う部屋の間の壁の真ん中に扉を 1 つ開ける。
    // 位置を部屋ごとに書かせないのは、並びを入れ替えたり部屋を足したりしても壁と扉がずれないようにするため。
    public sealed class TopDownLayoutSpec
    {
        public const float DefaultDoorWidth = 2.2f;
        public const float DefaultWallHeight = 2f;
        public const float DefaultWallThickness = 0.5f;
        public const float DefaultFloorThickness = 0.5f;

        public static readonly Vector2 DefaultPlayerSpawn = new Vector2(0f, -5f);

        public static readonly IReadOnlyList<TopDownRoomSpec> DefaultRooms = Array.AsReadOnly(new[]
        {
            new TopDownRoomSpec("entry", 14f, 14f, new[]
            {
                new TopDownRoomEnemy(TopDownEnemyCatalog.GruntId, new Vector2(-3f, 3f)),
                new TopDownRoomEnemy(TopDownEnemyCatalog.GruntId, new Vector2(3f, 4f)),
            }),
            new TopDownRoomSpec("hall", 18f, 16f, new[]
            {
                new TopDownRoomEnemy(TopDownEnemyCatalog.GruntId, new Vector2(-5f, 2f)),
                new TopDownRoomEnemy(TopDownEnemyCatalog.StalkerId, new Vector2(4f, 5f)),
                new TopDownRoomEnemy(TopDownEnemyCatalog.StalkerId, new Vector2(0f, 6f)),
            }),
            new TopDownRoomSpec("den", 16f, 14f, new[]
            {
                new TopDownRoomEnemy(TopDownEnemyCatalog.GruntId, new Vector2(-4f, 3f)),
                new TopDownRoomEnemy(TopDownEnemyCatalog.GruntId, new Vector2(4f, 3f)),
                new TopDownRoomEnemy(TopDownEnemyCatalog.StalkerId, new Vector2(-2f, 5f)),
                new TopDownRoomEnemy(TopDownEnemyCatalog.StalkerId, new Vector2(2f, 5f)),
            }),
        });

        public static readonly TopDownLayoutSpec Default = new TopDownLayoutSpec();

        private readonly float[] _starts;

        public TopDownLayoutSpec(
            IEnumerable<TopDownRoomSpec> rooms = null,
            Vector2? playerSpawn = null,
            float doorWidth = DefaultDoorWidth,
            float wallHeight = DefaultWallHeight,
            float wallThickness = DefaultWallThickness,
            float floorThickness = DefaultFloorThickness)
        {
            var list = new List<TopDownRoomSpec>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var room in rooms ?? DefaultRooms)
            {
                if (room == null)
                {
                    throw new ArgumentException("rooms must not contain null", nameof(rooms));
                }

                if (!ids.Add(room.Id))
                {
                    throw new ArgumentException("room id '" + room.Id + "' is used by more than one room", nameof(rooms));
                }

                list.Add(room);
            }

            if (list.Count == 0)
            {
                throw new ArgumentException("rooms must list at least one room", nameof(rooms));
            }

            Rooms = new ReadOnlyCollection<TopDownRoomSpec>(list);
            DoorWidth = SpecGuard.PositiveFinite(doorWidth, nameof(doorWidth));
            for (var i = 0; i < list.Count; i++)
            {
                if (!(DoorWidth < list[i].Width))
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(doorWidth), doorWidth, "doorWidth must be narrower than every room, but room '" + list[i].Id + "' is " + list[i].Width + " wide");
                }
            }

            WallHeight = SpecGuard.PositiveFinite(wallHeight, nameof(wallHeight));
            WallThickness = SpecGuard.PositiveFinite(wallThickness, nameof(wallThickness));
            FloorThickness = SpecGuard.PositiveFinite(floorThickness, nameof(floorThickness));

            PlayerSpawn = TopDownGeometry.Finite(playerSpawn ?? DefaultPlayerSpawn, nameof(playerSpawn));
            var first = list[0];
            if (!(Math.Abs(PlayerSpawn.X) < first.Width * 0.5f) || !(Math.Abs(PlayerSpawn.Y) < first.Length * 0.5f))
            {
                throw new ArgumentOutOfRangeException(nameof(playerSpawn), PlayerSpawn, "playerSpawn must be inside the first room '" + first.Id + "'");
            }

            _starts = new float[list.Count + 1];
            for (var i = 0; i < list.Count; i++)
            {
                _starts[i + 1] = _starts[i] + list[i].Length;
            }
        }

        public IReadOnlyList<TopDownRoomSpec> Rooms { get; }

        // 最初の部屋の中心からの位置。X は横 (x)、Y は奥 (z)。
        public Vector2 PlayerSpawn { get; }

        public float DoorWidth { get; }

        public float WallHeight { get; }

        public float WallThickness { get; }

        public float FloorThickness { get; }

        public int EnemyCount
        {
            get
            {
                var count = 0;
                foreach (var room in Rooms)
                {
                    count += room.Enemies.Count;
                }

                return count;
            }
        }

        public float TotalLength => _starts[Rooms.Count];

        public float RoomStart(int index) => _starts[CheckIndex(index)];

        public float RoomEnd(int index) => _starts[CheckIndex(index) + 1];

        public Vector2 RoomCenter(int index) => new Vector2(0f, (RoomStart(index) + RoomEnd(index)) * 0.5f);

        // 部屋の中心からの位置を、床の上の世界の位置 (X は x、Y は z) にする。
        public Vector2 ToWorld(int roomIndex, Vector2 local) => RoomCenter(roomIndex) + local;

        public Vector2 PlayerSpawnWorld => ToWorld(0, PlayerSpawn);

        // 部屋の境目ちょうどは奥の部屋とみなす。扉をくぐった瞬間に奥の部屋の敵を起こすため。
        public int RoomAt(float z)
        {
            if (!(z >= _starts[0]) || !(z < _starts[Rooms.Count]))
            {
                return -1;
            }

            for (var i = 0; i < Rooms.Count; i++)
            {
                if (z < _starts[i + 1])
                {
                    return i;
                }
            }

            return -1;
        }

        private int CheckIndex(int index)
        {
            if (index < 0 || index >= Rooms.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "no room with this index");
            }

            return index;
        }
    }
}
