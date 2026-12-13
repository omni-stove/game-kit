using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using Platformer.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Platformer.Runtime
{
    // Game の今の部屋を、1 単位を Unity の 1 m として XY 平面の原点から置く。部屋をまたいだら部屋の分だけ組み直す。
    // 当たり (Collider) を持たせないのは、当たりと位置の正本を Game の 1 か所にするため。
    public sealed class Stage : MonoBehaviour
    {
        public const string StageName = "Stage";
        public const string RoomName = "Room";
        public const string BackdropName = "Backdrop";
        public const string TileNamePrefix = "Tile";
        public const string PickupNamePrefix = "Pickup";
        public const string SavePointNamePrefix = "SavePoint";
        public const string EnemyNamePrefix = "Enemy";
        public const string ShotNamePrefix = "Shot";
        public const string PlayerName = "Player";
        public const string AttackName = "Attack";
        public const string BodyName = "Body";
        public const string ShapeName = "Shape";
        public const string FacingName = "Facing";

        // 奥行きは重なりの順だけを決める。カメラに近い (小さい) ほど手前に描かれる。
        public const float BackdropDepth = 1f;
        public const float AttackDepth = -0.5f;
        public const float ShotDepth = -0.4f;

        // 仮の形の奥行きと、マスに対する割合の大きさ。差し替えたプレハブには使わない。
        public const float ActorThickness = 0.6f;
        public const float BackdropThickness = 0.1f;
        public const float PlatformThickness = 0.2f;
        public const float SpikeSize = 0.7f;
        public const float PickupSize = 0.5f;
        public const float SavePointWidth = 0.4f;
        public const float SavePointHeight = 1.2f;

        // 仮の形 (StandInShapes) の色。差し替えたプレハブには付けない。
        public static readonly Color BackdropColor = new Color(0.12f, 0.13f, 0.18f);
        public static readonly Color SolidColor = new Color(0.4f, 0.42f, 0.48f);
        public static readonly Color PlatformColor = new Color(0.6f, 0.5f, 0.35f);
        public static readonly Color SpikeColor = new Color(0.85f, 0.25f, 0.25f);
        public static readonly Color PlayerColor = new Color(0.2f, 0.55f, 0.95f);
        public static readonly Color DashColor = new Color(0.7f, 0.9f, 1f);
        public static readonly Color EnemyColor = new Color(0.85f, 0.35f, 0.25f);
        public static readonly Color PickupColor = new Color(1f, 0.85f, 0.25f);
        public static readonly Color SavePointColor = new Color(0.45f, 0.75f, 0.5f);
        public static readonly Color SavedColor = new Color(0.4f, 1f, 0.55f);
        public static readonly Color ShotColor = new Color(1f, 0.5f, 0.65f);
        public static readonly Color AttackColor = new Color(1f, 1f, 1f);
        public static readonly Color FacingColor = new Color(1f, 1f, 1f);

        private readonly List<Transform> _tiles = new List<Transform>();
        private readonly List<Transform> _pickups = new List<Transform>();
        private readonly List<Transform> _savePoints = new List<Transform>();
        private readonly List<StandInTint> _savePointTints = new List<StandInTint>();
        private readonly List<Transform> _enemies = new List<Transform>();
        private readonly List<Transform> _enemyBodies = new List<Transform>();
        private readonly List<Enemy> _boundEnemies = new List<Enemy>();
        private readonly List<SpriteFlipbook> _enemyFlipbooks = new List<SpriteFlipbook>();
        private readonly List<Transform> _shots = new List<Transform>();

        private Look _look;
        private Game _game;
        private RoomSpec _room;
        private Transform _roomRoot;
        private Transform _backdrop;
        private Transform _player;
        private Transform _playerBody;
        private StandInTint _playerTint;
        private SpriteFlipbook _playerFlipbook;
        private Transform _attack;

        public Game Game => _game;

        public RoomSpec Room => _room;

        public Transform Backdrop => _backdrop;

        public IReadOnlyList<Transform> Tiles => _tiles;

        public IReadOnlyList<Transform> Pickups => _pickups;

        public IReadOnlyList<Transform> SavePoints => _savePoints;

        public IReadOnlyList<Transform> Enemies => _enemies;

        public IReadOnlyList<Transform> Shots => _shots;

        public Transform Player => _player;

        public Transform PlayerBody => _playerBody;

        // 自機の差し替えに付いた SpriteFlipbook。仮の形や、付いていない差し替えなら null。
        public SpriteFlipbook PlayerFlipbook => _playerFlipbook;

        // Enemies と同じ並び。SpriteFlipbook の付いていない敵の欄は null。
        public IReadOnlyList<SpriteFlipbook> EnemyFlipbooks => _enemyFlipbooks;

        public Transform Attack => _attack;

        public static Stage Create(Game game, Look look)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            var stage = new GameObject(StageName).AddComponent<Stage>();
            stage._look = look ?? new Look();
            stage.Sync(game);
            return stage;
        }

        // 別の Game を渡されたら自機から作り直し、同じ Game でも部屋か敵が入れ替わっていたら部屋を作り直す。
        // 敵まで比べるのは、Continue でセーブした部屋に戻ると、部屋は同じでも敵が作り直されるため。
        public void Sync(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (!ReferenceEquals(game, _game))
            {
                Bind(game);
            }

            if (!Shows(game))
            {
                BuildRoom(game);
            }

            SyncPlayer(game);
            SyncAttack(game);
            SyncEnemies(game);
            SyncPickups(game);
            SyncSavePoints(game);
            SyncShots(game);
        }

        // 今の部屋と敵の並びのまま組んであるか。
        public bool Shows(Game game)
        {
            if (game == null || !ReferenceEquals(game, _game) || !ReferenceEquals(game.Room, _room) || _roomRoot == null
                || _boundEnemies.Count != game.Enemies.Count)
            {
                return false;
            }

            for (var i = 0; i < _boundEnemies.Count; i++)
            {
                if (!ReferenceEquals(_boundEnemies[i], game.Enemies[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private void Bind(Game game)
        {
            _look ??= new Look();
            _game = game;
            _room = null;
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;

            Remove(_player);
            Remove(_attack);
            foreach (var shot in _shots)
            {
                Remove(shot);
            }

            _shots.Clear();
            var spec = game.Spec;
            var material = _look.Material.Asset;
            _player = Actor(PlayerName, transform, _look.Player.Asset, spec.BodyWidth, spec.BodyHeight, PlayerColor, material, out _playerTint, out _playerBody);
            _playerFlipbook = FlipbookOf(_playerBody);
            _attack = Piece(AttackName, transform, _look.Attack.Asset, new Vector3(1f, 1f, BackdropThickness), AttackColor, material, out _, out _);
            _attack.gameObject.SetActive(false);
        }

        private void BuildRoom(Game game)
        {
            Remove(_roomRoot);
            _tiles.Clear();
            _pickups.Clear();
            _savePoints.Clear();
            _savePointTints.Clear();
            _enemies.Clear();
            _enemyBodies.Clear();
            _enemyFlipbooks.Clear();
            _boundEnemies.Clear();

            var room = game.Room;
            var grid = game.Grid;
            var size = grid.TileSize;
            var material = _look.Material.Asset;
            _room = room;
            _roomRoot = new GameObject(RoomName).transform;
            _roomRoot.SetParent(transform, false);

            _backdrop = Piece(BackdropName, _roomRoot, _look.Prefab(room.VisualId), new Vector3(1f, 1f, BackdropThickness), BackdropColor, material, out _, out _);
            _backdrop.localPosition = new Vector3(grid.Width / 2f, grid.Height / 2f, BackdropDepth);
            _backdrop.localScale = new Vector3(grid.Width, grid.Height, 1f);

            for (var row = 0; row < grid.Rows; row++)
            {
                for (var column = 0; column < grid.Columns; column++)
                {
                    var tile = grid[column, row];
                    if (tile == Tile.Empty)
                    {
                        continue;
                    }

                    var piece = TilePiece(TileNamePrefix + column + "_" + row, tile, material);
                    piece.localPosition = new Vector3((column + 0.5f) * size, (row + 0.5f) * size, 0f);
                    piece.localScale = Vector3.one * size;
                    _tiles.Add(piece);
                }
            }

            for (var i = 0; i < room.Pickups.Count; i++)
            {
                var pickup = room.Pickups[i];
                var prefab = _look.Prefab(game.Content.Abilities.Find(pickup.Ability)?.VisualId);
                var piece = Piece(PickupNamePrefix + i, _roomRoot, prefab, Vector3.one * PickupSize, PickupColor, material, out _, out var body);
                if (prefab == null)
                {
                    // 箱のままだと床のマスと見分けにくいので、ひし形に立てる。
                    body.localRotation = Quaternion.Euler(0f, 0f, 45f);
                }

                var cell = pickup.At.Cell(size);
                piece.localPosition = cell.Center.ToUnity();
                piece.localScale = Vector3.one * size;
                _pickups.Add(piece);
            }

            for (var i = 0; i < room.SavePoints.Count; i++)
            {
                var point = room.SavePoints[i];
                var piece = Footed(
                    SavePointNamePrefix + i, _roomRoot, _look.SavePoint.Asset, SavePointWidth * size, SavePointHeight * size, SavePointColor, material, out var tint);
                piece.localPosition = point.At.Feet(size).ToUnity();
                _savePoints.Add(piece);
                _savePointTints.Add(tint);
            }

            foreach (var enemy in game.Enemies)
            {
                var kind = enemy.Spec;
                var piece = Actor(EnemyNamePrefix + enemy.Index, _roomRoot, _look.Prefab(kind.VisualId), kind.Width, kind.Height, EnemyColor, material, out _, out var body);
                _enemies.Add(piece);
                _enemyBodies.Add(body);
                _enemyFlipbooks.Add(FlipbookOf(body));
                _boundEnemies.Add(enemy);
            }
        }

        private void SyncPlayer(Game game)
        {
            var player = game.Player;
            PlaceActor(_player, player.Body.Feet, player.Facing);
            if (_playerBody != null)
            {
                var shown = game.Invulnerability.IsShown;
                _playerBody.gameObject.SetActive(shown);

                // 切れた GameObject では SpriteFlipbook の Update が回らず秒が止まるので、点滅で隠れている間はここで進める。
                if (!shown && _playerFlipbook != null)
                {
                    _playerFlipbook.Advance(Time.deltaTime);
                }
            }

            if (_playerTint != null)
            {
                _playerTint.Color = player.Dashing ? DashColor : PlayerColor;
            }

            PlayState(_playerFlipbook, game.Spec.FlipbookStates, ActorStates.Of(game));
        }

        private void SyncAttack(Game game)
        {
            var hit = game.AttackBox;
            _attack.gameObject.SetActive(hit.HasValue);
            if (hit.HasValue)
            {
                var box = hit.Value;
                _attack.localPosition = AtDepth(box.Center, AttackDepth);
                _attack.localScale = new Vector3(box.Width, box.Height, 1f);
            }
        }

        private void SyncEnemies(Game game)
        {
            var states = game.Spec.FlipbookStates;
            for (var i = 0; i < _enemies.Count && i < game.Enemies.Count; i++)
            {
                var enemy = game.Enemies[i];
                var flipbook = _enemyFlipbooks[i];
                var played = PlayState(flipbook, states, ActorStates.Of(enemy));

                // 倒れた敵は消すが、やられのクリップを流せる差し替えだけは流し終えるまで残す。
                var shown = !enemy.IsDead || (played && flipbook.Frame >= 0 && !flipbook.IsDone);
                _enemies[i].gameObject.SetActive(shown);
                if (shown)
                {
                    PlaceActor(_enemies[i], enemy.Body.Feet, enemy.Facing);
                }
            }
        }

        private void SyncPickups(Game game)
        {
            for (var i = 0; i < _pickups.Count && i < _room.Pickups.Count; i++)
            {
                _pickups[i].gameObject.SetActive(!game.IsTaken(_room.Pickups[i].Id));
            }
        }

        private void SyncSavePoints(Game game)
        {
            var saved = game.LastSave;
            for (var i = 0; i < _savePointTints.Count && i < _room.SavePoints.Count; i++)
            {
                if (_savePointTints[i] == null)
                {
                    continue;
                }

                var current = saved != null
                    && string.Equals(saved.Room, _room.Id, StringComparison.Ordinal)
                    && string.Equals(saved.SavePoint, _room.SavePoints[i].Id, StringComparison.Ordinal);
                _savePointTints[i].Color = current ? SavedColor : SavePointColor;
            }
        }

        // 弾は撃つたびに作らず、数が足りなくなったときだけ足して使い回す。
        private void SyncShots(Game game)
        {
            var shots = game.Shots;
            while (_shots.Count < shots.Count)
            {
                _shots.Add(Piece(ShotNamePrefix + _shots.Count, transform, _look.Shot.Asset, Vector3.one, ShotColor, _look.Material.Asset, out _, out _));
            }

            for (var i = 0; i < _shots.Count; i++)
            {
                var active = i < shots.Count;
                _shots[i].gameObject.SetActive(active);
                if (active)
                {
                    _shots[i].localPosition = AtDepth(shots[i].Center, ShotDepth);
                    _shots[i].localScale = Vector3.one * shots[i].From.ShotSize;
                }
            }
        }

        private Transform TilePiece(string name, Tile tile, Material material)
        {
            var prefab = _look.TilePrefab(tile);
            switch (tile)
            {
                case Tile.Platform:
                    var platform = Piece(name, _roomRoot, prefab, new Vector3(1f, PlatformThickness, 1f), PlatformColor, material, out _, out var body);
                    if (prefab == null)
                    {
                        // すり抜け床は上から乗るので、仮の形はマスの上の辺にそろえる。
                        body.localPosition = new Vector3(0f, (1f - PlatformThickness) / 2f, 0f);
                    }

                    return platform;
                case Tile.Spike:
                    return Piece(name, _roomRoot, prefab, Vector3.one * SpikeSize, SpikeColor, material, out _, out _);
                default:
                    return Piece(name, _roomRoot, prefab, Vector3.one, SolidColor, material, out _, out _);
            }
        }

        private static void PlaceActor(Transform piece, System.Numerics.Vector2 feet, int facing)
        {
            piece.localPosition = feet.ToUnity();
            piece.localRotation = facing < 0 ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
        }

        // 表に無い状態では Play を呼ばず、流しているクリップのままにする。
        private static bool PlayState(SpriteFlipbook flipbook, FlipbookStateMap states, string state)
        {
            if (flipbook == null)
            {
                return false;
            }

            var clipId = ActorStates.ClipFor(states, state);
            return clipId.Length > 0 && flipbook.Play(clipId);
        }

        // 仮の形には SpriteFlipbook を付けないので、差し替えの prefab に付いているときだけ見つかる。
        private static SpriteFlipbook FlipbookOf(Transform body)
        {
            return body != null ? body.GetComponentInChildren<SpriteFlipbook>(true) : null;
        }

        private static Vector3 AtDepth(System.Numerics.Vector2 at, float depth)
        {
            var flat = at.ToUnity();
            return new Vector3(flat.x, flat.y, depth);
        }

        // 中心を原点にした 1 x 1 x 1 の差し替えか、standIn の大きさの仮の箱を Body として持つ根。大きさと位置は根で決める。
        // body は作った Body。名前で探し直さないのは、名前を変えたときに黙って見つからなくなるため。
        private static Transform Piece(
            string name, Transform parent, GameObject prefab, Vector3 standIn, Color color, Material material, out StandInTint tint, out Transform body)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            if (prefab != null)
            {
                body = Swap(prefab, root);
                tint = null;
                return root;
            }

            var shape = StandInShapes.Box(BodyName, root, standIn, color, material);
            body = shape.transform;
            tint = shape.GetComponent<StandInTint>();
            return root;
        }

        private static Transform Swap(GameObject prefab, Transform root)
        {
            var body = Object.Instantiate(prefab, root, false);
            body.name = BodyName;
            return body.transform;
        }

        // 足元を原点にした差し替えか、width x height の仮の箱を Body として持つ根。
        private static Transform Footed(string name, Transform parent, GameObject prefab, float width, float height, Color color, Material material, out StandInTint tint)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            if (prefab != null)
            {
                Swap(prefab, root);
                tint = null;
                return root;
            }

            var body = StandInShapes.Box(BodyName, root, new Vector3(width, height, ActorThickness), color, material);
            body.transform.localPosition = new Vector3(0f, height / 2f, 0f);
            tint = body.GetComponent<StandInTint>();
            return root;
        }

        // 点滅で Body ごと隠せるよう、仮の形は体と向きの印を Body の下にまとめる。
        private static Transform Actor(
            string name, Transform parent, GameObject prefab, float width, float height, Color color, Material material, out StandInTint tint, out Transform body)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            if (prefab != null)
            {
                body = Swap(prefab, root);
                tint = null;
                return root;
            }

            body = new GameObject(BodyName).transform;
            body.SetParent(root, false);
            var shape = StandInShapes.Box(ShapeName, body, new Vector3(width, height, ActorThickness), color, material);
            shape.transform.localPosition = new Vector3(0f, height / 2f, 0f);
            tint = shape.GetComponent<StandInTint>();

            // 箱だけでは左右のどちらを向いているか分からないので、前に小さな印を付ける。
            var nose = StandInShapes.Box(FacingName, body, new Vector3(width * 0.3f, width * 0.3f, ActorThickness * 1.1f), FacingColor, material);
            nose.transform.localPosition = new Vector3(width / 2f, height * 0.75f, 0f);
            return root;
        }

        private static void Remove(Transform piece)
        {
            if (piece == null)
            {
                return;
            }

            // Destroy はフレームの終わりまで残すので、組み直した部屋と重ねて見せないよう先に隠す。
            piece.gameObject.SetActive(false);
            UnityObjects.DestroySafely(piece.gameObject);
        }
    }
}
