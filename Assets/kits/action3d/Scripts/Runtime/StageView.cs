using System;
using System.Collections.Generic;
using Action3D.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Action3D.Runtime
{
    // 今いるステージの見た目。ステージに入るたびに作り直し、毎フレーム Game の状態に合わせて動かす。
    // 当たり (Collider) を持たせないのは、当たりと位置の正本を Game の Stage の 1 か所にするため。
    public sealed class StageView : MonoBehaviour
    {
        public const string RootName = "Stage";
        public const string BlockNamePrefix = "Block";
        public const string PlatformNamePrefix = "Platform";
        public const string DoorNamePrefix = "Door";
        public const string CheckpointNamePrefix = "Checkpoint";
        public const string StarNamePrefix = "Star";
        public const string CoinNamePrefix = "Coin";
        public const string EnemyNamePrefix = "Enemy";
        public const string PlayerName = "Player";
        public const string BodyName = "Body";
        public const string FacingName = "Facing";

        // チェックポイントの仮の形は、触れる箱の底に敷く薄い板にする。箱の高さのまま立てると先が見えなくなる。
        public const float CheckpointPadHeight = 0.05f;

        // 星とコインを回して、置いた物だと見分けやすくする。
        public const float PickupSpinDegreesPerSecond = 90f;

        // 体力を失った後の無敵の間に、見た目を点けたり消したりする間隔の秒。
        public const float BlinkSeconds = 0.1f;

        // 仮の形 (StandInShapes・StarShape) の色。差し替えたプレハブには付けない。
        public static readonly Color BlockColor = new Color(0.45f, 0.5f, 0.42f);
        public static readonly Color PlatformColor = new Color(0.35f, 0.55f, 0.75f);
        public static readonly Color ClosedDoorColor = new Color(0.35f, 0.3f, 0.3f);
        public static readonly Color OpenDoorColor = new Color(0.95f, 0.75f, 0.25f);
        public static readonly Color CheckpointColor = new Color(0.4f, 0.85f, 0.6f);
        public static readonly Color ReachedCheckpointColor = new Color(0.95f, 0.95f, 0.5f);
        public static readonly Color StarColor = new Color(1f, 0.85f, 0.2f);
        public static readonly Color TakenStarColor = new Color(0.55f, 0.6f, 0.75f);
        public static readonly Color CoinColor = new Color(0.95f, 0.65f, 0.15f);
        public static readonly Color PlayerColor = new Color(0.25f, 0.5f, 0.95f);
        public static readonly Color PoundColor = new Color(0.75f, 0.85f, 1f);
        public static readonly Color EnemyColor = new Color(0.85f, 0.3f, 0.25f);
        public static readonly Color ChasingColor = new Color(1f, 0.5f, 0.2f);
        public static readonly Color FacingColor = new Color(1f, 1f, 1f);

        [SerializeField]
        private string _stageId;

        [SerializeField]
        private List<Transform> _blocks = new List<Transform>();

        [SerializeField]
        private List<Transform> _platforms = new List<Transform>();

        [SerializeField]
        private List<Transform> _doors = new List<Transform>();

        [SerializeField]
        private List<Transform> _checkpoints = new List<Transform>();

        [SerializeField]
        private List<Transform> _stars = new List<Transform>();

        [SerializeField]
        private List<Transform> _coins = new List<Transform>();

        [SerializeField]
        private List<Transform> _enemies = new List<Transform>();

        [SerializeField]
        private Transform _player;

        [SerializeField]
        private HumanFigure _figure;

        // 差し替えたプレハブには色を付けないので、仮の形のときだけ入り、ほかは null のまま残る。
        private readonly List<StandInTint> _doorTints = new List<StandInTint>();
        private readonly List<StandInTint> _checkpointTints = new List<StandInTint>();
        private readonly List<StandInTint> _starTints = new List<StandInTint>();
        private readonly List<StandInTint> _enemyTints = new List<StandInTint>();
        private StandInTint _playerTint;

        public string StageId => _stageId;

        public IReadOnlyList<Transform> Blocks => _blocks;

        public IReadOnlyList<Transform> Platforms => _platforms;

        public IReadOnlyList<Transform> Doors => _doors;

        public IReadOnlyList<Transform> Checkpoints => _checkpoints;

        public IReadOnlyList<Transform> Stars => _stars;

        public IReadOnlyList<Transform> Coins => _coins;

        public IReadOnlyList<Transform> Enemies => _enemies;

        public Transform Player => _player;

        // 差し替えた自機のモデルが人型でなければ null。
        public HumanFigure Figure => _figure;

        // core に UnityEngine と System.Numerics の Vector3 を変える型が無いので、topdown の ArenaStage と同じものをここで持つ。
        public static Vector3 ToUnity(System.Numerics.Vector3 v) => new Vector3(v.X, v.Y, v.Z);

        public static System.Numerics.Vector3 ToNumerics(Vector3 v) => new System.Numerics.Vector3(v.x, v.y, v.z);

        // Player.Facing と同じ、上から見て +Z から時計回りの度を、Y 軸まわりの回りにする。
        public static Quaternion Yaw(float degrees) => Quaternion.Euler(0f, degrees, 0f);

        public static StageView Create(Game game, Look look)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            look ??= new Look();
            var material = look.Material.Asset;
            var root = new GameObject(RootName);
            var view = root.AddComponent<StageView>();
            var stage = game.Current;
            var spec = game.Spec;
            view._stageId = stage.Id;

            var blockPrefab = look.BlockPrefab(stage.VisualId);
            for (var i = 0; i < stage.Blocks.Count; i++)
            {
                view._blocks.Add(Block(BlockNamePrefix + i, root.transform, blockPrefab, BlockColor, material, out _));
            }

            for (var i = 0; i < stage.Platforms.Count; i++)
            {
                view._platforms.Add(Block(PlatformNamePrefix + i, root.transform, look.Platform.Asset, PlatformColor, material, out _));
            }

            for (var i = 0; i < stage.Doors.Count; i++)
            {
                view._doors.Add(Block(DoorNamePrefix + i, root.transform, look.Door.Asset, ClosedDoorColor, material, out var tint));
                view._doorTints.Add(tint);
            }

            foreach (var checkpoint in stage.Checkpoints)
            {
                view._checkpoints.Add(Pad(CheckpointNamePrefix + view._checkpoints.Count, root.transform, look.Checkpoint.Asset, checkpoint.Area, material, out var tint));
                view._checkpointTints.Add(tint);
            }

            for (var i = 0; i < stage.Stars.Count; i++)
            {
                var piece = Piece(StarNamePrefix + i, root.transform);
                view._stars.Add(piece);
                view._starTints.Add(look.Star.IsSet
                    ? Swap(look.Star.Asset, piece)
                    : StarShape.Create(BodyName, piece, spec.PickupRadius, StarColor, material).GetComponent<StandInTint>());
            }

            for (var i = 0; i < stage.Coins.Count; i++)
            {
                var piece = Piece(CoinNamePrefix + i, root.transform);
                view._coins.Add(piece);
                if (look.Coin.IsSet)
                {
                    Swap(look.Coin.Asset, piece);
                }
                else
                {
                    var r = spec.PickupRadius;
                    StandInShapes.Box(BodyName, piece, new Vector3(r * 1.2f, r * 1.2f, r * 0.25f), CoinColor, material);
                }
            }

            foreach (var enemy in game.Enemies)
            {
                var kind = enemy.Kind;
                view._enemies.Add(Actor(
                    EnemyNamePrefix + view._enemies.Count, root.transform, look.EnemyPrefab(kind.VisualId), kind.Radius, kind.Height, EnemyColor, material, out var tint));
                view._enemyTints.Add(tint);
            }

            view._player = Actor(PlayerName, root.transform, look.Player.Asset, spec.BodyRadius, spec.BodyHeight, PlayerColor, material, out view._playerTint);
            if (look.Player.IsSet)
            {
                view._figure = HumanFigure.AttachIfHuman(view._player.Find(BodyName).gameObject);
            }

            view.Place(game);
            return view;
        }

        // 今のステージのために作った見た目か。置いた物の数も比べるのは、同じ Id でも JSON を書き換えて読み直したときに作り直させるため。
        public bool Fits(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            var stage = game.Current;
            return _player != null
                && string.Equals(_stageId, stage.Id, StringComparison.Ordinal)
                && AllSet(_blocks, stage.Blocks.Count)
                && AllSet(_platforms, stage.Platforms.Count)
                && AllSet(_doors, stage.Doors.Count)
                && AllSet(_checkpoints, stage.Checkpoints.Count)
                && AllSet(_stars, stage.Stars.Count)
                && AllSet(_coins, stage.Coins.Count)
                && AllSet(_enemies, game.Enemies.Count);
        }

        public void Place(Game game)
        {
            if (!Fits(game))
            {
                throw new InvalidOperationException("the view was built for another stage; build it again for this one");
            }

            // 当たりは原点を基準に作るので、見た目の根も原点から動かさない。
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
            var stage = game.Current;
            for (var i = 0; i < _blocks.Count; i++)
            {
                Stretch(_blocks[i], stage.Blocks[i]);
            }

            for (var i = 0; i < _doors.Count; i++)
            {
                Stretch(_doors[i], stage.Doors[i].Area);
            }

            for (var i = 0; i < _checkpoints.Count; i++)
            {
                var area = stage.Checkpoints[i].Area;
                _checkpoints[i].localPosition = new Vector3(area.Center.X, area.Min.Y, area.Center.Z);
            }

            for (var i = 0; i < _stars.Count; i++)
            {
                _stars[i].localPosition = ToUnity(stage.Stars[i].At);
            }

            for (var i = 0; i < _coins.Count; i++)
            {
                _coins[i].localPosition = ToUnity(stage.Coins[i].At);
            }

            Sync(game, 0f);
        }

        // time は星とコインを回す角度に使う秒。
        public void Sync(Game game, float time)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            var stage = game.Current;
            var platforms = game.Stage.Platforms;
            for (var i = 0; i < _platforms.Count && i < platforms.Count; i++)
            {
                Stretch(_platforms[i], platforms[i].Box);
            }

            for (var i = 0; i < _doors.Count; i++)
            {
                Tint(_doorTints, i, game.IsOpen(stage.Doors[i]) ? OpenDoorColor : ClosedDoorColor);
            }

            var reached = game.Player.LastCheckpoint;
            for (var i = 0; i < _checkpoints.Count; i++)
            {
                Tint(_checkpointTints, i, reached != null && string.Equals(reached.Id, stage.Checkpoints[i].Id, StringComparison.Ordinal)
                    ? ReachedCheckpointColor
                    : CheckpointColor);
            }

            var spin = Yaw(time * PickupSpinDegreesPerSecond);
            for (var i = 0; i < _stars.Count; i++)
            {
                _stars[i].localRotation = spin;
                Tint(_starTints, i, game.IsStarTaken(stage.Stars[i].Id) ? TakenStarColor : StarColor);
            }

            for (var i = 0; i < _coins.Count; i++)
            {
                _coins[i].localRotation = spin;
                _coins[i].gameObject.SetActive(!game.IsCoinTaken(stage.Coins[i].Id));
            }

            for (var i = 0; i < _enemies.Count && i < game.Enemies.Count; i++)
            {
                var enemy = game.Enemies[i];
                _enemies[i].gameObject.SetActive(enemy.Active);
                if (!enemy.Active)
                {
                    continue;
                }

                _enemies[i].localPosition = ToUnity(enemy.Feet);
                _enemies[i].localRotation = Yaw(enemy.Facing);
                Tint(_enemyTints, i, enemy.Chasing ? ChasingColor : EnemyColor);
            }

            var player = game.Player;
            _player.localPosition = ToUnity(player.Feet);
            _player.localRotation = Yaw(player.Facing);
            var visible = !game.IsInvulnerable || ((int)(game.InvulnerableSeconds / BlinkSeconds) % 2) == 0;
            SetVisible(_player, visible);
            if (_playerTint != null)
            {
                _playerTint.Color = player.Pounding ? PoundColor : PlayerColor;
            }

            if (_figure != null)
            {
                _figure.Drive(ToUnity(player.Velocity), player.Grounded);
            }
        }

        // 消すのは描画だけにする。GameObject ごと止めると、人型のモデルの Animator と HumanFigure まで止まる。
        private static void SetVisible(Transform piece, bool visible)
        {
            foreach (var renderer in piece.GetComponentsInChildren<Renderer>(true))
            {
                renderer.enabled = visible;
            }
        }

        private static void Tint(List<StandInTint> tints, int index, Color color)
        {
            if (index < tints.Count && tints[index] != null)
            {
                tints[index].Color = color;
            }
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

        private static void Stretch(Transform piece, Aabb box)
        {
            piece.localPosition = ToUnity(box.Center);
            piece.localRotation = Quaternion.identity;
            piece.localScale = ToUnity(box.Size);
        }

        private static Transform Piece(string name, Transform root)
        {
            var piece = new GameObject(name).transform;
            piece.SetParent(root, false);
            return piece;
        }

        // 差し替えたプレハブの複製には色を付けないので、色の部品は無い。
        private static StandInTint Swap(GameObject prefab, Transform piece)
        {
            UnityEngine.Object.Instantiate(prefab, piece, false).name = BodyName;
            return null;
        }

        // 箱・足場・扉は根を当たりの箱の大きさに伸ばすので、中身は 1 x 1 x 1 で作る。
        private static Transform Block(string name, Transform root, GameObject prefab, Color color, Material material, out StandInTint tint)
        {
            var piece = Piece(name, root);
            tint = prefab != null
                ? Swap(prefab, piece)
                : StandInShapes.Box(BodyName, piece, Vector3.one, color, material).GetComponent<StandInTint>();
            return piece;
        }

        private static Transform Pad(string name, Transform root, GameObject prefab, Aabb area, Material material, out StandInTint tint)
        {
            var piece = Piece(name, root);
            if (prefab != null)
            {
                tint = Swap(prefab, piece);
                return piece;
            }

            var size = area.Size;
            var pad = StandInShapes.Box(BodyName, piece, new Vector3(size.X, CheckpointPadHeight, size.Z), CheckpointColor, material);
            pad.transform.localPosition = new Vector3(0f, CheckpointPadHeight * 0.5f, 0f);
            tint = pad.GetComponent<StandInTint>();
            return piece;
        }

        private static Transform Actor(string name, Transform root, GameObject prefab, float radius, float height, Color color, Material material, out StandInTint tint)
        {
            var piece = Piece(name, root);
            if (prefab != null)
            {
                tint = Swap(prefab, piece);
                return piece;
            }

            var body = StandInShapes.Capsule(BodyName, piece, radius, height, color, material);
            body.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
            tint = body.GetComponent<StandInTint>();

            // 丸いだけでは向きが分からないので、前に小さな印を付ける。
            var nose = StandInShapes.Box(FacingName, piece, new Vector3(radius * 0.5f, radius * 0.5f, radius * 0.6f), FacingColor, material);
            nose.transform.localPosition = new Vector3(0f, height * 0.75f, radius);
            return piece;
        }
    }
}
