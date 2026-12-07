using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace Platformer.Core
{
    // 部屋をつないだマップ。部屋の出口のつながり先と、取得物の Id がマップ全体で 1 つかを、遊び始める前に確かめる。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class MapSpec
    {
        public const float DefaultTileSize = 1f;

        public const string EntryId = "entry";
        public const string PitId = "pit";
        public const string TowerId = "tower";
        public const string ShaftId = "shaft";
        public const string GoalId = "goal";

        private readonly Dictionary<string, RoomSpec> _rooms = new Dictionary<string, RoomSpec>(StringComparer.Ordinal);
        private readonly Dictionary<string, PickupSpec> _pickups = new Dictionary<string, PickupSpec>(StringComparer.Ordinal);

        public MapSpec(IReadOnlyList<RoomSpec> rooms, string startRoom, Spot start, string goal, float tileSize = DefaultTileSize)
        {
            if (rooms == null)
            {
                throw new ArgumentNullException(nameof(rooms));
            }

            TileSize = SpecGuard.PositiveFinite(tileSize, nameof(tileSize));
            var list = new List<RoomSpec>();
            foreach (var room in rooms)
            {
                if (room == null)
                {
                    throw new ArgumentException("rooms must not contain null", nameof(rooms));
                }

                if (!_rooms.TryAdd(room.Id, room))
                {
                    throw new ArgumentException("room id '" + room.Id + "' is used by more than one room", nameof(rooms));
                }

                foreach (var pickup in room.Pickups)
                {
                    if (!_pickups.TryAdd(pickup.Id, pickup))
                    {
                        throw new ArgumentException("pickup id '" + pickup.Id + "' is used by more than one pickup in the map", nameof(rooms));
                    }
                }

                list.Add(room);
            }

            if (list.Count == 0)
            {
                throw new ArgumentException("a map needs at least one room", nameof(rooms));
            }

            Rooms = new ReadOnlyCollection<RoomSpec>(list);

            StartRoom = SpecGuard.RequiredReferenceId(startRoom, nameof(startRoom));
            var first = Find(StartRoom) ?? throw new ArgumentException("the start room '" + StartRoom + "' is not in the rooms", nameof(startRoom));
            if (start.Column >= first.Columns || start.Row >= first.Rows)
            {
                throw new ArgumentException("the start " + start + " is outside room '" + first.Id + "'", nameof(start));
            }

            if (first.TileAt(start.Column, start.Row) == Tile.Solid || first.TileAt(start.Column, start.Row) == Tile.Spike)
            {
                throw new ArgumentException("the start " + start + " is inside a wall of room '" + first.Id + "'", nameof(start));
            }

            Start = start;

            Goal = SpecGuard.RequiredReferenceId(goal, nameof(goal));
            if (Find(Goal) == null)
            {
                throw new ArgumentException("the goal room '" + Goal + "' is not in the rooms", nameof(goal));
            }

            // 始まりの部屋がゴールだと、遊び始めた途端に勝ってしまう。
            if (string.Equals(Goal, StartRoom, StringComparison.Ordinal))
            {
                throw new ArgumentException("the goal room must not be the start room '" + StartRoom + "'", nameof(goal));
            }

            foreach (var room in list)
            {
                foreach (var exit in room.Exits)
                {
                    var target = Find(exit.To)
                        ?? throw new ArgumentException("room '" + room.Id + "' exit '" + exit.Id + "' leads to room '" + exit.To + "', which is not in the rooms", nameof(rooms));
                    var arrival = target.FindExit(exit.ToExit)
                        ?? throw new ArgumentException(
                            "room '" + room.Id + "' exit '" + exit.Id + "' leads to exit '" + exit.ToExit + "', which room '" + target.Id + "' does not have", nameof(rooms));

                    // 右の端から出たら隣の部屋の左の端から入る。向きが合わないと、出た勢いのまま隣の部屋の外へ出てしまう。
                    if (arrival.Side != ExitSpec.Opposite(exit.Side))
                    {
                        throw new ArgumentException(
                            "room '" + room.Id + "' exit '" + exit.Id + "' is on the " + exit.Side + " edge, so exit '" + arrival.Id + "' of room '" + target.Id
                            + "' must be on the " + ExitSpec.Opposite(exit.Side) + " edge, but is on the " + arrival.Side + " edge",
                            nameof(rooms));
                    }
                }
            }
        }

        public static MapSpec Default { get; } = new MapSpec(
            new[]
            {
                new RoomSpec(
                    EntryId,
                    new[]
                    {
                        "####################",
                        "#..................#",
                        "#..................#",
                        "#..................#",
                        "#..................#",
                        "#...................",
                        "#...................",
                        "#...................",
                        "#...................",
                        "####################",
                    },
                    "platformer.room.entry",
                    "room.entry",
                    new[] { new ExitSpec("east", ExitSide.Right, 1, 4, PitId, "west") },
                    new[] { new PickupSpec("dash-orb", AbilityCatalog.DashId, new Spot(14, 1)) },
                    new[] { new SavePointSpec("entry-save", new Spot(4, 1)) },
                    new[] { new RoomEnemySpec(EnemyCatalog.WalkerId, new Spot(9, 1)) }),
                new RoomSpec(
                    PitId,
                    new[]
                    {
                        "##############################",
                        "#............................#",
                        "#............................#",
                        "#............................#",
                        "#............................#",
                        "..............................",
                        "..............................",
                        "..............................",
                        "..............................",
                        "##########.........###########",
                    },
                    "platformer.room.pit",
                    "room.pit",
                    new[]
                    {
                        new ExitSpec("west", ExitSide.Left, 1, 4, EntryId, "east"),
                        new ExitSpec("east", ExitSide.Right, 1, 4, TowerId, "west"),
                    },
                    new[] { new PickupSpec("double-jump-orb", AbilityCatalog.DoubleJumpId, new Spot(24, 1)) },
                    new[] { new SavePointSpec("pit-save", new Spot(22, 1)) },
                    new[]
                    {
                        new RoomEnemySpec(EnemyCatalog.ChaserId, new Spot(5, 1)),
                        new RoomEnemySpec(EnemyCatalog.ShooterId, new Spot(27, 1)),
                    }),
                new RoomSpec(
                    TowerId,
                    new[]
                    {
                        "########################",
                        "#......................#",
                        "#......................#",
                        "#.......................",
                        "#.......................",
                        "#.......................",
                        "#.......................",
                        "............############",
                        "............############",
                        "............############",
                        "............############",
                        "########################",
                    },
                    "platformer.room.tower",
                    "room.tower",
                    new[]
                    {
                        new ExitSpec("west", ExitSide.Left, 1, 4, PitId, "east"),
                        new ExitSpec("east", ExitSide.Right, 5, 4, ShaftId, "west"),
                    },
                    new[] { new PickupSpec("wall-jump-orb", AbilityCatalog.WallJumpId, new Spot(16, 5)) },
                    new[] { new SavePointSpec("tower-save", new Spot(19, 5)) },
                    new[]
                    {
                        new RoomEnemySpec(EnemyCatalog.ChaserId, new Spot(5, 1)),
                        new RoomEnemySpec(EnemyCatalog.WalkerId, new Spot(14, 5)),
                    }),
                new RoomSpec(
                    ShaftId,
                    new[]
                    {
                        "#..#",
                        "#..#",
                        "#..#",
                        "#..#",
                        "#..#",
                        "#..#",
                        "#..#",
                        "#..#",
                        "#..#",
                        "#..#",
                        "#..#",
                        "#..#",
                        "#..#",
                        "#..#",
                        "#..#",
                        "#..#",
                        "...#",
                        "...#",
                        "...#",
                        "####",
                    },
                    "platformer.room.shaft",
                    "room.shaft",
                    new[]
                    {
                        new ExitSpec("west", ExitSide.Left, 1, 3, TowerId, "east"),
                        new ExitSpec("north", ExitSide.Up, 1, 2, GoalId, "south"),
                    }),
                new RoomSpec(
                    GoalId,
                    new[]
                    {
                        "########",
                        "#......#",
                        "#......#",
                        "#......#",
                        "#......#",
                        "#......#",
                        "#......#",
                        "#..#####",
                    },
                    "platformer.room.goal",
                    "room.goal",
                    new[] { new ExitSpec("south", ExitSide.Down, 1, 2, ShaftId, "north") }),
            },
            EntryId,
            new Spot(2, 1),
            GoalId);

        public IReadOnlyList<RoomSpec> Rooms { get; }

        public string StartRoom { get; }

        public Spot Start { get; }

        // 着いたら勝ちになる部屋の Id。
        public string Goal { get; }

        // 1 マスの大きさ。部屋のタイルも、置いたものの位置も、この大きさのマスで数える。
        public float TileSize { get; }

        public RoomSpec Find(string id)
        {
            return id != null && _rooms.TryGetValue(id, out var room) ? room : null;
        }

        public PickupSpec FindPickup(string id)
        {
            return id != null && _pickups.TryGetValue(id, out var pickup) ? pickup : null;
        }
    }
}
