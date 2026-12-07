using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GameKit.Samples.Arena.Core;
using GameKit.Samples.Arena.Core.Net;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace GameKit.Samples.Arena.Runtime
{
    // 当たり (Collider) を持たせないのは、当たりと位置の正本を Game (GameKit.World) の 1 か所にするため。
    public sealed class ArenaStage : MonoBehaviour
    {
        public const string StageName = "Stage";
        public const string FloorName = "Floor";
        public const string WallNamePrefix = "Wall";
        public const string ObstacleNamePrefix = "Obstacle";
        public const string RobotNamePrefix = "Robot";
        public const string ShotsName = "Shots";
        public const string ShotNamePrefix = "Shot";
        public const string BodyName = "Body";
        public const string BarName = HealthBars.BarName;
        public const string FacingName = "Facing";

        // 仮の形 (StandInShapes) の色。差し替えたプレハブには付けない。
        public static readonly Color FloorColor = new Color(0.42f, 0.45f, 0.5f);
        public static readonly Color WallColor = new Color(0.25f, 0.27f, 0.32f);
        public static readonly Color ObstacleColor = new Color(0.55f, 0.5f, 0.42f);
        public static readonly Color FirstColor = new Color(0.2f, 0.55f, 0.95f);
        public static readonly Color SecondColor = new Color(0.85f, 0.3f, 0.25f);
        public static readonly Color DownedColor = new Color(0.4f, 0.4f, 0.4f);
        public static readonly Color GettingUpColor = new Color(0.95f, 0.95f, 0.6f);
        public static readonly Color FirstShotColor = new Color(0.5f, 0.85f, 1f);
        public static readonly Color SecondShotColor = new Color(1f, 0.6f, 0.35f);
        public static readonly Color BurstColor = new Color(1f, 0.95f, 0.5f);
        public static readonly Color BarColor = HealthBars.StandInColor;
        public static readonly Color FacingColor = new Color(1f, 1f, 1f);

        [SerializeField]
        private Transform _floor;

        [SerializeField]
        private List<Transform> _walls = new List<Transform>();

        [SerializeField]
        private List<Transform> _obstacles = new List<Transform>();

        [SerializeField]
        private List<Transform> _robots = new List<Transform>();

        [SerializeField]
        private List<Transform> _bars = new List<Transform>();

        // 差し替えたプレハブには色を付けないので、仮の形のときだけ入り、ほかは空のまま残る。
        [SerializeField]
        private List<StandInTint> _robotTints = new List<StandInTint>();

        [SerializeField]
        private Transform _shotRoot;

        // 弾は数が試合の間に変わるので、組むときに作らず Sync で足りない分だけ作る。そのための差し替えと材質を控える。
        [SerializeField]
        private GameObject _shotPrefab;

        [SerializeField]
        private Material _material;

        // 機体の形 (半径・高さ・機体の id・陣営) は作るときに一度だけ決まるので、組んだときの値を控えて Fits で比べる。
        [SerializeField]
        private string _shape;

        // Robots と同じ並びで、機体の陣営 (Side の id)。入った側の Sync は Game を受けないので、色を決める陣営をここに控える。
        [SerializeField]
        private List<int> _robotSides = new List<int>();

        private readonly List<Transform> _shots = new List<Transform>();
        private readonly List<StandInTint> _shotTints = new List<StandInTint>();

        public Transform Floor => _floor;

        public IReadOnlyList<Transform> Walls => _walls;

        public IReadOnlyList<Transform> Obstacles => _obstacles;

        // Game.Robots と同じ並び (機体の id の順)。
        public IReadOnlyList<Transform> Robots => _robots;

        // 作った弾の見た目。使っていない物は隠して残し、次の弾に使い回す。
        public IReadOnlyList<Transform> Shots => _shots;

        public static ArenaStage Create(Game game, Look look)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            look ??= new Look();
            var material = look.Material.Asset;
            var root = new GameObject(StageName);
            var stage = root.AddComponent<ArenaStage>();
            var map = game.Stage;

            stage._floor = Block(FloorName, root.transform, look.Floor.Asset, FloorColor, material);
            for (var i = 0; i < map.Walls.Count; i++)
            {
                stage._walls.Add(Block(WallNamePrefix + i, root.transform, look.Wall.Asset, WallColor, material));
            }

            for (var i = 0; i < map.Obstacles.Count; i++)
            {
                stage._obstacles.Add(Block(ObstacleNamePrefix + i, root.transform, look.Obstacle.Asset, ObstacleColor, material));
            }

            var spec = game.Content.Spec;
            foreach (var robot in game.Robots)
            {
                var piece = Actor(
                    RobotNamePrefix + robot.Id,
                    root.transform,
                    look.RobotPrefab(game.RobotSpecOf(robot.Id).Id),
                    spec.RobotRadius,
                    spec.RobotHeight,
                    ColorOf(game.SideOf(robot.Id)),
                    material,
                    out var tint);
                stage._robots.Add(piece);
                stage._robotSides.Add(game.SideOf(robot.Id).Id);
                stage._robotTints.Add(tint);
                stage._bars.Add(HealthBars.Create(piece, spec.RobotHeight, spec.HealthBar, look.HealthBar.Asset, BarColor, material));
            }

            stage._shotRoot = new GameObject(ShotsName).transform;
            stage._shotRoot.SetParent(root.transform, false);
            stage._shotPrefab = look.Shot.Asset;
            stage._material = material;
            stage._shape = ShapeOf(game);
            stage.Place(game);
            return stage;
        }

        // Alpha (手元の機体の陣営) と、それ以外の陣営の色。
        public static Color ColorOf(Side side) => side == Side.Alpha ? FirstColor : SecondColor;

        public static Color ShotColorOf(Side side) => side == Side.Alpha ? FirstShotColor : SecondShotColor;

        // 壁と障害物の数と、機体の形と id が合えば使える。箱の大きさと位置は Place で毎回 JSON から決め直す。
        public bool Fits(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            var map = game.Stage;
            return _floor != null
                && AllSet(_walls, map.Walls.Count)
                && AllSet(_obstacles, map.Obstacles.Count)
                && AllSet(_robots, game.Robots.Count)
                && AllSet(_bars, game.Robots.Count)
                && _robotTints != null && _robotTints.Count == game.Robots.Count
                && _robotSides != null && _robotSides.Count == game.Robots.Count
                && _shotRoot != null
                && string.Equals(_shape, ShapeOf(game), StringComparison.Ordinal);
        }

        public void Place(Game game)
        {
            if (!Fits(game))
            {
                throw new InvalidOperationException("the stage was built for another stage or other robots; build it again for this game");
            }

            // 当たりは原点を基準に作るので、見た目の根も原点から動かさない。
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
            var map = game.Stage;
            PlaceBlock(_floor, map.Floor);
            for (var i = 0; i < _walls.Count; i++)
            {
                PlaceBlock(_walls[i], map.Walls[i]);
            }

            for (var i = 0; i < _obstacles.Count; i++)
            {
                PlaceBlock(_obstacles[i], map.Obstacles[i]);
            }

            Sync(game);
        }

        public void Sync(Game game, Camera viewer = null)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            for (var i = 0; i < _robots.Count && i < game.Robots.Count; i++)
            {
                var robot = game.Robots[i];
                var down = game.DownOf(robot.Id);
                var health = robot.Health;
                PlaceRobot(
                    i,
                    robot.Position,
                    robot.Facing,
                    health.Max > 0 ? (float)health.Current / health.Max : 0f,
                    health.IsDead || down.IsDowned,
                    down.IsInvulnerable,
                    viewer);
            }

            var projectiles = game.Projectiles;
            EnsureShots(projectiles.Count);
            for (var i = 0; i < _shots.Count; i++)
            {
                if (i >= projectiles.Count || !projectiles[i].IsAlive)
                {
                    _shots[i].gameObject.SetActive(false);
                    continue;
                }

                var shot = projectiles[i];
                PlaceShot(i, shot.Position, shot.Direction, shot.HitRadius, shot.IsBurst, shot.OwnerId);
            }
        }

        // 対戦に入った側が、部屋を立てた側から届いた様子で表示する。機体は id の順 (Robots の並び) で置く。
        public void Sync(MatchView view, Camera viewer = null)
        {
            if (view == null)
            {
                throw new ArgumentNullException(nameof(view));
            }

            for (var i = 0; i < _robots.Count; i++)
            {
                if (!view.TryGetRobot(i, out var pose))
                {
                    continue;
                }

                PlaceRobot(i, pose.Position, pose.Facing, pose.HealthRatio, pose.IsDead || pose.IsDowned, pose.IsInvulnerable, viewer);
            }

            var shots = view.Shots;
            EnsureShots(shots.Count);
            for (var i = 0; i < _shots.Count; i++)
            {
                if (i >= shots.Count)
                {
                    _shots[i].gameObject.SetActive(false);
                    continue;
                }

                var shot = shots[i];
                PlaceShot(i, shot.Position, shot.Direction, shot.Radius, shot.IsBurst, shot.OwnerId);
            }
        }

        private void PlaceRobot(
            int index, System.Numerics.Vector3 feet, System.Numerics.Vector3 facing, float health, bool downed, bool gettingUp, Camera viewer)
        {
            PlaceActor(_robots[index], feet, facing);
            ScaleBar(_bars[index], health, viewer);
            if (index < _robotTints.Count && _robotTints[index] != null)
            {
                _robotTints[index].Color = downed ? DownedColor : gettingUp ? GettingUpColor : ColorOf(SideAt(index));
            }
        }

        // 控えの無い id (古いシーンや、届いた様子の知らない機体) は Alpha でない側として塗る。
        private Side SideAt(int robotId)
        {
            return robotId >= 0 && robotId < _robotSides.Count ? new Side(_robotSides[robotId]) : Side.Bravo;
        }

        private void EnsureShots(int count)
        {
            while (_shots.Count < count)
            {
                _shots.Add(Shot(ShotNamePrefix + _shots.Count, _shotRoot, _shotPrefab, _material, out var tint));
                _shotTints.Add(tint);
            }
        }

        private void PlaceShot(int index, System.Numerics.Vector3 position, System.Numerics.Vector3 facing, float radius, bool burst, int ownerId)
        {
            var piece = _shots[index];
            piece.gameObject.SetActive(true);
            piece.localPosition = position.ToUnity();
            var direction = facing.ToUnity();
            piece.localRotation = direction.sqrMagnitude > 0f ? Quaternion.LookRotation(direction, Vector3.up) : Quaternion.identity;
            piece.localScale = Vector3.one * (radius * 2f);
            if (_shotTints[index] != null)
            {
                _shotTints[index].Color = burst ? BurstColor : ShotColorOf(SideAt(ownerId));
            }
        }

        private static string ShapeOf(Game game)
        {
            var spec = game.Content.Spec;
            var text = new StringBuilder();
            text.Append(spec.RobotRadius.ToString("R", CultureInfo.InvariantCulture)).Append('/')
                .Append(spec.RobotHeight.ToString("R", CultureInfo.InvariantCulture));
            foreach (var robot in game.Robots)
            {
                text.Append('|').Append(game.RobotSpecOf(robot.Id).Id).Append('@').Append(game.SideOf(robot.Id).Id.ToString(CultureInfo.InvariantCulture));
            }

            return text.ToString();
        }

        private static bool AllSet(List<Transform> pieces, int count)
        {
            if (pieces == null || pieces.Count != count)
            {
                return false;
            }

            foreach (var piece in pieces)
            {
                if (piece == null)
                {
                    return false;
                }
            }

            return true;
        }

        private static void PlaceBlock(Transform piece, StageBox box)
        {
            piece.localPosition = box.Center.ToUnity();
            piece.localRotation = Quaternion.identity;
            piece.localScale = box.Size.ToUnity();
            piece.gameObject.SetActive(true);
        }

        private static void PlaceActor(Transform piece, System.Numerics.Vector3 feet, System.Numerics.Vector3 facing)
        {
            piece.localPosition = feet.ToUnity();
            var forward = new Vector3(facing.X, 0f, facing.Z);
            if (forward.sqrMagnitude > 0f)
            {
                piece.localRotation = Quaternion.LookRotation(forward, Vector3.up);
            }
        }

        private static void ScaleBar(Transform bar, float fraction, Camera viewer)
        {
            HealthBars.Show(bar, fraction);

            // 機体の向きに合わせて回ると、横から見たときに長さで残りを読めなくなるので、カメラの水平の向きにそろえる。
            // 試合を映すカメラは MainCamera タグを持つとは限らないので、渡されたカメラを先に使う。
            var camera = viewer != null ? viewer : Camera.main;
            var forward = camera != null ? Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up) : Vector3.zero;
            bar.rotation = forward.sqrMagnitude > 0f ? Quaternion.LookRotation(forward, Vector3.up) : Quaternion.identity;
        }

        // 床・壁・障害物は根を箱の大きさに伸ばすので、中身は 1 x 1 x 1 で作る。
        private static Transform Block(string name, Transform root, GameObject prefab, Color color, Material material)
        {
            var piece = new GameObject(name).transform;
            piece.SetParent(root, false);
            if (prefab != null)
            {
                UnityEngine.Object.Instantiate(prefab, piece, false).name = BodyName;
            }
            else
            {
                StandInShapes.Box(BodyName, piece, Vector3.one, color, material);
            }

            return piece;
        }

        private static Transform Actor(
            string name, Transform root, GameObject prefab, float radius, float height, Color color, Material material, out StandInTint tint)
        {
            var piece = new GameObject(name).transform;
            piece.SetParent(root, false);
            if (prefab != null)
            {
                UnityEngine.Object.Instantiate(prefab, piece, false).name = BodyName;
                tint = null;
                return piece;
            }

            var body = StandInShapes.Capsule(BodyName, piece, radius, height, color, material);
            body.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
            tint = body.GetComponent<StandInTint>();

            // カプセルだけでは向きが分からず、ロックオンで相手へ向いたかを見られないので、前に小さな印を付ける。
            var nose = StandInShapes.Box(FacingName, piece, new Vector3(radius * 0.5f, radius * 0.5f, radius * 0.6f), FacingColor, material);
            nose.transform.localPosition = new Vector3(0f, height * 0.75f, radius);
            return piece;
        }

        // 根を当たりの直径に伸ばすので、中身は直径 1 で作る。高さを直径と同じにしたカプセルは球になる。
        private static Transform Shot(string name, Transform root, GameObject prefab, Material material, out StandInTint tint)
        {
            var piece = new GameObject(name).transform;
            piece.SetParent(root, false);
            if (prefab != null)
            {
                UnityEngine.Object.Instantiate(prefab, piece, false).name = BodyName;
                tint = null;
                return piece;
            }

            var body = StandInShapes.Capsule(BodyName, piece, 0.5f, 1f, FirstShotColor, material);
            tint = body.GetComponent<StandInTint>();
            return piece;
        }
    }
}
