using System;
using System.Collections.Generic;
using System.Globalization;
using GameKit.Core;
using GameKit.Navigation;
using GameKit.Runtime;
using Rts.Core;
using UnityEngine;
using MapPoint = System.Numerics.Vector2;

namespace Rts.Runtime
{
    // 試合の状態を毎フレーム写す。当たり (Collider) を持たせないのは、位置の正本を試合の 1 か所にし、指す物も試合の座標で決めるため。
    // 陣営から見えない敵は出さず、まだ見たことの無いマスは覆いで隠す。
    public sealed class BattleStage : MonoBehaviour
    {
        public const string StageName = "Stage";
        public const string TileNamePrefix = "Tile";
        public const string FogNamePrefix = "Fog";
        public const string ExploredNamePrefix = "Explored";
        public const string UnitNamePrefix = "Unit";
        public const string BuildingNamePrefix = "Building";
        public const string SiteNamePrefix = "Site";
        public const string RingNamePrefix = "Ring";
        public const string LandmarkNamePrefix = "Landmark";
        public const string LabelName = "Label";
        public const string PlacementName = "Placement";
        public const string BodyName = "Body";
        public const string ShapeName = "Shape";
        public const string BarName = HealthBars.BarName;

        public const float TileThickness = 0.1f;
        public const float UnitHeight = 0.9f;
        public const float BuildingHeight = 1.2f;
        public const float BuildingInset = 0.92f;
        public const float SiteSize = 0.8f;
        public const float SiteHeight = 0.5f;

        // 霧は高さのある箱にする。斜めから見ても、隣のマスの物が板の下から覗かないようにするため。
        public const float FogHeight = 2.5f;
        public const float ExploredLift = 0.02f;
        public const float RingThickness = 0.02f;
        public const float RingPadding = 0.15f;
        public const float LandmarkWidth = 0.15f;
        public const float LandmarkHeight = 1.5f;
        public const float LabelGap = 0.4f;
        public const float LabelCharacterSize = 0.12f;
        public const int LabelFontSize = 48;
        public const float PlacementHeight = 0.15f;

        // 建てかけの建物を、建てた割合に合わせて伸ばすときの最も低い割合。
        public const float MinConstructionScale = 0.2f;

        private readonly ViewTable<int, Piece> _units = new ViewTable<int, Piece>(Piece.ObjectOf);
        private readonly ViewTable<int, Piece> _buildings = new ViewTable<int, Piece>(Piece.ObjectOf);
        private readonly Dictionary<int, Piece> _sites = new Dictionary<int, Piece>();
        private readonly Dictionary<int, GameObject> _rings = new Dictionary<int, GameObject>();
        private readonly List<int> _gone = new List<int>();
        private readonly List<Transform> _labels = new List<Transform>();
        private readonly List<TextMesh> _labelTexts = new List<TextMesh>();
        private readonly List<string> _labelKeys = new List<string>();

        private Look _look;
        private LookColors _colors;
        private TeamPalette _teams;
        private Material _material;
        private HealthBarSpec _bar;
        private DistanceDetails _details;
        private MapFrame _frame;
        private Transform[] _tiles;
        private StandInTint[] _tileTints;
        private Color[] _tileColors;
        private GameObject[] _fog;
        private GameObject[] _explored;
        private CrowdVisibility[] _seen;
        private Transform _placement;
        private Transform _placementBody;
        private StandInTint _placementTint;

        public MapFrame Frame => _frame;

        public IReadOnlyList<Transform> Tiles => _tiles;

        public IReadOnlyList<Transform> Labels => _labels;

        public IReadOnlyList<TextMesh> LabelTexts => _labelTexts;

        public Transform Placement => _placement;

        // ユニットと建物の見た目に付けた DistanceDetail の一覧。
        public DistanceDetails Details => _details;

        // healthBar と detail は view の JSON から読んだ体力バーの寸法と、距離で切り替える詳細度。null なら ViewSpec の既定を使う。
        public static BattleStage Create(StandardMatch match, Look look, TextLookup text, HealthBarSpec healthBar = null, DetailSpec detail = null)
        {
            _ = match ?? throw new ArgumentNullException(nameof(match));
            look ??= new Look();
            text ??= new TextLookup(null);

            var root = new GameObject(StageName);
            var stage = root.AddComponent<BattleStage>();
            stage._look = look;
            stage._colors = look.Colors;
            stage._teams = Palette.Teams;
            stage._material = look.Material.Asset;
            stage._bar = healthBar ?? ViewSpec.DefaultHealthBar;
            stage._details = new DistanceDetails(detail ?? ViewSpec.DefaultDetail);
            var game = match.Game;
            var map = game.Map;
            stage._frame = new MapFrame(map.Width, map.Height);

            var cells = map.Width * map.Height;
            stage._tiles = new Transform[cells];
            stage._tileTints = new StandInTint[cells];
            stage._tileColors = new Color[cells];
            stage._fog = new GameObject[cells];
            stage._explored = new GameObject[cells];
            stage._seen = new CrowdVisibility[cells];
            for (var y = 0; y < map.Height; y++)
            {
                for (var x = 0; x < map.Width; x++)
                {
                    var index = (y * map.Width) + x;
                    var cell = new Cell(x, y);
                    var terrain = game.Grid.At(cell);
                    var color = stage._colors.Terrain(game.Content, terrain.Id);
                    stage._tileColors[index] = color;
                    stage._tiles[index] = stage.Plate(
                        TileNamePrefix + Name(x, y), root.transform, look.TilePrefab(terrain.VisualId), cell, TileThickness, -TileThickness * 0.5f, color, out stage._tileTints[index]);
                    stage._fog[index] = stage.Plate(
                        FogNamePrefix + Name(x, y), root.transform, look.Fog.Asset, cell, FogHeight, FogHeight * 0.5f, stage._colors.Fog, out _).gameObject;
                    if (look.Explored.IsSet)
                    {
                        var explored = Instantiate(look.Explored.Asset, root.transform, false);
                        explored.name = ExploredNamePrefix + Name(x, y);
                        explored.transform.localPosition = stage._frame.ToWorld(cell.Center, ExploredLift);
                        explored.SetActive(false);
                        stage._explored[index] = explored;
                    }

                    // 霧の覆いの状態を 1 度も入れていないものとして、最初の Sync で必ず塗る。
                    stage._seen[index] = (CrowdVisibility)(-1);
                }
            }

            foreach (var landmark in map.Landmarks)
            {
                stage.AddLandmark(landmark, root.transform);
            }

            stage.Relabel(text);
            stage.Sync(match, game.Factions[0].Id, Array.Empty<int>(), 1f, null);
            return stage;
        }

        // 選んでいるユニットか建物に輪を出し、ユニットは前の刻みの位置 (previous) から今の位置へ alpha の割合だけ進めて見せる。
        public void Sync(StandardMatch match, string factionId, IReadOnlyCollection<int> selected, float alpha, IReadOnlyDictionary<int, MapPoint> previous)
        {
            _ = match ?? throw new ArgumentNullException(nameof(match));
            _ = selected ?? throw new ArgumentNullException(nameof(selected));
            alpha = Mathf.Clamp01(alpha);
            var game = match.Game;

            // 試合の途中で設定の色の組を替えても、仮の形を作り直さずに陣営の色だけを塗り替えるため、前に使った組と比べる。
            var teams = Palette.Teams;
            if (!ReferenceEquals(teams, _teams))
            {
                _teams = teams;
                Recolor(game);
            }

            SyncFog(match, factionId);
            SyncUnits(match, factionId, alpha, previous);
            SyncBuildings(match, factionId);
            SyncSites(match, factionId);
            SyncRings(game, selected);
        }

        public void Relabel(TextLookup text)
        {
            _ = text ?? throw new ArgumentNullException(nameof(text));
            for (var i = 0; i < _labelTexts.Count; i++)
            {
                if (_labelTexts[i] != null)
                {
                    _labelTexts[i].text = _labelKeys[i].Length == 0 ? string.Empty : text.Get(_labelKeys[i]);
                }
            }
        }

        public void FaceLabels(Camera camera)
        {
            if (camera == null)
            {
                return;
            }

            var rotation = camera.transform.rotation;
            foreach (var label in _labels)
            {
                if (label != null)
                {
                    label.rotation = rotation;
                }
            }
        }

        // カメラからの距離で、ユニットと建物の見た目の詳細度と描くかどうかを替える。1 回に調べる数は view の detail の上限まで。
        public int ShowDetail(Camera camera)
        {
            return camera != null ? _details.Step(camera.transform.position) : 0;
        }

        public void ShowPlacement(BuildingSpec building, Cell origin, bool placeable)
        {
            _ = building ?? throw new ArgumentNullException(nameof(building));
            if (_placement == null)
            {
                _placement = new GameObject(PlacementName).transform;
                _placement.SetParent(transform, false);
                _placementBody = new GameObject(BodyName).transform;
                _placementBody.SetParent(_placement, false);
                if (_look.Placement.IsSet)
                {
                    Instantiate(_look.Placement.Asset, _placementBody, false).name = ShapeName;
                }
                else
                {
                    var shape = StandInShapes.Box(ShapeName, _placementBody, Vector3.one, _colors.Placement, _material);
                    shape.transform.localPosition = new Vector3(0f, 0.5f, 0f);
                    _placementTint = shape.GetComponent<StandInTint>();
                }
            }

            var center = new MapPoint(origin.X + (building.Width * 0.5f), origin.Y + (building.Height * 0.5f));
            _placement.localPosition = _frame.ToWorld(center);
            var height = _look.Placement.IsSet ? 1f : PlacementHeight;
            _placementBody.localScale = new Vector3(building.Width, height, building.Height);
            if (_placementTint != null)
            {
                _placementTint.Color = placeable ? _colors.Placement : _colors.BlockedPlacement;
            }

            _placement.gameObject.SetActive(true);
        }

        public void HidePlacement()
        {
            if (_placement != null)
            {
                _placement.gameObject.SetActive(false);
            }
        }

        public bool TryFindUnit(int id, out Transform piece)
        {
            var found = _units.TryGet(id, out var unit);
            piece = found ? unit.Root : null;
            return found;
        }

        public bool TryFindBuilding(int id, out Transform piece)
        {
            var found = _buildings.TryGet(id, out var building);
            piece = found ? building.Root : null;
            return found;
        }

        // ユニットか建物の見た目が、カメラから遠く描かれない間か。
        public bool IsCulled(int id)
        {
            if (_units.TryGet(id, out var unit))
            {
                return unit.Culled;
            }

            return _buildings.TryGet(id, out var building) && building.Culled;
        }

        public bool TryFindSite(int id, out Transform piece)
        {
            var found = _sites.TryGetValue(id, out var site);
            piece = found ? site.Root : null;
            return found;
        }

        public bool HasRing(int id)
        {
            return _rings.TryGetValue(id, out var ring) && ring != null && ring.activeSelf;
        }

        public bool IsFogged(Cell cell)
        {
            var fog = _fog[Index(cell)];
            return fog != null && fog.activeSelf;
        }

        public Color TileColor(Cell cell)
        {
            var tint = _tileTints[Index(cell)];
            return tint != null ? tint.Color : _tileColors[Index(cell)];
        }

        private static string Name(int x, int y)
        {
            return x.ToString(CultureInfo.InvariantCulture) + "_" + y.ToString(CultureInfo.InvariantCulture);
        }

        private static string Name(int id)
        {
            return id.ToString(CultureInfo.InvariantCulture);
        }

        private static bool Sees(StandardMatch match, string factionId, string ownerId, int id)
        {
            return string.Equals(factionId, ownerId, StringComparison.Ordinal) || match.CanSee(factionId, id);
        }

        private int Index(Cell cell)
        {
            if (cell.X < 0 || cell.Y < 0 || cell.X >= _frame.Width || cell.Y >= _frame.Height)
            {
                throw new ArgumentOutOfRangeException(nameof(cell), cell, "the cell is outside the map");
            }

            return (cell.Y * _frame.Width) + cell.X;
        }

        private void SyncFog(StandardMatch match, string factionId)
        {
            for (var y = 0; y < _frame.Height; y++)
            {
                for (var x = 0; x < _frame.Width; x++)
                {
                    var index = (y * _frame.Width) + x;
                    var visibility = match.Battle.VisibilityAt(factionId, new Cell(x, y));
                    if (_seen[index] == visibility)
                    {
                        continue;
                    }

                    _seen[index] = visibility;
                    _fog[index].SetActive(visibility == CrowdVisibility.Unseen);
                    if (_explored[index] != null)
                    {
                        _explored[index].SetActive(visibility == CrowdVisibility.Seen);
                    }

                    if (_tileTints[index] != null)
                    {
                        _tileTints[index].Color = visibility == CrowdVisibility.Seen && _explored[index] == null
                            ? _colors.Explored(_tileColors[index])
                            : _tileColors[index];
                    }
                }
            }
        }

        private void SyncUnits(StandardMatch match, string factionId, float alpha, IReadOnlyDictionary<int, MapPoint> previous)
        {
            var game = match.Game;
            foreach (var unit in game.Units)
            {
                if (!unit.Alive)
                {
                    continue;
                }

                if (!_units.TryKeep(unit.Id, out var piece))
                {
                    piece = Actor(UnitNamePrefix + Name(unit.Id), _look.UnitPrefab(unit.Spec.VisualId), unit.Spec.Radius, game, unit.FactionId);
                    _units.Add(unit.Id, piece);
                }

                var from = previous != null && previous.TryGetValue(unit.Id, out var before) ? before : unit.Position;
                piece.Root.localPosition = _frame.ToWorld(MapPoint.Lerp(from, unit.Position, alpha));
                piece.Root.gameObject.SetActive(Sees(match, factionId, unit.FactionId, unit.Id));
                ShowHealth(piece, unit.Health, unit.Spec.MaxHealth);
            }

            _units.RemoveUnkept();
        }

        private void SyncBuildings(StandardMatch match, string factionId)
        {
            var game = match.Game;
            foreach (var building in game.Buildings)
            {
                if (!building.Alive)
                {
                    continue;
                }

                if (!_buildings.TryKeep(building.Id, out var piece))
                {
                    piece = Structure(game, building);
                    _buildings.Add(building.Id, piece);
                }

                var progress = match.Economy.ConstructionProgress(building.Id);
                var scale = Mathf.Lerp(MinConstructionScale, 1f, progress);
                piece.Body.localScale = piece.Prefab ? new Vector3(building.Spec.Width, scale, building.Spec.Height) : new Vector3(1f, scale, 1f);
                piece.Root.gameObject.SetActive(Sees(match, factionId, building.FactionId, building.Id));
                ShowHealth(piece, building.Health, building.Spec.MaxHealth);
            }

            _buildings.RemoveUnkept();
        }

        private void SyncSites(StandardMatch match, string factionId)
        {
            foreach (var site in match.Game.Sites)
            {
                if (!_sites.TryGetValue(site.Id, out var piece))
                {
                    var resource = match.Game.Content.Resources.Find(site.ResourceId);
                    piece = new Piece(new GameObject(SiteNamePrefix + Name(site.Id)).transform);
                    piece.Root.SetParent(transform, false);
                    piece.Root.localPosition = _frame.ToWorld(site.Cell.Center);
                    var prefab = _look.SitePrefab(resource.VisualId);
                    if (prefab != null)
                    {
                        Instantiate(prefab, piece.Root, false).name = ShapeName;
                    }
                    else
                    {
                        var shape = StandInShapes.Box(ShapeName, piece.Root, new Vector3(SiteSize, SiteHeight, SiteSize), _colors.Site, _material);
                        shape.transform.localPosition = new Vector3(0f, SiteHeight * 0.5f, 0f);
                    }

                    _sites.Add(site.Id, piece);
                }

                var seen = match.Battle.VisibilityAt(factionId, site.Cell) != CrowdVisibility.Unseen;
                piece.Root.gameObject.SetActive(seen && !site.Depleted);
            }
        }

        private void SyncRings(Game game, IReadOnlyCollection<int> selected)
        {
            foreach (var entry in _rings)
            {
                if (entry.Value != null)
                {
                    entry.Value.SetActive(false);
                }
            }

            foreach (var id in selected)
            {
                Piece host;
                float size;
                if (_units.TryGet(id, out var unit) && game.TryFindUnit(id, out var found))
                {
                    host = unit;
                    size = (found.Spec.Radius + RingPadding) * 2f;
                }
                else if (_buildings.TryGet(id, out var building) && game.TryFindBuilding(id, out var placed))
                {
                    host = building;
                    size = Mathf.Max(placed.Spec.Width, placed.Spec.Height) + (RingPadding * 2f);
                }
                else
                {
                    continue;
                }

                if (!_rings.TryGetValue(id, out var ring) || ring == null)
                {
                    ring = Ring(RingNamePrefix + Name(id));
                    _rings[id] = ring;
                }

                ring.transform.SetParent(host.Root, false);
                ring.transform.localPosition = new Vector3(0f, RingThickness * 0.5f, 0f);
                ring.transform.localScale = new Vector3(size, 1f, size);
                ring.SetActive(host.Root.gameObject.activeSelf && !host.Culled);
            }

            // 選択から外れ、倒れた物の輪は、持ち主と一緒に消えるか、ここで消す。
            _gone.Clear();
            foreach (var entry in _rings)
            {
                if (entry.Value == null)
                {
                    _gone.Add(entry.Key);
                }
            }

            foreach (var id in _gone)
            {
                _rings.Remove(id);
            }
        }

        // 差し替えたプレハブは高さをデータに持たないので、描く物の囲みの上端を体の高さとする。描く物が無ければ仮の形の高さ。
        private static float TopOf(Transform root, GameObject shape, float fallback)
        {
            var top = float.NegativeInfinity;
            foreach (var renderer in shape.GetComponentsInChildren<Renderer>(true))
            {
                var max = renderer.bounds.max;
                top = Mathf.Max(top, root.InverseTransformPoint(new Vector3(root.position.x, max.y, root.position.z)).y);
            }

            return float.IsNegativeInfinity(top) ? fallback : Mathf.Max(0f, top);
        }

        private Piece Actor(string name, GameObject prefab, float radius, Game game, string factionId)
        {
            var piece = new Piece(new GameObject(name).transform) { FactionId = factionId };
            piece.Root.SetParent(transform, false);
            piece.Body = piece.Root;
            var top = UnitHeight;
            GameObject shape;
            if (prefab != null)
            {
                shape = Instantiate(prefab, piece.Root, false);
                shape.name = ShapeName;
                piece.Prefab = true;
                top = TopOf(piece.Root, shape, UnitHeight);
            }
            else
            {
                shape = StandInShapes.Capsule(ShapeName, piece.Root, radius, UnitHeight, Palette.Faction(_teams, game, factionId), _material);
                shape.transform.localPosition = new Vector3(0f, UnitHeight * 0.5f, 0f);
                piece.Tint = shape.GetComponent<StandInTint>();
            }

            piece.Bar = Bar(piece.Root, top);
            AddDetail(piece, shape);
            return piece;
        }

        private Piece Structure(Game game, Building building)
        {
            var spec = building.Spec;
            var piece = new Piece(new GameObject(BuildingNamePrefix + Name(building.Id)).transform) { FactionId = building.FactionId };
            piece.Root.SetParent(transform, false);
            piece.Root.localPosition = _frame.ToWorld(building.Center);
            piece.Body = new GameObject(BodyName).transform;
            piece.Body.SetParent(piece.Root, false);
            var top = BuildingHeight;
            var prefab = _look.BuildingPrefab(spec.VisualId);
            GameObject shape;
            if (prefab != null)
            {
                shape = Instantiate(prefab, piece.Body, false);
                shape.name = ShapeName;
                piece.Prefab = true;
                top = TopOf(piece.Root, shape, BuildingHeight);
            }
            else
            {
                shape = StandInShapes.Box(
                    ShapeName,
                    piece.Body,
                    new Vector3(spec.Width * BuildingInset, BuildingHeight, spec.Height * BuildingInset),
                    Palette.Faction(_teams, game, building.FactionId),
                    _material);
                shape.transform.localPosition = new Vector3(0f, BuildingHeight * 0.5f, 0f);
                piece.Tint = shape.GetComponent<StandInTint>();
            }

            piece.Bar = Bar(piece.Root, top);
            AddDetail(piece, shape);
            return piece;
        }

        // 盤の部品の根に付け、描かない距離では体力バーと選択の輪も一緒に切る。
        // 差し替えたプレハブが詳細度ごとの見た目を DistanceDetail に持っていれば、その段を根の部品へ移す。
        private void AddDetail(Piece piece, GameObject shape)
        {
            var detail = piece.Root.gameObject.AddComponent<DistanceDetail>();
            var authored = shape.GetComponent<DistanceDetail>();
            if (authored != null)
            {
                detail.SetLevels(authored.Levels);
            }

            piece.Detail = detail;
            _details.Add(detail);
        }

        private void Recolor(Game game)
        {
            foreach (var piece in _units.Views)
            {
                Recolor(game, piece);
            }

            foreach (var piece in _buildings.Views)
            {
                Recolor(game, piece);
            }
        }

        private void Recolor(Game game, Piece piece)
        {
            if (piece.Tint != null)
            {
                piece.Tint.Color = Palette.Faction(_teams, game, piece.FactionId);
            }
        }

        // 満タンの間は隠し、減ったときだけ見せる。
        private Transform Bar(Transform parent, float top)
        {
            var bar = HealthBars.Create(parent, top, _bar, _look.HealthBar.Asset, _colors.HealthBar, _material);
            bar.gameObject.SetActive(false);
            return bar;
        }

        private GameObject Ring(string name)
        {
            if (_look.SelectionRing.IsSet)
            {
                var ring = Instantiate(_look.SelectionRing.Asset);
                ring.name = name;
                return ring;
            }

            var root = new GameObject(name);
            StandInShapes.Box(ShapeName, root.transform, new Vector3(1f, RingThickness, 1f), _colors.Selection, _material);
            return root;
        }

        private Transform Plate(string name, Transform parent, GameObject prefab, Cell cell, float height, float lift, Color color, out StandInTint tint)
        {
            GameObject plate;
            if (prefab != null)
            {
                plate = Instantiate(prefab, parent, false);
                plate.name = name;
                tint = null;
            }
            else
            {
                plate = StandInShapes.Box(name, parent, new Vector3(1f, height, 1f), color, _material);
                tint = plate.GetComponent<StandInTint>();
            }

            plate.transform.localPosition = _frame.ToWorld(cell.Center, prefab != null ? 0f : lift);
            return plate.transform;
        }

        private void AddLandmark(LandmarkSpec landmark, Transform parent)
        {
            var root = new GameObject(LandmarkNamePrefix + landmark.Id).transform;
            root.SetParent(parent, false);
            root.localPosition = _frame.ToWorld(landmark.Cell.Center);
            if (_look.Landmark.IsSet)
            {
                Instantiate(_look.Landmark.Asset, root, false).name = ShapeName;
            }
            else
            {
                var pole = StandInShapes.Box(ShapeName, root, new Vector3(LandmarkWidth, LandmarkHeight, LandmarkWidth), _colors.Landmark, _material);
                pole.transform.localPosition = new Vector3(0f, LandmarkHeight * 0.5f, 0f);
            }

            // 名札は霧の覆いより上に出す。まだ見ていない所の目印も、声や右クリックで指せるよう名前を見せるため。
            GameObject label;
            TextMesh text;
            if (_look.Label.IsSet)
            {
                label = Instantiate(_look.Label.Asset, root, false);
                text = label.GetComponentInChildren<TextMesh>();
            }
            else
            {
                label = new GameObject(LabelName);
                label.transform.SetParent(root, false);
                text = label.AddComponent<TextMesh>();
                text.anchor = TextAnchor.LowerCenter;
                text.alignment = TextAlignment.Center;
                text.characterSize = LabelCharacterSize;
                text.fontSize = LabelFontSize;
                text.color = _colors.Landmark;
                var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font != null)
                {
                    text.font = font;
                    label.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                }
            }

            label.name = LabelName;
            label.transform.localPosition = new Vector3(0f, Mathf.Max(LandmarkHeight, FogHeight) + LabelGap, 0f);
            _labels.Add(label.transform);
            _labelTexts.Add(text);
            _labelKeys.Add(landmark.NameKey);
        }

        private void ShowHealth(Piece piece, int health, int maxHealth)
        {
            if (piece.Bar == null)
            {
                return;
            }

            var ratio = HealthBarSpec.Fraction(health, maxHealth);
            HealthBars.Show(piece.Bar, ratio);
            piece.Bar.gameObject.SetActive(ratio < 1f);
        }

        private sealed class Piece
        {
            public Piece(Transform root)
            {
                Root = root;
            }

            public Transform Root { get; }

            public Transform Body { get; set; }

            public Transform Bar { get; set; }

            public bool Prefab { get; set; }

            public string FactionId { get; set; }

            public StandInTint Tint { get; set; }

            public DistanceDetail Detail { get; set; }

            // 描かない距離にいる間は、後から付ける選択の輪も出さない。
            public bool Culled => Detail != null && Detail.Step.Known && !Detail.Step.Visible;

            public static GameObject ObjectOf(Piece piece)
            {
                return piece.Root != null ? piece.Root.gameObject : null;
            }
        }
    }
}
