using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Numerics;
using GameKit.Core;
using GameKit.Net;
using GameKit.World;
using Shooter.Core;
using Shooter.Protocol;

namespace Shooter.NetV2
{
    // 部品を指す番号は書き出し (MapCollisionExporter) が付けた形の組 (MapColliderGroups.Piece) で、サーバーも同じ番号で送る。
    // 次の試合で建物が直るので、壊れていないと届いた部品は当たりに戻す。
    // ドアの板も書き出しが付けた組 (MapColliderGroups.Door) で指し、破れたと届いたドアの板を当たりから外す。
    public sealed class ClientWorld
    {
        private readonly Dictionary<int, List<int>> _pieces = new Dictionary<int, List<int>>();
        private readonly HashSet<int> _broken = new HashSet<int>();
        private readonly HashSet<int> _doors = new HashSet<int>();
        private readonly HashSet<int> _openDoors = new HashSet<int>();
        // グレネードは飛んでいる間が短く、表示の遅れも数 tick なので、人ほど長く持たない
        private const int _grenadeHistory = 8;

        private readonly RemoteTrackSet<GrenadePose> _grenadeTracks = new RemoteTrackSet<GrenadePose>(GrenadePose.Lerp, _grenadeHistory);
        private readonly Dictionary<int, GrenadeState> _grenades = new Dictionary<int, GrenadeState>();
        private readonly List<int> _goneGrenades = new List<int>();

        public ClientWorld(string map, WorldMap world, NetMapLadders ladders, NetMapWater water = null)
        {
            Map = map ?? throw new ArgumentNullException(nameof(map));
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            Ladders = ladders ?? throw new ArgumentNullException(nameof(ladders));
            Water = water ?? NetMapWater.None;
            ColliderCount = world.Colliders.Count;
            Collision = new BvhWorldCollision(world);
            foreach (var collider in world.Colliders)
            {
                if (MapColliderGroups.TryGetDoor(collider.Group, out var door))
                {
                    _doors.Add(door);
                    continue;
                }

                if (!MapColliderGroups.TryGetPiece(collider.Group, out var structure, out var piece))
                {
                    continue;
                }

                if (!_pieces.TryGetValue(structure, out var pieces))
                {
                    pieces = new List<int>();
                    _pieces.Add(structure, pieces);
                }

                if (!pieces.Contains(piece))
                {
                    pieces.Add(piece);
                }
            }
        }

        public string Map { get; }

        public int ColliderCount { get; }

        public BvhWorldCollision Collision { get; }

        // スナップショットははしごをこの並びの番号で指すので、サーバーと同じファイルから読む。
        public NetMapLadders Ladders { get; }

        // 泳ぐかは水面で毎 tick 決まるので、サーバーと同じファイルから読まないと予測が泳ぎの出入りで毎回巻き戻る。
        public NetMapWater Water { get; }

        public int StructureCount => _pieces.Count;

        public int BrokenPieceCount => _broken.Count;

        // 板に当たりのあるドアの数。書き出しはどのドアの板にも当たりがあることを確かめるので、.doors.json のドアの数と同じになる
        public int DoorCount => _doors.Count;

        public int OpenDoorCount => _openDoors.Count;

        public IEnumerable<int> GrenadeIds => _grenadeTracks.Ids;

        public string LogLine => "[Net] map collision " + Map
            + " colliders=" + ColliderCount.ToString(CultureInfo.InvariantCulture)
            + " structures=" + StructureCount.ToString(CultureInfo.InvariantCulture)
            + " doors=" + DoorCount.ToString(CultureInfo.InvariantCulture)
            + " ladders=" + Ladders.Ladders.Count.ToString(CultureInfo.InvariantCulture)
            + " water=" + Water.Water.Count.ToString(CultureInfo.InvariantCulture);

        // サーバーと同じく、はしごと水のファイルが無いマップははしごと水が無いものとして動かす。
        public static bool TryLoad(string directory, string map, out ClientWorld world, out string error)
        {
            if (directory == null)
            {
                throw new ArgumentNullException(nameof(directory));
            }

            world = null;
            if (!NetLaunchOptions.IsMapName(map))
            {
                error = "map name '" + map + "' is not a scene name";
                return false;
            }

            var path = Path.Combine(directory, map + WorldMapFile.Extension);
            if (!File.Exists(path))
            {
                error = "map " + map + " has no collision: " + path
                    + " does not exist; export it with make export-server-data (Shooter/Net/Export Server Data) and rebuild";
                return false;
            }

            WorldMap geometry;
            try
            {
                using (var stream = File.OpenRead(path))
                {
                    geometry = WorldMapFile.Read(stream);
                }
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException || e is UnauthorizedAccessException || e is ArgumentException)
            {
                error = "cannot read " + path + ": " + e.Message;
                return false;
            }

            var ladders = NetMapLadders.None;
            var laddersPath = Path.Combine(directory, map + NetMapLadders.Extension);
            if (File.Exists(laddersPath))
            {
                try
                {
                    ladders = NetMapLadders.Parse(File.ReadAllText(laddersPath), laddersPath);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ServerDataJsonException)
                {
                    error = "cannot read " + laddersPath + ": " + e.Message;
                    return false;
                }
            }

            var water = NetMapWater.None;
            var waterPath = Path.Combine(directory, map + NetMapWater.Extension);
            if (File.Exists(waterPath))
            {
                try
                {
                    water = NetMapWater.Parse(File.ReadAllText(waterPath), waterPath);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ServerDataJsonException)
                {
                    error = "cannot read " + waterPath + ": " + e.Message;
                    return false;
                }
            }

            try
            {
                world = new ClientWorld(map, geometry, ladders, water);
            }
            catch (ArgumentException e)
            {
                error = "cannot build map collision " + map + " from " + path + ": " + e.Message;
                return false;
            }

            error = null;
            return true;
        }

        public CharacterMotorSimulation CreateSimulation(NetMotorSettings motor, int tickRate, float killPlaneY, KnockbackSpec knockback = null)
        {
            if (motor == null)
            {
                throw new ArgumentNullException(nameof(motor));
            }

            if (tickRate <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(tickRate), tickRate, "tickRate must be positive");
            }

            var body = new CharacterBody(Collision, motor.Mover, motor.Stance);
            return new CharacterMotorSimulation(body, new PlayerMotor(motor.Motor), 1f / tickRate, killPlaneY, motor.Prone)
            {
                Ladders = Ladders.Ladders,
                Water = Water,
                Knockback = knockback ?? KnockbackSpec.Default,
                Swim = motor.Swim,
                WallRun = motor.WallRun,
                Parachute = motor.Parachute,
                Slide = motor.Slide,
                Parkour = motor.Parkour,
            };
        }

        // 書き出しの古いマップでも動けるよう、知らない建物の知らせは何もせず false を返す。
        public bool Apply(StructureStateMessage message, out int changed)
        {
            if (message == null)
            {
                throw new ArgumentNullException(nameof(message));
            }

            changed = 0;
            if (!_pieces.TryGetValue(message.StructureId, out var pieces))
            {
                return false;
            }

            foreach (var piece in pieces)
            {
                var word = piece / 64;
                var broken = word < message.WordCount && (message[word] & (1UL << (piece % 64))) != 0;
                var group = MapColliderGroups.Piece(message.StructureId, piece);
                if (broken ? _broken.Add(group) : _broken.Remove(group))
                {
                    Collision.SetGroupEnabled(group, !broken);
                    changed++;
                }
            }

            return true;
        }

        // サーバーは全ドアを 1 通に載せて送るので、載っていないドアは閉じているものとして板の当たりを戻す。
        // ドアの数が当たりの数と食い違う (書き出しの古いマップ) ときも分かる分だけ写し、false を返して呼ぶ側に知らせる
        public bool Apply(DoorStateMessage message, out int changed)
        {
            if (message == null)
            {
                throw new ArgumentNullException(nameof(message));
            }

            changed = 0;
            foreach (var door in _doors)
            {
                var open = door < message.DoorCount && IsBreached(message[door].Phase);
                if (open ? _openDoors.Add(door) : _openDoors.Remove(door))
                {
                    Collision.SetGroupEnabled(MapColliderGroups.Door(door), !open);
                    changed++;
                }
            }

            return message.DoorCount == _doors.Count;
        }

        public bool IsDoorOpen(int door)
        {
            return _openDoors.Contains(door);
        }

        public void ApplyGrenades(SnapshotMessage snapshot, ICollection<int> removed)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            if (removed == null)
            {
                throw new ArgumentNullException(nameof(removed));
            }

            for (var i = 0; i < snapshot.Grenades.Count; i++)
            {
                ref var row = ref snapshot.Grenades[i];
                _grenadeTracks.Record(row.GrenadeId, snapshot.Tick, new GrenadePose(row.Position, row.Rotation));
                if (!_grenades.TryGetValue(row.GrenadeId, out var grenade))
                {
                    grenade = new GrenadeState();
                    _grenades.Add(row.GrenadeId, grenade);
                }

                grenade.TypeId = row.TypeId ?? string.Empty;
                var carrier = row.HasStuckTo ? snapshot.Players.IndexOf(row.StuckToId) : -1;

                // 隠れた人の位置は空なので、そこからのずれを取らずにグレネードの位置をそのまま使う
                if (carrier < 0 || snapshot.Players[carrier].Concealed)
                {
                    grenade.HasCarrier = false;
                    continue;
                }

                ref var player = ref snapshot.Players[carrier];
                var unturn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, -player.Yaw);
                grenade.HasCarrier = true;
                grenade.CarrierId = row.StuckToId;
                grenade.CarrierOffset = Vector3.Transform(row.Position - player.Position, unturn);
                grenade.CarrierRotation = Quaternion.Normalize(unturn * row.Rotation);
            }

            _goneGrenades.Clear();
            _grenadeTracks.RemoveUnseen(_goneGrenades);
            foreach (var id in _goneGrenades)
            {
                _grenades.Remove(id);
                removed.Add(id);
            }
        }

        public bool TryShowGrenade(int grenadeId, double renderTick, GrenadeCarrier carrier, out Vector3 position, out Quaternion rotation)
        {
            position = default;
            rotation = Quaternion.Identity;
            if (!_grenades.TryGetValue(grenadeId, out var grenade))
            {
                return false;
            }

            // 人とグレネードの補間の遅れが違っても離れて見えないよう、くっついた人は見せている位置に付ける
            if (grenade.HasCarrier && carrier != null && carrier(grenade.CarrierId, out var carrierPosition, out var carrierYaw))
            {
                var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, carrierYaw);
                position = carrierPosition + Vector3.Transform(grenade.CarrierOffset, turn);
                rotation = Quaternion.Normalize(turn * grenade.CarrierRotation);
                return true;
            }

            if (!_grenadeTracks.TrySample(grenadeId, renderTick, out var pose))
            {
                return false;
            }

            position = pose.Position;
            rotation = pose.Rotation;
            return true;
        }

        public string GrenadeTypeId(int grenadeId)
        {
            return _grenades.TryGetValue(grenadeId, out var grenade) ? grenade.TypeId : string.Empty;
        }

        public void ClearGrenades()
        {
            _grenadeTracks.Clear();
            _grenades.Clear();
        }

        private static bool IsBreached(BreachDoorPhase phase)
        {
            return phase == BreachDoorPhase.Opened || phase == BreachDoorPhase.Destroyed;
        }

        private sealed class GrenadeState
        {
            public string TypeId { get; set; } = string.Empty;

            public bool HasCarrier { get; set; }

            public int CarrierId { get; set; }

            public Vector3 CarrierOffset { get; set; }

            public Quaternion CarrierRotation { get; set; }
        }

        private readonly struct GrenadePose
        {
            public GrenadePose(Vector3 position, Quaternion rotation)
            {
                Position = position;
                Rotation = rotation;
            }

            public Vector3 Position { get; }

            public Quaternion Rotation { get; }

            public static GrenadePose Lerp(GrenadePose before, GrenadePose after, float t)
            {
                return new GrenadePose(Vector3.Lerp(before.Position, after.Position, t), Quaternion.Slerp(before.Rotation, after.Rotation, t));
            }
        }
    }

    public delegate bool GrenadeCarrier(int playerId, out Vector3 position, out float yaw);
}
