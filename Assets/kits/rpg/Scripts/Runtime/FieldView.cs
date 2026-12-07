using System;
using System.Collections.Generic;
using GameKit.Runtime;
using Rpg.Core;
using UnityEngine;

namespace Rpg.Runtime
{
    // 今のマップの地形・置物・宝箱・NPC・プレイヤーを並べる。マスの (x, y) を (x, -y) に置き、正投影のカメラで -z の側から見る。
    // 進行 (Field) はマスを 1 度に移るので、ここでは前のマスから次のマスへ歩く間の位置だけを受け持つ。
    // 奥行きで重なりを決めるのは、Sprite と仮の形 (メッシュ) が混ざっても同じ順に重なるようにするため。
    [DisallowMultipleComponent]
    public sealed class FieldView : MonoBehaviour
    {
        public const string MapName = "Map";
        public const string PlayerName = "Player";
        public const string NpcNamePrefix = "Npc ";
        public const string StandInSuffix = " (stand-in)";

        // 見た目の Id を書いていない仲間の仮の形の色の種。前の版は GameObject の名前を種にしていたので、同じ文字にして色を変えない。
        public const string PlayerStandInId = "Player";

        public const float TileDepth = 0.5f;
        public const float ThingDepth = 0.25f;
        public const float WalkerDepth = 0f;
        public const float CameraDistance = 10f;

        // 仮の形の板の厚さ。カメラから見えない向きなので薄ければよい。
        public const float StandInThickness = 0.01f;
        public const float StandInWalkerRadius = 0.3f;
        public const float StandInWalkerHeight = 0.8f;
        public const float StandInFaceSize = 0.2f;
        public const float StandInThingSize = 0.5f;
        public const float StandInChestWidth = 0.7f;
        public const float StandInChestHeight = 0.5f;

        private readonly Dictionary<long, GameObject> _tiles = new Dictionary<long, GameObject>();
        private readonly Dictionary<string, GameObject> _things = new Dictionary<string, GameObject>(StringComparer.Ordinal);
        private readonly Dictionary<string, GameObject> _chests = new Dictionary<string, GameObject>(StringComparer.Ordinal);
        private readonly Dictionary<string, Walker> _npcs = new Dictionary<string, Walker>(StringComparer.Ordinal);
        private Look _look = new Look();
        private GameObject _map;
        private Walker _player;

        public Look Look => _look;

        // 並べているマップ。並べていなければ空
        public string MapId { get; private set; } = string.Empty;

        public GameObject Map => _map;

        public GameObject Player => _player?.Root;

        public FieldDirection PlayerFacing => _player != null ? _player.Facing : FieldDirection.Down;

        public bool IsPlayerWalking => _player != null && _player.IsWalking;

        // プレイヤーの今の位置 (ワールド)。歩いている間はマスの間を動く。並べていなければこの GameObject の位置
        public Vector3 PlayerPosition => _player != null ? _player.Root.transform.position : transform.position;

        public int TileCount => _tiles.Count;

        public static FieldView Create(Transform parent, Look look)
        {
            var view = new GameObject("FieldView").AddComponent<FieldView>();
            view.transform.SetParent(parent, false);
            view.Use(look);
            return view;
        }

        // 次に Show するときから効く。
        public void Use(Look look)
        {
            _look = look ?? throw new ArgumentNullException(nameof(look));
        }

        public void Aim(Camera camera)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            camera.orthographic = true;
            camera.orthographicSize = _look.ViewHeight * _look.CellSize / 2f;
            camera.transform.rotation = Quaternion.identity;
        }

        // マスの中心の位置 (この GameObject から見た位置)
        public Vector3 CellPosition(int x, int y, float depth = WalkerDepth)
        {
            var size = _look.CellSize;
            return new Vector3(x * size, -y * size, depth);
        }

        public GameObject TileAt(int x, int y) => _tiles.TryGetValue(Key(x, y), out var tile) ? tile : null;

        public GameObject FindThing(string id) => id != null && _things.TryGetValue(id, out var thing) ? thing : null;

        public GameObject FindChest(string id) => id != null && _chests.TryGetValue(id, out var chest) ? chest : null;

        public GameObject FindNpc(string id) => id != null && _npcs.TryGetValue(id, out var npc) ? npc.Root : null;

        public FieldDirection NpcFacing(string id) => id != null && _npcs.TryGetValue(id, out var npc) ? npc.Facing : FieldDirection.Down;

        public bool IsNpcWalking(string id) => id != null && _npcs.TryGetValue(id, out var npc) && npc.IsWalking;

        // 今のマップを並べ直す。playerVisualId は先頭の仲間の MemberSpec.VisualId。マップに地形が無ければ何も並べない。
        public void Show(Field field, string playerVisualId)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            Clear();
            var map = field.Map;
            if (map == null)
            {
                return;
            }

            MapId = map.Id;
            _map = new GameObject(MapName + " " + map.Id);
            _map.transform.SetParent(transform, false);

            for (var y = 0; y < map.Height; y++)
            {
                for (var x = 0; x < map.Width; x++)
                {
                    var tile = map.TileAt(x, y);
                    if (tile != null)
                    {
                        _tiles[Key(x, y)] = BuildTile(tile, x, y);
                    }
                }
            }

            foreach (var thing in map.Things)
            {
                _things[thing.Id] = BuildThing(thing);
            }

            foreach (var chest in map.Chests)
            {
                ShowChest(chest, field.IsOpened(chest));
            }

            foreach (var npc in field.Npcs)
            {
                var walker = new Walker(this, NpcNamePrefix + npc.Id, NpcStandInId(npc.Id), npc.Spec.VisualId, npc.Facing);
                walker.Place(CellPosition(npc.X, npc.Y));
                _npcs[npc.Id] = walker;
            }

            _player = new Walker(this, PlayerName, PlayerStandInId, playerVisualId ?? string.Empty, field.Facing);
            _player.Place(CellPosition(field.X, field.Y));
        }

        public void Clear()
        {
            _tiles.Clear();
            _things.Clear();
            _chests.Clear();
            _npcs.Clear();
            _player = null;
            MapId = string.Empty;
            UnityObjects.DestroySafely(_map);
            _map = null;
        }

        // 隣のマスなら Look.WalkSeconds をかけて歩き、離れたマス (スクリプトで飛ばした先など) へはすぐに置く。
        public void WalkPlayer(int x, int y)
        {
            _player?.WalkTo(CellPosition(x, y), _look.WalkSeconds, _look.CellSize);
        }

        public void PlacePlayer(int x, int y)
        {
            _player?.Place(CellPosition(x, y));
        }

        public void FacePlayer(FieldDirection facing)
        {
            _player?.Face(facing);
        }

        // NPC の一歩は進行の歩く間隔より長くかけない。かけると次の一歩が来たときに前の一歩を歩き終えていないため。
        public void ShowNpc(FieldNpc npc)
        {
            if (npc == null)
            {
                throw new ArgumentNullException(nameof(npc));
            }

            if (!_npcs.TryGetValue(npc.Id, out var walker))
            {
                return;
            }

            walker.Face(npc.Facing);
            var seconds = npc.Spec.Route.Count > 0 ? Mathf.Min(_look.WalkSeconds, npc.Spec.StepSeconds) : _look.WalkSeconds;
            walker.WalkTo(CellPosition(npc.X, npc.Y), seconds, _look.CellSize);
        }

        public void ShowChest(FieldChestSpec chest, bool opened)
        {
            if (chest == null)
            {
                throw new ArgumentNullException(nameof(chest));
            }

            if (_map == null)
            {
                return;
            }

            if (_chests.TryGetValue(chest.Id, out var old))
            {
                UnityObjects.DestroySafely(old);
            }

            var name = "Chest " + chest.Id + (opened ? " (opened)" : string.Empty);
            var size = _look.CellSize;
            var sprite = _look.ChestSprite(chest.VisualId, opened);
            var shape = sprite != null
                ? SpriteShape(name, _map.transform, sprite, 1, size)
                : StandInShapes.Box(
                    name + StandInSuffix,
                    _map.transform,
                    new Vector3(size * StandInChestWidth, size * StandInChestHeight * (opened ? 0.5f : 1f), StandInThickness),
                    StandInColor(IdOr(chest.VisualId, "chest"), 0.6f, opened ? 0.35f : 0.8f),
                    ShapeMaterial());
            shape.transform.localPosition = CellPosition(chest.X, chest.Y, ThingDepth);
            _chests[chest.Id] = shape;
        }

        // 1 フレーム分の歩きを進める。Time を読まずに経過秒を受けるのは、EditMode のテストからも同じ手順で進めるため。
        public void Animate(float deltaSeconds)
        {
            if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds) || deltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            _player?.Animate(deltaSeconds);
            foreach (var npc in _npcs.Values)
            {
                npc.Animate(deltaSeconds);
            }
        }

        // 同じ Id には毎回同じ色を付け、地形や人が替わったことが仮の形でも分かるようにする。
        public static Color StandInColor(string id, float saturation, float value)
        {
            return Color.HSVToRGB((StandInHash(id) % 360u) / 360f, saturation, value);
        }

        // 見た目の Id を書いていない NPC の仮の形の色の種。前の版は GameObject の名前を種にしていたので、同じ文字にして色を変えない。
        public static string NpcStandInId(string npcId) => NpcNamePrefix + npcId;

        // 仲間や NPC の仮の形に付ける色。visualId を書いていれば見た目で、無ければ standInId で決める。
        public static Color WalkerStandInColor(string visualId, string standInId) => StandInColor(IdOr(visualId, standInId), 0.55f, 0.9f);

        private static long Key(int x, int y) => ((long)y << 32) | (uint)x;

        private static string IdOr(string visualId, string fallback) => string.IsNullOrEmpty(visualId) ? fallback : visualId;

        // string.GetHashCode を使わないのは、実行ごとに値が変わる実装があり、Play のたびに色が替わるため。
        private static uint StandInHash(string id)
        {
            var hash = 2166136261u;
            foreach (var c in id ?? string.Empty)
            {
                hash = (hash ^ c) * 16777619u;
            }

            return hash;
        }

        // Sprite の横幅を width に合わせる。
        private static GameObject SpriteShape(string name, Transform parent, Sprite sprite, int order, float width)
        {
            var shape = new GameObject(name);
            shape.transform.SetParent(parent, false);
            var renderer = shape.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            var scale = width / Mathf.Max(sprite.bounds.size.x, 1e-4f);
            shape.transform.localScale = new Vector3(scale, scale, 1f);
            return shape;
        }

        private GameObject BuildTile(FieldTileSpec tile, int x, int y)
        {
            var name = "Tile " + x + "," + y;
            var size = _look.CellSize;
            var sprite = _look.TileSprite(tile.VisualId);

            // 地形の見た目が無いときは記号で色を分け、通れない地形を暗くして壁が見分けられるようにする。
            var shape = sprite != null
                ? SpriteShape(name, _map.transform, sprite, 0, size)
                : StandInShapes.Box(
                    name + StandInSuffix,
                    _map.transform,
                    new Vector3(size, size, StandInThickness),
                    StandInColor(IdOr(tile.VisualId, tile.Symbol.ToString()), 0.35f, tile.Passable ? 0.8f : 0.3f),
                    ShapeMaterial());
            shape.transform.localPosition = CellPosition(x, y, TileDepth);
            return shape;
        }

        private GameObject BuildThing(FieldThingSpec thing)
        {
            var name = "Thing " + thing.Id;
            var size = _look.CellSize;
            var sprite = _look.ThingSprite(thing.VisualId);
            var shape = sprite != null
                ? SpriteShape(name, _map.transform, sprite, 1, size)
                : StandInShapes.Box(
                    name + StandInSuffix,
                    _map.transform,
                    new Vector3(size * StandInThingSize, size * StandInThingSize, StandInThickness),
                    StandInColor(IdOr(thing.VisualId, thing.Id), 0.5f, 0.9f),
                    ShapeMaterial());
            shape.transform.localPosition = CellPosition(thing.X, thing.Y, ThingDepth);
            return shape;
        }

        private Material ShapeMaterial()
        {
            return _look.Material.Resolve(StandInShapes.FallbackMaterial);
        }

        // 仲間と NPC の歩く姿。向きが替わったら姿を作り直し、マスの間を歩く間の位置を持つ。
        private sealed class Walker
        {
            private readonly FieldView _view;
            private readonly string _visualId;
            private readonly string _standInId;
            private GameObject _body;
            private Vector3 _from;
            private Vector3 _to;
            private float _elapsed;
            private float _seconds;

            public Walker(FieldView view, string name, string standInId, string visualId, FieldDirection facing)
            {
                _view = view;
                _visualId = visualId;
                _standInId = standInId;
                Root = new GameObject(name);
                Root.transform.SetParent(view._map.transform, false);
                Facing = facing;
                Build();
            }

            public GameObject Root { get; }

            public FieldDirection Facing { get; private set; }

            public bool IsWalking { get; private set; }

            public void Place(Vector3 position)
            {
                IsWalking = false;
                _from = position;
                _to = position;
                Root.transform.localPosition = position;
            }

            public void WalkTo(Vector3 position, float seconds, float cellSize)
            {
                var current = Root.transform.localPosition;
                if ((position - _to).sqrMagnitude < 1e-8f)
                {
                    return;
                }

                // 1 マスより離れた先へ歩かせると壁をすり抜けて見えるので、すぐに置く。
                if (seconds <= 0f || (position - current).sqrMagnitude > (cellSize * cellSize * 1.0001f) + 1e-6f)
                {
                    Place(position);
                    return;
                }

                _from = current;
                _to = position;
                _elapsed = 0f;
                _seconds = seconds;
                IsWalking = true;
            }

            public void Face(FieldDirection facing)
            {
                if (facing == Facing && _body != null)
                {
                    return;
                }

                Facing = facing;
                Build();
            }

            public void Animate(float deltaSeconds)
            {
                if (!IsWalking)
                {
                    return;
                }

                _elapsed += deltaSeconds;
                var t = Mathf.Clamp01(_elapsed / _seconds);
                Root.transform.localPosition = Vector3.Lerp(_from, _to, t);
                if (t >= 1f)
                {
                    IsWalking = false;
                }
            }

            private void Build()
            {
                UnityObjects.DestroySafely(_body);
                var look = _view._look;
                var size = look.CellSize;
                var sprite = look.WalkerSprite(_visualId, Facing);
                if (sprite != null)
                {
                    // 歩く姿は足元を原点にした絵なので、マスの下の辺に足を置く。
                    _body = SpriteShape(Root.name + " " + Facing, Root.transform, sprite, 2, size);
                    _body.transform.localPosition = new Vector3(0f, -size / 2f, 0f);
                    return;
                }

                // 仮の形は体と、向いている側に寄せた顔の箱で向きを見せる。
                var color = WalkerStandInColor(_visualId, _standInId);
                _body = new GameObject(Root.name + " " + Facing + StandInSuffix);
                _body.transform.SetParent(Root.transform, false);
                StandInShapes.Capsule("Body", _body.transform, size * StandInWalkerRadius, size * StandInWalkerHeight, color, _view.ShapeMaterial());
                var face = StandInShapes.Box(
                    "Face", _body.transform, Vector3.one * (size * StandInFaceSize), Color.Lerp(color, Color.white, 0.6f), _view.ShapeMaterial());
                var dx = FieldDirections.Dx(Facing);
                var dy = -FieldDirections.Dy(Facing);
                face.transform.localPosition = new Vector3(dx * size * StandInWalkerRadius, dy * size * StandInWalkerRadius, -size * StandInWalkerRadius);
            }
        }
    }
}
