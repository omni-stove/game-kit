using System;
using System.Collections.Generic;
using System.Globalization;
using GameKit.Core;
using GameKit.Navigation;
using GameKit.Runtime;
using Tactics.Core;
using UnityEngine;

namespace Tactics.Runtime
{
    // 当たり (Collider) を持たせないのは、マスとユニットの位置の正本を Game の 1 か所にし、カーソルもマスの数で動かすため。
    // 盤の中心を原点に置き、地図の rows の 1 行目を奥 (+z)、行の左端を左 (-x) にする。JSON の見た目と上から見た盤の向きをそろえるため。
    public sealed class BoardStage : MonoBehaviour
    {
        public const string StageName = "Stage";
        public const string TileNamePrefix = "Tile";
        public const string UnitNamePrefix = "Unit";
        public const string MoveHighlightNamePrefix = "Move";
        public const string AttackHighlightNamePrefix = "Attack";
        public const string CursorName = "Cursor";
        public const string BodyName = "Body";
        public const string BarName = HealthBars.BarName;

        // ハイライトとカーソルは 1 x 1 の板の割合で書き、根をマスの大きさに伸ばす。
        public const float HighlightInset = 0.9f;
        public const float HighlightHeight = 0.02f;
        public const float CursorEdge = 0.08f;
        public const float CursorHeight = 0.04f;

        // 仮の形 (StandInShapes) の色。差し替えたプレハブには付けない。
        // 地形の色は terrain の並びの順に割り当て、並びが色の数より長ければ初めから繰り返す。
        public static readonly IReadOnlyList<Color> TerrainColors = Array.AsReadOnly(new[]
        {
            new Color(0.55f, 0.75f, 0.4f),
            new Color(0.2f, 0.45f, 0.22f),
            new Color(0.55f, 0.45f, 0.35f),
            new Color(0.25f, 0.45f, 0.85f),
            new Color(0.35f, 0.35f, 0.38f),
            new Color(0.85f, 0.8f, 0.55f),
            new Color(0.6f, 0.3f, 0.6f),
            new Color(0.9f, 0.9f, 0.95f),
        });

        public static readonly Color PlayerColor = new Color(0.2f, 0.5f, 0.95f);
        public static readonly Color PlayerActedColor = new Color(0.35f, 0.42f, 0.55f);
        public static readonly Color EnemyColor = new Color(0.9f, 0.28f, 0.22f);
        public static readonly Color EnemyActedColor = new Color(0.55f, 0.36f, 0.34f);
        public static readonly Color BarColor = HealthBars.StandInColor;
        public static readonly Color MoveColor = new Color(0.3f, 0.6f, 1f);
        public static readonly Color AttackColor = new Color(1f, 0.35f, 0.3f);
        public static readonly Color CursorColor = new Color(1f, 0.9f, 0.3f);

        // 行ごとに左から並べる (添え字は y * 幅 + x)。
        [SerializeField]
        private List<Transform> _tiles = new List<Transform>();

        [SerializeField]
        private List<string> _tileVisuals = new List<string>();

        // 差し替えたプレハブには色を付けないので、仮の形のときだけ入り、ほかは空のまま残る。
        [SerializeField]
        private List<StandInTint> _tileTints = new List<StandInTint>();

        // 地図の units と同じ順 (Unit.Index)。
        [SerializeField]
        private List<Transform> _units = new List<Transform>();

        [SerializeField]
        private List<Transform> _unitBars = new List<Transform>();

        [SerializeField]
        private List<string> _unitVisuals = new List<string>();

        [SerializeField]
        private List<StandInTint> _unitTints = new List<StandInTint>();

        [SerializeField]
        private List<Transform> _moveHighlights = new List<Transform>();

        [SerializeField]
        private List<Transform> _attackHighlights = new List<Transform>();

        [SerializeField]
        private Transform _cursor;

        // ハイライトは見せるマスの数だけ後から足すので、作るときの見た目を控えておく。
        [SerializeField]
        private Look _look;

        [SerializeField]
        private int _width;

        [SerializeField]
        private int _height;

        // ユニットの体の大きさは作るときに一度だけ決まるので、組んだときの値を控えて Fits で比べる。
        [SerializeField]
        private string _shape;

        [SerializeField]
        private float _cellSize = RulesSpec.DefaultCellSize;

        [SerializeField]
        private float _cellThickness = RulesSpec.DefaultCellThickness;

        [SerializeField]
        private float _moveSpeed = RulesSpec.DefaultUnitMoveSpeed;

        [SerializeField]
        private float _moveLift = RulesSpec.DefaultMoveHighlightLift;

        [SerializeField]
        private float _attackLift = RulesSpec.DefaultAttackHighlightLift;

        [SerializeField]
        private float _cursorLift = RulesSpec.DefaultCursorLift;

        // 歩きは遊んでいる間だけの状態なので、シーンには書き出さない。
        private int _walker;
        private List<Cell> _walkPath;
        private float _walkLength;
        private float _walked;

        public IReadOnlyList<Transform> Tiles => _tiles;

        public IReadOnlyList<Transform> Units => _units;

        public IReadOnlyList<Transform> MoveHighlights => _moveHighlights;

        public IReadOnlyList<Transform> AttackHighlights => _attackHighlights;

        public Transform Cursor => _cursor;

        public int Width => _width;

        public int Height => _height;

        public bool IsAnimating => _walkPath != null;

        public static BoardStage Create(Game game, Look look)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            look ??= new Look();
            var material = look.Material.Asset;
            var root = new GameObject(StageName);
            var stage = root.AddComponent<BoardStage>();
            stage._look = look;
            var board = game.Board;
            stage._width = board.Width;
            stage._height = board.Height;

            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    var terrain = board.TerrainAt(new Cell(x, y));
                    var tileName = TileNamePrefix + Text(x) + "_" + Text(y);
                    stage._tiles.Add(Tile(tileName, root.transform, look.TilePrefab(terrain.VisualId), TerrainColor(game, terrain), material, out var tint));
                    stage._tileVisuals.Add(terrain.VisualId);
                    stage._tileTints.Add(tint);
                }
            }

            var rules = game.Rules;
            foreach (var unit in game.Units)
            {
                var piece = Actor(
                    UnitNamePrefix + Text(unit.Index), root.transform, look.UnitPrefab(unit.Kind.VisualId),
                    rules.UnitRadius, rules.UnitHeight, TeamColor(unit.Team, false), material, out var tint);
                stage._units.Add(piece);
                stage._unitTints.Add(tint);
                stage._unitBars.Add(HealthBars.Create(piece, rules.UnitHeight, rules.HealthBar, look.HealthBar.Asset, BarColor, material));
                stage._unitVisuals.Add(unit.Kind.VisualId);
            }

            stage._cursor = CursorPiece(root.transform, look.Cursor.Asset, material);
            stage._shape = ShapeOf(game);
            stage.Place(game);
            return stage;
        }

        // 地形の Id が terrain の何番目かで色を決める。visualId で決めないのは、visualId を書かない地形どうしも見分けられるようにするため。
        public static Color TerrainColor(Game game, TerrainSpec terrain)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (terrain == null)
            {
                throw new ArgumentNullException(nameof(terrain));
            }

            var kinds = game.Content.Terrain.Terrain;
            for (var i = 0; i < kinds.Count; i++)
            {
                if (string.Equals(kinds[i].Id, terrain.Id, StringComparison.Ordinal))
                {
                    return TerrainColors[i % TerrainColors.Count];
                }
            }

            throw new ArgumentException("terrain '" + terrain.Id + "' is not in this game's terrain", nameof(terrain));
        }

        public static Color TeamColor(Faction team, bool acted)
        {
            switch (team)
            {
                case Faction.Player:
                    return acted ? PlayerActedColor : PlayerColor;
                case Faction.Enemy:
                    return acted ? EnemyActedColor : EnemyColor;
                default:
                    throw new ArgumentOutOfRangeException(nameof(team), team, "unknown team");
            }
        }

        // マスの上の面の中心。ユニットの足元とハイライトの置き場になる。
        public Vector3 CellPosition(Cell cell)
        {
            CheckCell(cell, nameof(cell));
            return new Vector3(
                (cell.X - ((_width - 1) * 0.5f)) * _cellSize,
                0f,
                (((_height - 1) * 0.5f) - cell.Y) * _cellSize);
        }

        public bool Contains(Cell cell)
        {
            return cell.X >= 0 && cell.X < _width && cell.Y >= 0 && cell.Y < _height;
        }

        // 盤の幅と高さ、マスごとの地形の visualId、ユニットの数と並びの visualId、体の大きさが合えば使える。
        // マスの大きさと厚さ、地形とユニットの色は Place と Sync で毎回 JSON から決め直す。
        public bool Fits(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            var board = game.Board;
            var cells = board.Width * board.Height;
            var units = game.Units.Count;
            if (_width != board.Width || _height != board.Height || _cursor == null
                || !AllSet(_tiles, cells) || _tileVisuals == null || _tileVisuals.Count != cells || _tileTints == null || _tileTints.Count != cells
                || !AllSet(_units, units) || !AllSet(_unitBars, units)
                || _unitVisuals == null || _unitVisuals.Count != units || _unitTints == null || _unitTints.Count != units
                || !string.Equals(_shape, ShapeOf(game), StringComparison.Ordinal))
            {
                return false;
            }

            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    var visual = board.TerrainAt(new Cell(x, y)).VisualId;
                    if (!string.Equals(_tileVisuals[(y * board.Width) + x], visual, StringComparison.Ordinal))
                    {
                        return false;
                    }
                }
            }

            for (var i = 0; i < units; i++)
            {
                if (!string.Equals(_unitVisuals[i], game.Units[i].Kind.VisualId, StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return true;
        }

        // 差し替えのプレハブとマテリアルは作るときに一度だけ複製するので、Place では替えられない。
        // シーンを組んだ後に Inspector で Look を変えたときも作り直せるよう、この盤に使う差し替えが look と同じかも見る。
        public bool Fits(Game game, Look look)
        {
            if (!Fits(game))
            {
                return false;
            }

            look ??= new Look();
            var built = _look ?? new Look();
            if (!built.MoveHighlight.Equals(look.MoveHighlight) || !built.AttackHighlight.Equals(look.AttackHighlight)
                || !built.Cursor.Equals(look.Cursor) || !built.HealthBar.Equals(look.HealthBar) || !built.Material.Equals(look.Material))
            {
                return false;
            }

            foreach (var visual in _tileVisuals)
            {
                if (!SamePrefab(built.TilePrefab(visual), look.TilePrefab(visual)))
                {
                    return false;
                }
            }

            foreach (var visual in _unitVisuals)
            {
                if (!SamePrefab(built.UnitPrefab(visual), look.UnitPrefab(visual)))
                {
                    return false;
                }
            }

            return true;
        }

        public void Place(Game game)
        {
            if (!Fits(game))
            {
                throw new InvalidOperationException("the stage was built for another board or other units; build it again for this game");
            }

            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
            var rules = game.Rules;
            _cellSize = rules.CellSize;
            _cellThickness = rules.CellThickness;
            _moveSpeed = rules.UnitMoveSpeed;
            _moveLift = rules.MoveHighlightLift;
            _attackLift = rules.AttackHighlightLift;
            _cursorLift = rules.CursorLift;

            var board = game.Board;
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    var cell = new Cell(x, y);
                    var index = (y * board.Width) + x;
                    var tile = _tiles[index];
                    tile.localPosition = CellPosition(cell) + new Vector3(0f, -_cellThickness * 0.5f, 0f);
                    tile.localRotation = Quaternion.identity;
                    tile.localScale = new Vector3(_cellSize, _cellThickness, _cellSize);
                    tile.gameObject.SetActive(true);
                    if (_tileTints[index] != null)
                    {
                        _tileTints[index].Color = TerrainColor(game, board.TerrainAt(cell));
                    }
                }
            }

            StopAnimating();
            foreach (var unit in _units)
            {
                unit.localRotation = Quaternion.identity;
                unit.gameObject.SetActive(true);
            }

            HideRanges();
            HideCursor();
            Sync(game);
        }

        public void Sync(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            for (var i = 0; i < _units.Count && i < game.Units.Count; i++)
            {
                var unit = game.Units[i];
                var piece = _units[i];
                piece.gameObject.SetActive(!unit.IsDead);
                if (unit.IsDead)
                {
                    if (IsAnimating && _walker == i)
                    {
                        _walkPath = null;
                    }

                    continue;
                }

                if (!(IsAnimating && _walker == i))
                {
                    piece.localPosition = CellPosition(unit.Cell);
                }

                ScaleBar(_unitBars[i], unit.Health);
                if (i < _unitTints.Count && _unitTints[i] != null)
                {
                    _unitTints[i].Color = TeamColor(unit.Team, HasActedThisPhase(game, unit));
                }
            }
        }

        // 行動済みは自分の陣営のフェーズの間だけ色を変える。相手のフェーズの間も残る HasActed で、
        // 敵フェーズの後の自軍フェーズ中に敵がずっと行動済みに見えるのを避けるため。
        public static bool HasActedThisPhase(Game game, Unit unit)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (unit == null)
            {
                throw new ArgumentNullException(nameof(unit));
            }

            if (!game.IsRunning || !unit.HasActed)
            {
                return false;
            }

            return game.Phase == Phase.Player ? unit.Team == Faction.Player : unit.Team == Faction.Enemy;
        }

        // 前の板を全部隠してから cells のマスだけを見せる。空の集まりを渡せば、その種類の板を全部隠す。
        public void ShowRange(Highlight kind, IEnumerable<Cell> cells)
        {
            if (cells == null)
            {
                throw new ArgumentNullException(nameof(cells));
            }

            List<Transform> pool;
            GameObject prefab;
            Color color;
            float lift;
            string prefix;
            var look = _look ?? new Look();
            switch (kind)
            {
                case Highlight.Move:
                    pool = _moveHighlights;
                    prefab = look.MoveHighlight.Asset;
                    color = MoveColor;
                    lift = _moveLift;
                    prefix = MoveHighlightNamePrefix;
                    break;
                case Highlight.Attack:
                    pool = _attackHighlights;
                    prefab = look.AttackHighlight.Asset;
                    color = AttackColor;
                    lift = _attackLift;
                    prefix = AttackHighlightNamePrefix;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "unknown highlight");
            }

            // 1 つでも盤の外があれば何も変えずに断る。途中まで書き換えて、古い範囲と新しい範囲が混ざって見えるのを避けるため。
            var shown = new List<Cell>();
            foreach (var cell in cells)
            {
                CheckCell(cell, nameof(cells));
                shown.Add(cell);
            }

            pool.RemoveAll(piece => piece == null);
            var material = look.Material.Asset;
            while (pool.Count < shown.Count)
            {
                pool.Add(Plate(prefix + Text(pool.Count), transform, prefab, color, material));
            }

            for (var i = 0; i < pool.Count; i++)
            {
                var piece = pool[i];
                if (i >= shown.Count)
                {
                    piece.gameObject.SetActive(false);
                    continue;
                }

                PlaceOnCell(piece, shown[i], lift);
                piece.gameObject.SetActive(true);
            }
        }

        public void HideRange(Highlight kind)
        {
            ShowRange(kind, Array.Empty<Cell>());
        }

        public void HideRanges()
        {
            HideRange(Highlight.Move);
            HideRange(Highlight.Attack);
        }

        public void ShowCursor(Cell cell)
        {
            CheckCell(cell, nameof(cell));
            PlaceOnCell(_cursor, cell, _cursorLift);
            _cursor.gameObject.SetActive(true);
        }

        public void HideCursor()
        {
            if (_cursor != null)
            {
                _cursor.gameObject.SetActive(false);
            }
        }

        // UnitMoved の経路 (両端を含む) を path に渡す。前の歩きが終わっていなければ、その行き先へ置いてから始める。
        public void Walk(Unit unit, IReadOnlyList<Cell> path)
        {
            if (unit == null)
            {
                throw new ArgumentNullException(nameof(unit));
            }

            if (unit.Index >= _units.Count || _units[unit.Index] == null)
            {
                throw new ArgumentException("the stage has no piece for unit " + Text(unit.Index), nameof(unit));
            }

            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            if (path.Count == 0)
            {
                throw new ArgumentException("path must hold at least the cell the unit stands on", nameof(path));
            }

            var length = 0;
            for (var i = 0; i < path.Count; i++)
            {
                CheckCell(path[i], nameof(path));
                if (i > 0)
                {
                    length += path[i - 1].DistanceTo(path[i]);
                }
            }

            StopAnimating();
            var piece = _units[unit.Index];
            if (length == 0)
            {
                piece.localPosition = CellPosition(path[path.Count - 1]);
                return;
            }

            _walker = unit.Index;
            _walkPath = new List<Cell>(path);
            _walkLength = length;
            _walked = 0f;
            Pose(piece, 0f);
        }

        // 歩きを deltaTime 秒だけ進める。速さは rules の unitMoveSpeed (マス/秒)。まだ歩いていれば true を返す。
        public bool Animate(float deltaTime)
        {
            if (float.IsNaN(deltaTime) || deltaTime < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime), deltaTime, "deltaTime must not be negative");
            }

            if (!IsAnimating)
            {
                return false;
            }

            var piece = _walker < _units.Count ? _units[_walker] : null;
            if (piece == null)
            {
                _walkPath = null;
                return false;
            }

            _walked += deltaTime * _moveSpeed;
            if (_walked >= _walkLength)
            {
                StopAnimating();
                return false;
            }

            Pose(piece, _walked);
            return true;
        }

        // 歩きを打ち切って行き先に置く。
        public void StopAnimating()
        {
            if (!IsAnimating)
            {
                return;
            }

            var path = _walkPath;
            _walkPath = null;
            if (_walker < _units.Count && _units[_walker] != null)
            {
                Pose(_units[_walker], _walkLength, path);
            }
        }

        private void Pose(Transform piece, float walked)
        {
            Pose(piece, walked, _walkPath);
        }

        private void Pose(Transform piece, float walked, List<Cell> path)
        {
            var travelled = 0f;
            for (var i = 1; i < path.Count; i++)
            {
                var from = path[i - 1];
                var to = path[i];
                var step = from.DistanceTo(to);
                if (step == 0)
                {
                    continue;
                }

                var isLast = i == path.Count - 1;
                if (walked <= travelled + step || isLast)
                {
                    var start = CellPosition(from);
                    var end = CellPosition(to);
                    piece.localPosition = Vector3.Lerp(start, end, Mathf.Clamp01((walked - travelled) / step));
                    var forward = end - start;
                    if (forward.sqrMagnitude > 0f)
                    {
                        piece.localRotation = Quaternion.LookRotation(forward, Vector3.up);
                    }

                    KeepBarLevel(_walker);
                    return;
                }

                travelled += step;
            }

            piece.localPosition = CellPosition(path[path.Count - 1]);
        }

        public Transform BarOf(int unitIndex)
        {
            return unitIndex >= 0 && unitIndex < _unitBars.Count ? _unitBars[unitIndex] : null;
        }

        private void KeepBarLevel(int unitIndex)
        {
            var bar = BarOf(unitIndex);
            if (bar != null)
            {
                bar.rotation = Quaternion.identity;
            }
        }

        private void PlaceOnCell(Transform piece, Cell cell, float lift)
        {
            piece.localPosition = CellPosition(cell) + new Vector3(0f, lift, 0f);
            piece.localRotation = Quaternion.identity;
            piece.localScale = new Vector3(_cellSize, 1f, _cellSize);
        }

        private void CheckCell(Cell cell, string name)
        {
            if (!Contains(cell))
            {
                throw new ArgumentOutOfRangeException(name, cell, "the cell is outside the " + Text(_width) + "x" + Text(_height) + " board");
            }
        }

        private static string ShapeOf(Game game)
        {
            var rules = game.Rules;
            return rules.UnitRadius.ToString("R", CultureInfo.InvariantCulture) + "/" + rules.UnitHeight.ToString("R", CultureInfo.InvariantCulture);
        }

        // 破棄されたプレハブも空とみなすため、Unity の == null でそろえてから比べる。
        private static bool SamePrefab(GameObject a, GameObject b)
        {
            return ReferenceEquals(a != null ? a : null, b != null ? b : null);
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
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

        private static void ScaleBar(Transform bar, Health health)
        {
            HealthBars.Show(bar, health.Current, health.Max);

            // 体の向きに合わせて回ると、上から見たときに長さで残りを読めなくなるので、世界の向きにそろえる。
            bar.rotation = Quaternion.identity;
        }

        // タイルは根をマスの大きさと厚さに伸ばすので、中身は 1 x 1 x 1 で作る。
        private static Transform Tile(string name, Transform root, GameObject prefab, Color color, Material material, out StandInTint tint)
        {
            var piece = new GameObject(name).transform;
            piece.SetParent(root, false);
            if (prefab != null)
            {
                UnityEngine.Object.Instantiate(prefab, piece, false).name = BodyName;
                tint = null;
                return piece;
            }

            tint = StandInShapes.Box(BodyName, piece, Vector3.one, color, material).GetComponent<StandInTint>();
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
            return piece;
        }

        private static Transform Plate(string name, Transform root, GameObject prefab, Color color, Material material)
        {
            var piece = new GameObject(name).transform;
            piece.SetParent(root, false);
            if (prefab != null)
            {
                UnityEngine.Object.Instantiate(prefab, piece, false).name = BodyName;
            }
            else
            {
                StandInShapes.Box(BodyName, piece, new Vector3(HighlightInset, HighlightHeight, HighlightInset), color, material);
            }

            return piece;
        }

        // 仮のカーソルは塗った板だと下のハイライトと地形を隠すので、縁だけの枠にする。
        private static Transform CursorPiece(Transform root, GameObject prefab, Material material)
        {
            var piece = new GameObject(CursorName).transform;
            piece.SetParent(root, false);
            if (prefab != null)
            {
                UnityEngine.Object.Instantiate(prefab, piece, false).name = BodyName;
                return piece;
            }

            var body = new GameObject(BodyName).transform;
            body.SetParent(piece, false);
            var offset = 0.5f - (CursorEdge * 0.5f);
            var inner = 1f - (CursorEdge * 2f);
            Edge(body, new Vector3(0f, 0f, offset), new Vector3(1f, CursorHeight, CursorEdge), material);
            Edge(body, new Vector3(0f, 0f, -offset), new Vector3(1f, CursorHeight, CursorEdge), material);
            Edge(body, new Vector3(offset, 0f, 0f), new Vector3(CursorEdge, CursorHeight, inner), material);
            Edge(body, new Vector3(-offset, 0f, 0f), new Vector3(CursorEdge, CursorHeight, inner), material);
            return piece;
        }

        private static void Edge(Transform body, Vector3 position, Vector3 size, Material material)
        {
            var edge = StandInShapes.Box("Edge", body, size, CursorColor, material);
            edge.transform.localPosition = position;
        }
    }
}
