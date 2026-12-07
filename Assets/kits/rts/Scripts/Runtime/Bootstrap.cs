using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using Rts.Core;
using UnityEngine;
using MapPoint = System.Numerics.Vector2;

namespace Rts.Runtime
{
    // 内容を読み、試合を作って固定の刻みで回し、刻みの間は前の刻みの位置から補って見せる。マウスとキーで選び、命令を出す。
    // 資源の数や生産の列などの画面の文 (HUD) を持たないのは、キットの進行から表示の文と UI の型を外すため。ゲームは GameStarted で試合を受け取り、
    // Stepped と試合の状態から自分の UI を作る。ミニマップと枠で囲む線だけは、マウスで遊ぶのに要るので IMGUI で描き、DrawOverlay で消せる。
    public sealed class Bootstrap : MonoBehaviour
    {
        [SerializeField]
        private AssetOverride<TextAsset> _rules;

        [SerializeField]
        private AssetOverride<TextAsset> _factions;

        [SerializeField]
        private AssetOverride<TextAsset> _terrain;

        [SerializeField]
        private AssetOverride<TextAsset> _resources;

        [SerializeField]
        private AssetOverride<TextAsset> _units;

        [SerializeField]
        private AssetOverride<TextAsset> _buildings;

        [SerializeField]
        private AssetOverride<TextAsset> _maps;

        [SerializeField]
        private AssetOverride<TextAsset> _movement;

        [SerializeField]
        private AssetOverride<TextAsset> _combat;

        [SerializeField]
        private AssetOverride<TextAsset> _economy;

        [SerializeField]
        private AssetOverride<TextAsset> _view;

        [SerializeField]
        private AssetOverride<TextAsset> _inputActions;

        [SerializeField]
        private AssetOverride<TextAsset> _strings;

        [SerializeField]
        private AssetOverride<TextAsset> _ai;

        [SerializeField, Tooltip("声の命令の班・言い回し・読み。VoiceControl が自分の欄に何も入れていなければこれを読む")]
        private AssetOverride<TextAsset> _voice;

        [SerializeField, Tooltip("遊ぶマップの Id。空なら maps の最初のマップ")]
        private string _mapId;

        [SerializeField, Tooltip("試合の乱数の種")]
        private int _seed;

        [SerializeField, Tooltip("マウスで動かす陣営の Id。空ならマップの最初の starts の陣営")]
        private string _playerFactionId;

        [SerializeField, Tooltip("人が動かさない陣営を敵の AI に動かさせるか")]
        private bool _enemyAi = true;

        [SerializeField, Tooltip("敵の AI の難しさの Id。空なら ai の defaultDifficultyId")]
        private string _aiDifficultyId;

        [SerializeField]
        private Look _look = new Look();

        [SerializeField]
        private Sounds _sounds = new Sounds();

        [SerializeField]
        private Camera _camera;

        [SerializeField, Tooltip("ミニマップと枠で囲む線をキットが描くか。ゲームの UI が Minimap.Texture を描くなら外す")]
        private bool _drawOverlay = true;

        private readonly Dictionary<int, MapPoint> _previous = new Dictionary<int, MapPoint>();
        private readonly List<int> _scratch = new List<int>();

        private TextLookup _text = new TextLookup(null);
        private AudioSource _audio;
        private float _carry;
        private float _clock;
        private bool _dragging;
        private bool _minimapDrag;
        private Vector2 _dragStart;
        private Vector2 _pointer;
        private int _lastClickId;
        private float _lastClickTime = float.NegativeInfinity;

        public event Action<StandardMatch> GameStarted;

        // 刻みを 1 つ進めるたびに呼ぶ。1 フレームに何刻みも進めても、ゲームがその刻みの Events を読み落とさないようにするため。
        public event Action<StandardMatch> Stepped;

        // 勝った陣営の Id。引き分けなら null。
        public event Action<string> MatchEnded;

        public Content Content { get; private set; }

        public MovementSpec Movement { get; private set; }

        public CombatSpec Combat { get; private set; }

        public RtsEconomySpec EconomySpec { get; private set; }

        public ViewSpec View { get; private set; }

        // 敵の AI の難しさの一覧。null なら AI を付けない。
        public AiSpec Ai { get; private set; }

        public StandardMatch Match { get; private set; }

        public Game Game => Match?.Game;

        public string PlayerFactionId { get; private set; }

        // GameStarted の前に新しい試合のものに替わる。
        public Selection Selection { get; private set; }

        public OverheadCamera CameraRig { get; private set; }

        public BattleStage Stage { get; private set; }

        public Minimap Minimap { get; private set; }

        public Controls Controls { get; private set; }

        public Camera Camera => _camera;

        public Look Look => _look;

        public Sounds Sounds => _sounds;

        public TextLookup Text => _text;

        public PointerMode Mode { get; private set; }

        // 置こうとしている建物の Id。Place でなければ null。
        public string PlacingBuildingId { get; private set; }

        public bool DrawOverlay
        {
            get => _drawOverlay;
            set => _drawOverlay = value;
        }

        public bool IsReady => Match != null && Controls != null;

        public string MapId => _mapId ?? string.Empty;

        public int Seed => _seed;

        public bool UsesEnemyAi => _enemyAi;

        public string AiDifficultyId => _aiDifficultyId ?? string.Empty;

        // 欄に入れた JSON。空の欄は Play の始めにキットの Resources/Rts のファイルで埋める。
        public DataFiles Data => new DataFiles(
            _rules.Asset, _factions.Asset, _terrain.Asset, _resources.Asset, _units.Asset, _buildings.Asset, _maps.Asset,
            _movement.Asset, _combat.Asset, _economy.Asset, _view.Asset, _inputActions.Asset, _strings.Asset, _ai.Asset, _voice.Asset);

        // シーンビルダーがキットの外の JSON を欄に入れる口。Play の Awake はここで入れたファイルを読む。
        public void UseData(DataFiles data)
        {
            _rules = data.Rules;
            _factions = data.Factions;
            _terrain = data.Terrain;
            _resources = data.Resources;
            _units = data.Units;
            _buildings = data.Buildings;
            _maps = data.Maps;
            _movement = data.Movement;
            _combat = data.Combat;
            _economy = data.Economy;
            _view = data.View;
            _inputActions = data.InputActions;
            _strings = data.Strings;
            _ai = data.Ai;
            _voice = data.Voice;
        }

        public void Wire(Camera camera, Look look = null, Sounds sounds = null)
        {
            _camera = camera;
            _look = look ?? _look;
            _sounds = sounds ?? _sounds;
        }

        public void UseMatch(string mapId, int seed, string playerFactionId)
        {
            _mapId = mapId;
            _seed = seed;
            _playerFactionId = playerFactionId;
        }

        // 人が動かさない陣営を AI に動かさせるかと、その難しさ。次の NewGame から効く。
        public void UseEnemyAi(bool enabled, string difficultyId = null)
        {
            _enemyAi = enabled;
            _aiDifficultyId = difficultyId;
        }

        // 目印の名前を引く表。ゲームが渡さなければ、欄か Resources/Rts の strings を読む。
        public void Use(TextLookup text)
        {
            _text = text ?? throw new ArgumentNullException(nameof(text));
            Stage?.Relabel(_text);
        }

        // シーンの組み立てと Play で同じ読み方をするよう、読む元を差し替えの参照か Resources から決めるところまでをここに置く。
        public static Content LoadContent(DataFiles data, ICollection<string> problems)
        {
            return ContentJson.Read(
                Source(data.Rules, ResourcePaths.RulesFile),
                Source(data.Factions, ResourcePaths.FactionsFile),
                Source(data.Terrain, ResourcePaths.TerrainFile),
                Source(data.Resources, ResourcePaths.ResourcesFile),
                Source(data.Units, ResourcePaths.UnitsFile),
                Source(data.Buildings, ResourcePaths.BuildingsFile),
                Source(data.Maps, ResourcePaths.MapsFile),
                DefeatKinds.Standard(),
                problems);
        }

        public static ContentSource Source(TextAsset asset, string file)
        {
            return asset != null
                ? new ContentSource(asset.text, asset.name)
                : new ContentSource(null, "Resources/" + ResourcePaths.PathIn(ResourcePaths.Folder, file) + ".json");
        }

        // Awake を通さずに内容を渡して始める。EditMode では Awake が呼ばれないので、テストはここから始める。
        // ai を渡さなければ敵の AI を付けない。
        public void Begin(
            Content content, MovementSpec movement = null, CombatSpec combat = null, RtsEconomySpec economy = null, ViewSpec view = null, AiSpec ai = null)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            Movement = movement ?? MovementSpec.Default;
            Combat = combat ?? CombatSpec.Default;
            EconomySpec = economy ?? RtsEconomySpec.Default;
            View = view ?? ViewSpec.Default;
            Ai = ai;
            EnsureAudio();
            EnsureCamera();
            NewGame();
        }

        public void NewGame()
        {
            if (Content == null)
            {
                throw new InvalidOperationException("Begin with the content before starting a game");
            }

            DestroyView();
            var mapId = string.IsNullOrWhiteSpace(_mapId) ? null : _mapId.Trim();
            if (mapId != null && !Content.HasMap(mapId))
            {
                Debug.LogError($"{Log.Tag} no map '{mapId}' is in the maps; playing the first map");
                mapId = null;
            }

            var map = mapId == null ? Content.Maps[0] : Content.FindMap(mapId);
            PlayerFactionId = ChoosePlayer(map, _playerFactionId);
            Match = NewMatch(mapId, map);
            Selection = new Selection();
            _previous.Clear();
            _carry = 0f;
            _dragging = false;
            _minimapDrag = false;
            _lastClickId = 0;
            Mode = PointerMode.Select;
            PlacingBuildingId = null;

            Stage = BattleStage.Create(Match, _look, _text);
            Minimap = new Minimap(Match.Game.Map.Width, Match.Game.Map.Height);
            Minimap.Repaint(Match, PlayerFactionId);
            CameraRig = new OverheadCamera(View, Stage.Frame, StartFocus());
            Render(1f);

            Debug.Log(RtsMatchLog.Started(Match.Game.Map.Id, PlayerFactionId));
            GameStarted?.Invoke(Match);
        }

        // 1 フレーム分を進める。入力機器を読まずに操作と経過秒を受けるのは、EditMode のテストからも Play と同じ手順で進めるため。
        public void Tick(FrameInput input, float deltaSeconds)
        {
            if (Match == null)
            {
                throw new InvalidOperationException("Begin with the content before ticking");
            }

            if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds) || deltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            _clock += deltaSeconds;
            _pointer = input.Pointer;
            var minimapRect = Minimap.Place(View, input.ScreenSize, Stage.Frame);
            var overMinimap = Minimap.TryPointAt(minimapRect, Stage.Frame, input.Pointer, out var minimapPoint);

            var pan = input.Pan;
            if (input.PointerInside && !_dragging && !_minimapDrag)
            {
                pan += OverheadCamera.EdgePan(input.Pointer, input.ScreenSize, View.EdgePanPixels);
            }

            CameraRig.Step(pan, input.Rotate, input.Zoom, deltaSeconds);

            if (Match.Game.Ended)
            {
                _dragging = false;
                _minimapDrag = false;
                CancelMode();
            }
            else
            {
                ReadKeys(input);
                ReadPointer(input, overMinimap, minimapPoint);
            }

            var alpha = Advance(deltaSeconds);
            Selection.Prune(Match.Game);
            Render(alpha);
        }

        // 選んだ作業員に建てさせる建物の場所を、次の左クリックで決める。作業員を選んでいないか、経済が建てさせない建物なら false。
        public bool BeginPlacement(string buildingId)
        {
            if (Match == null || buildingId == null || !Match.Game.Content.Buildings.Contains(buildingId)
                || !Match.Economy.Spec.TryFindBuilding(buildingId, out _) || SelectedWorkers().Count == 0)
            {
                return false;
            }

            Mode = PointerMode.Place;
            _dragging = false;
            PlacingBuildingId = buildingId;
            return true;
        }

        public void CancelMode()
        {
            Mode = PointerMode.Select;
            _dragging = false;
            PlacingBuildingId = null;
            Stage?.HidePlacement();
        }

        // 選んでいる建物の生産の列に unitId を足す。
        public EconomyRefusal Produce(string unitId)
        {
            if (Match == null)
            {
                throw new InvalidOperationException("Begin with the content before producing");
            }

            var buildingId = Selection.BuildingId;
            if (buildingId == 0)
            {
                return EconomyRefusal.NotOwned;
            }

            var refusal = Match.Economy.Produce(Match.Game, PlayerFactionId, buildingId, unitId);
            if (refusal == EconomyRefusal.None)
            {
                Debug.Log(RtsMatchLog.Queued(Match.Game.Tick, PlayerFactionId, buildingId, unitId));
                Sounds.Play(_audio, _sounds.Command);
            }
            else
            {
                Refuse(unitId, refusal);
            }

            return refusal;
        }

        // 命令を試合に渡す。次の刻みの頭で入る。
        public void Issue(IReadOnlyList<Command> commands)
        {
            _ = commands ?? throw new ArgumentNullException(nameof(commands));
            if (commands.Count == 0)
            {
                return;
            }

            foreach (var command in commands)
            {
                Match.Game.Issue(command);
                Debug.Log(RtsMatchLog.Issued(Match.Game.Tick, command.FactionId, command.Order.KindId, command.UnitIds.Count));
            }

            Sounds.Play(_audio, _sounds.Command);
        }

        // 選んでいるユニットのうち、生きている自分の陣営のもの。
        public IReadOnlyList<int> SelectedUnits()
        {
            var ids = new List<int>();
            foreach (var id in Selection.Units)
            {
                if (Match.Game.TryFindUnit(id, out var unit) && unit.Alive && unit.FactionId == PlayerFactionId)
                {
                    ids.Add(id);
                }
            }

            return ids;
        }

        private static string ChoosePlayer(MapSpec map, string wanted)
        {
            if (!string.IsNullOrWhiteSpace(wanted))
            {
                foreach (var start in map.Starts)
                {
                    if (start.FactionId == wanted.Trim())
                    {
                        return start.FactionId;
                    }
                }

                Debug.LogError($"{Log.Tag} the faction '{wanted}' is not on the map '{map.Id}'; playing the first start");
            }

            return map.Starts[0].FactionId;
        }

        // 人の陣営より先に決めないと、AI を付ける陣営が決まらない。AI が内容に合わなければ、止めずに AI の無い試合にする。
        private StandardMatch NewMatch(string mapId, MapSpec map)
        {
            var difficulty = ChooseDifficulty();
            if (difficulty == null)
            {
                return new StandardMatch(Content, Movement, Combat, EconomySpec, mapId, _seed);
            }

            var others = StandardMatch.OtherStarts(map, PlayerFactionId);
            try
            {
                var match = new StandardMatch(Content, Movement, Combat, EconomySpec, mapId, _seed, difficulty, others);
                Debug.Log($"{Log.Tag} enemy ai '{difficulty.Id}' plays {string.Join(", ", others)}");
                return match;
            }
            catch (ArgumentException e)
            {
                Debug.LogError($"{Log.Tag} the enemy ai '{difficulty.Id}' cannot play this content ({e.Message}); the other factions stand still");
                return new StandardMatch(Content, Movement, Combat, EconomySpec, mapId, _seed);
            }
        }

        private AiDifficultySpec ChooseDifficulty()
        {
            if (!_enemyAi || Ai == null)
            {
                return null;
            }

            var wanted = string.IsNullOrWhiteSpace(_aiDifficultyId) ? null : _aiDifficultyId.Trim();
            if (wanted != null && !Ai.Difficulties.Contains(wanted))
            {
                Debug.LogError($"{Log.Tag} no ai difficulty '{wanted}' is in the ai; playing '{Ai.DefaultDifficulty}'");
                wanted = null;
            }

            return Ai.Find(wanted);
        }

        // 置く建物の真ん中がカーソルの下に来るよう、左上のマスを決める。
        private static Cell PlacementOrigin(BuildingSpec spec, MapPoint point)
        {
            return new Cell(
                Mathf.FloorToInt(point.X - (spec.Width * 0.5f) + 0.5f),
                Mathf.FloorToInt(point.Y - (spec.Height * 0.5f) + 0.5f));
        }

        private void ReadKeys(FrameInput input)
        {
            if (input.Cancel)
            {
                if (Mode != PointerMode.Select)
                {
                    CancelMode();
                }
                else
                {
                    Selection.Clear();
                }
            }

            if (input.Group > 0)
            {
                if (input.GroupModifier)
                {
                    Selection.Assign(input.Group);
                }
                else if (Selection.Recall(input.Group, Match.Game, input.Additive))
                {
                    Sounds.Play(_audio, _sounds.Select);
                }
            }

            var units = SelectedUnits();
            if (input.Stop && units.Count > 0)
            {
                Issue(new[] { new Command(PlayerFactionId, units, BattleOrders.Stop(), input.Additive) });
            }

            if (input.Hold && units.Count > 0)
            {
                Issue(new[] { new Command(PlayerFactionId, units, BattleOrders.Hold(), input.Additive) });
            }

            if (input.AttackMove && units.Count > 0)
            {
                CancelMode();
                Mode = PointerMode.AttackMove;
            }

            if (input.Patrol && units.Count > 0)
            {
                CancelMode();
                Mode = PointerMode.Patrol;
            }

            if (input.Build)
            {
                CycleBuilding();
            }

            if (input.Train)
            {
                Train();
            }
        }

        private void ReadPointer(FrameInput input, bool overMinimap, MapPoint minimapPoint)
        {
            if (_minimapDrag)
            {
                if (input.SelectHeld && overMinimap)
                {
                    CameraRig.LookAt(minimapPoint);
                }

                if (!input.SelectHeld || input.SelectReleased)
                {
                    _minimapDrag = false;
                }

                return;
            }

            if (overMinimap && !_dragging)
            {
                Stage.HidePlacement();
                if (input.SelectPressed)
                {
                    if (Mode == PointerMode.AttackMove || Mode == PointerMode.Patrol)
                    {
                        PointOrder(minimapPoint, input.Additive);
                    }
                    else
                    {
                        CameraRig.LookAt(minimapPoint);
                        _minimapDrag = input.SelectHeld && !input.SelectReleased;
                    }
                }

                if (input.CommandPressed)
                {
                    if (Mode != PointerMode.Select)
                    {
                        CancelMode();
                    }
                    else
                    {
                        CommandAt(0, minimapPoint, input.Additive);
                    }
                }

                return;
            }

            var point = default(MapPoint);
            var pointing = _camera != null && Stage.Frame.TryPointAt(_camera, input.Pointer, out point);

            switch (Mode)
            {
                case PointerMode.Place:
                    Place(input, pointing, point);
                    return;
                case PointerMode.AttackMove:
                case PointerMode.Patrol:
                    if (input.SelectPressed && pointing)
                    {
                        PointOrder(point, input.Additive);
                    }

                    if (input.CommandPressed)
                    {
                        CancelMode();
                    }

                    return;
            }

            if (input.SelectPressed)
            {
                _dragging = true;
                _dragStart = input.Pointer;
            }

            if (_dragging && (input.SelectReleased || !input.SelectHeld))
            {
                _dragging = false;
                if (Vector2.Distance(_dragStart, input.Pointer) > View.DragPixels)
                {
                    BoxSelect(_dragStart, input.Pointer, input.Additive);
                }
                else if (pointing)
                {
                    Click(point, input.Additive);
                }
                else if (!input.Additive)
                {
                    Selection.Clear();
                }
            }

            if (input.CommandPressed && pointing)
            {
                CommandAt(Picking.At(Match, PlayerFactionId, point, View.PickRadius), point, input.Additive);
            }
        }

        private void Place(FrameInput input, bool pointing, MapPoint point)
        {
            if (input.CommandPressed)
            {
                CancelMode();
                return;
            }

            if (!pointing)
            {
                Stage.HidePlacement();
                return;
            }

            var spec = Match.Game.Content.Buildings.Find(PlacingBuildingId);
            var origin = PlacementOrigin(spec, point);
            var refusal = Match.Economy.CanBuild(Match.Game, PlayerFactionId, PlacingBuildingId, origin);
            Stage.ShowPlacement(spec, origin, refusal == EconomyRefusal.None);
            if (!input.SelectPressed)
            {
                return;
            }

            if (refusal != EconomyRefusal.None)
            {
                Refuse(PlacingBuildingId, refusal);
                return;
            }

            var commands = ContextOrders.Build(Match, PlayerFactionId, SelectedUnits(), PlacingBuildingId, origin, input.Additive);
            if (commands.Count == 0)
            {
                Refuse(PlacingBuildingId, EconomyRefusal.CannotBuild);
                CancelMode();
                return;
            }

            Issue(commands);
            if (!input.Additive)
            {
                CancelMode();
            }
        }

        private void PointOrder(MapPoint point, bool queued)
        {
            var units = SelectedUnits();
            if (units.Count > 0)
            {
                var order = Mode == PointerMode.Patrol ? BattleOrders.Patrol(point) : BattleOrders.AttackMove(point);
                Issue(new[] { new Command(PlayerFactionId, units, order, queued) });
            }

            if (!queued || units.Count == 0)
            {
                CancelMode();
            }
        }

        // 右クリック。建物を選んでいれば集合地点にし、ユニットを選んでいれば指した物に合う命令を出す。
        private void CommandAt(int entityId, MapPoint point, bool queued)
        {
            var buildingId = Selection.BuildingId;
            if (buildingId != 0)
            {
                var target = entityId != 0 && Match.Game.TryFindSite(entityId, out _) ? OrderTarget.Entity(entityId) : OrderTarget.At(point);
                var refusal = Match.Economy.SetRally(Match.Game, PlayerFactionId, buildingId, target);
                if (refusal == EconomyRefusal.None)
                {
                    Sounds.Play(_audio, _sounds.Command);
                }
                else
                {
                    Refuse(Match.Game.TryFindBuilding(buildingId, out var building) ? building.TypeId : string.Empty, refusal);
                }

                return;
            }

            var units = SelectedUnits();
            if (units.Count > 0)
            {
                Issue(ContextOrders.For(Match, PlayerFactionId, units, entityId, point, queued));
            }
        }

        private void Click(MapPoint point, bool additive)
        {
            var id = Picking.At(Match, PlayerFactionId, point, View.PickRadius);
            var game = Match.Game;
            if (id != 0 && game.TryFindUnit(id, out var unit) && unit.FactionId == PlayerFactionId)
            {
                if (!additive && id == _lastClickId && _clock - _lastClickTime <= View.DoubleClickSeconds)
                {
                    SelectSameType(unit.TypeId);
                    _lastClickId = 0;
                }
                else
                {
                    if (additive)
                    {
                        Selection.ToggleUnit(id);
                    }
                    else
                    {
                        Selection.SelectUnits(new[] { id }, false);
                    }

                    _lastClickId = id;
                    _lastClickTime = _clock;
                }

                Sounds.Play(_audio, _sounds.Select);
                return;
            }

            _lastClickId = 0;
            if (id != 0 && game.TryFindBuilding(id, out var building) && building.FactionId == PlayerFactionId)
            {
                Selection.SelectBuilding(id);
                Sounds.Play(_audio, _sounds.Select);
                return;
            }

            if (!additive)
            {
                Selection.Clear();
            }
        }

        // 画面に映っている、自分の陣営の同じ種類のユニットを全部選ぶ。
        private void SelectSameType(string typeId)
        {
            _scratch.Clear();
            var screen = _camera != null ? _camera.pixelRect : Rect.zero;
            foreach (var unit in Match.Game.Units)
            {
                if (unit.Alive && unit.FactionId == PlayerFactionId && unit.TypeId == typeId && OnScreen(unit, screen))
                {
                    _scratch.Add(unit.Id);
                }
            }

            Selection.SelectUnits(_scratch, false);
        }

        private void BoxSelect(Vector2 from, Vector2 to, bool additive)
        {
            var rect = Rect.MinMaxRect(Mathf.Min(from.x, to.x), Mathf.Min(from.y, to.y), Mathf.Max(from.x, to.x), Mathf.Max(from.y, to.y));
            _scratch.Clear();
            foreach (var unit in Match.Game.Units)
            {
                if (unit.Alive && unit.FactionId == PlayerFactionId && OnScreen(unit, rect))
                {
                    _scratch.Add(unit.Id);
                }
            }

            if (_scratch.Count == 0)
            {
                if (!additive)
                {
                    Selection.Clear();
                }

                return;
            }

            Selection.SelectUnits(_scratch, additive);
            Sounds.Play(_audio, _sounds.Select);
        }

        private bool OnScreen(Unit unit, Rect rect)
        {
            if (_camera == null)
            {
                return false;
            }

            var screen = _camera.WorldToScreenPoint(Stage.Frame.ToWorld(unit.Position));
            return screen.z > 0f && rect.Contains(new Vector2(screen.x, screen.y));
        }

        // 選んだ作業員が建てられる建物を、経済の一覧の順に 1 つずつ替える。
        private void CycleBuilding()
        {
            var buildings = Match.Economy.Spec.Buildings;
            if (buildings.Count == 0 || SelectedWorkers().Count == 0)
            {
                return;
            }

            var start = 0;
            if (Mode == PointerMode.Place)
            {
                for (var i = 0; i < buildings.Count; i++)
                {
                    if (buildings[i].BuildingId == PlacingBuildingId)
                    {
                        start = i + 1;
                        break;
                    }
                }
            }

            for (var n = 0; n < buildings.Count; n++)
            {
                if (BeginPlacement(buildings[(start + n) % buildings.Count].BuildingId))
                {
                    return;
                }
            }
        }

        // 選んでいる建物が作れるユニットのうち、いま作れる最初のものを列に足す。どれも作れなければ最初のものの断りを出す。
        private void Train()
        {
            var buildingId = Selection.BuildingId;
            if (buildingId == 0 || !Match.Game.TryFindBuilding(buildingId, out var building)
                || !Match.Economy.Spec.TryFindBuilding(building.TypeId, out var spec) || spec.Produces.Count == 0)
            {
                return;
            }

            foreach (var unitId in spec.Produces)
            {
                if (Match.Economy.CanProduce(Match.Game, PlayerFactionId, buildingId, unitId) == EconomyRefusal.None)
                {
                    Produce(unitId);
                    return;
                }
            }

            Produce(spec.Produces[0]);
        }

        private List<int> SelectedWorkers()
        {
            var workers = new List<int>();
            if (Match == null || Selection == null)
            {
                return workers;
            }

            foreach (var id in SelectedUnits())
            {
                if (Match.Game.TryFindUnit(id, out var unit) && Match.IsWorker(unit))
                {
                    workers.Add(id);
                }
            }

            return workers;
        }

        private void Refuse(string what, EconomyRefusal refusal)
        {
            Debug.Log(RtsMatchLog.Refused(Match.Game.Tick, PlayerFactionId, what, refusal));
            Sounds.Play(_audio, _sounds.Refused);
        }

        // 溜まった秒の分だけ刻みを進め、次の刻みまでの割合を返す。Game.Advance を使わないのは、刻みごとに前の位置を控え、その刻みのイベントを読むため。
        private float Advance(float deltaSeconds)
        {
            var game = Match.Game;
            var tick = game.TickSeconds;
            _carry += deltaSeconds;
            var steps = 0;
            while (_carry >= tick && steps < Content.Rules.MaxCatchUpTicks && !game.Ended)
            {
                _carry -= tick;
                _previous.Clear();
                foreach (var unit in game.Units)
                {
                    _previous[unit.Id] = unit.Position;
                }

                game.Step();
                steps++;
                Report();
            }

            // 上限で止めた分を持ち越すと、次のフレームも上限まで回り続けるので捨てる。
            if (_carry >= tick)
            {
                _carry %= tick;
            }

            if (steps > 0)
            {
                Minimap.Repaint(Match, PlayerFactionId);
            }

            return game.Ended ? 1f : _carry / tick;
        }

        private void Report()
        {
            var game = Match.Game;
            foreach (var e in game.Events)
            {
                if (e.Tick != game.Tick)
                {
                    continue;
                }

                var line = RtsMatchLog.Describe(e);
                if (line != null)
                {
                    Debug.Log(line);
                }

                switch (e.Kind)
                {
                    case MatchEventKind.UnitDestroyed:
                        Sounds.Play(_audio, _sounds.UnitDestroyed);
                        break;
                    case MatchEventKind.BuildingDestroyed:
                        Sounds.Play(_audio, _sounds.BuildingDestroyed);
                        break;
                    case MatchEventKind.BuildingPlaced when e.FactionId == PlayerFactionId:
                        Sounds.Play(_audio, _sounds.BuildingPlaced);
                        break;
                    case MatchEventKind.OrderRefused when e.FactionId == PlayerFactionId:
                        Sounds.Play(_audio, _sounds.Refused);
                        break;
                    case MatchEventKind.Ended:
                        Sounds.Play(_audio, e.FactionId != null && e.FactionId == PlayerFactionId ? _sounds.Won : _sounds.Lost);
                        MatchEnded?.Invoke(e.FactionId);
                        break;
                }
            }

            foreach (var e in Match.Economy.Events)
            {
                if (e.Tick != game.Tick)
                {
                    continue;
                }

                var line = RtsMatchLog.Describe(e);
                if (line != null)
                {
                    Debug.Log(line);
                }

                if (e.FactionId != PlayerFactionId)
                {
                    continue;
                }

                if (e.Kind == EconomyEventKind.Constructed)
                {
                    Sounds.Play(_audio, _sounds.Constructed);
                }
                else if (e.Kind == EconomyEventKind.Produced)
                {
                    Sounds.Play(_audio, _sounds.Produced);
                }
            }

            foreach (var shot in Match.Battle.Shots)
            {
                if (Match.CanSee(PlayerFactionId, shot.AttackerId) || Match.CanSee(PlayerFactionId, shot.TargetId))
                {
                    Sounds.Play(_audio, _sounds.Shot);
                    break;
                }
            }

            Stepped?.Invoke(Match);
            Match.Battle.ClearShots();
        }

        private void Render(float alpha)
        {
            if (_camera != null)
            {
                CameraRig.Apply(_camera);
            }

            var selected = Selection.BuildingId != 0 ? new[] { Selection.BuildingId } : (IReadOnlyCollection<int>)Selection.Units;
            Stage.Sync(Match, PlayerFactionId, selected, alpha, _previous);
            Stage.FaceLabels(_camera);
        }

        private MapPoint StartFocus()
        {
            var game = Match.Game;
            foreach (var building in game.Buildings)
            {
                if (building.Alive && building.FactionId == PlayerFactionId)
                {
                    return building.Center;
                }
            }

            foreach (var unit in game.Units)
            {
                if (unit.Alive && unit.FactionId == PlayerFactionId)
                {
                    return unit.Position;
                }
            }

            return new MapPoint(game.Map.Width * 0.5f, game.Map.Height * 0.5f);
        }

        private void DestroyView()
        {
            Minimap?.Dispose();
            Minimap = null;
            if (Stage == null)
            {
                return;
            }

            // EditMode のテストでは Destroy が使えないので、Play 中でないときは DestroyImmediate で消す。
            if (Application.isPlaying)
            {
                Destroy(Stage.gameObject);
            }
            else
            {
                DestroyImmediate(Stage.gameObject);
            }

            Stage = null;
        }

        private void Awake()
        {
            var problems = new List<string>();
            var data = Data.WithKitFiles();
            var content = LoadContent(data, problems);
            var movement = StandardMatch.ReadMovement(Source(data.Movement, ResourcePaths.MovementFile), problems);
            var combat = StandardMatch.ReadCombat(Source(data.Combat, ResourcePaths.CombatFile), content, problems);
            var economy = EconomyJson.Read(Source(data.Economy, ResourcePaths.EconomyFile), content, problems);
            var view = ViewJson.Read(Source(data.View, ResourcePaths.ViewFile), problems);
            var ai = AiJson.Read(Source(data.Ai, ResourcePaths.AiFile), content, problems);
            foreach (var problem in problems)
            {
                Debug.LogError(problem);
            }

            if (_text.Source == null && data.Strings != null)
            {
                if (StringTable.TryParse(data.Strings.text, warning => Debug.LogWarning($"{Log.Tag} {warning}"), out var table, out var error))
                {
                    Use(new TextLookup(() => table));
                }
                else
                {
                    Debug.LogError($"{Log.Tag} the strings '{data.Strings.name}' could not be read ({error}); showing the keys");
                }
            }

            var input = data.InputActions;
            if (input == null)
            {
                Debug.LogError($"{Log.Tag} no input actions at Resources/{ResourcePaths.PathIn(ResourcePaths.Folder, ResourcePaths.InputActionsFile)}.json; the game cannot be played");
                enabled = false;
                return;
            }

            try
            {
                Controls = Controls.Load(input.text);
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException)
            {
                Debug.LogError($"{Log.Tag} the input actions '{input.name}' could not be used: {e.Message}");
                enabled = false;
                return;
            }

            Begin(content, movement, combat, economy, view, ai);
        }

        private void OnEnable()
        {
            Controls?.Enable();
        }

        private void OnDisable()
        {
            Controls?.Disable();
        }

        private void OnDestroy()
        {
            Controls?.Dispose();
            Controls = null;
            Minimap?.Dispose();
            Minimap = null;
        }

        private void Update()
        {
            if (!IsReady)
            {
                return;
            }

            Tick(Controls.Read(), Time.deltaTime);
        }

        private void OnGUI()
        {
            if (!_drawOverlay || Match == null || Minimap?.Texture == null || Event.current.type != EventType.Repaint)
            {
                return;
            }

            var screen = new Vector2(Screen.width, Screen.height);
            var rect = Minimap.Place(View, screen, Stage.Frame);
            if (rect.width > 0f && rect.height > 0f)
            {
                GUI.DrawTexture(Flip(rect, screen.y), Minimap.Texture);
            }

            if (_dragging && Vector2.Distance(_dragStart, _pointer) > View.DragPixels)
            {
                var box = Flip(
                    Rect.MinMaxRect(Mathf.Min(_dragStart.x, _pointer.x), Mathf.Min(_dragStart.y, _pointer.y), Mathf.Max(_dragStart.x, _pointer.x), Mathf.Max(_dragStart.y, _pointer.y)),
                    screen.y);
                var color = GUI.color;
                GUI.color = Palette.RingColor;
                var white = Texture2D.whiteTexture;
                GUI.DrawTexture(new Rect(box.xMin, box.yMin, box.width, 1f), white);
                GUI.DrawTexture(new Rect(box.xMin, box.yMax - 1f, box.width, 1f), white);
                GUI.DrawTexture(new Rect(box.xMin, box.yMin, 1f, box.height), white);
                GUI.DrawTexture(new Rect(box.xMax - 1f, box.yMin, 1f, box.height), white);
                GUI.color = color;
            }
        }

        // 入力の座標は左下、IMGUI は左上が原点なので、縦を反転する。
        private static Rect Flip(Rect rect, float screenHeight)
        {
            return new Rect(rect.x, screenHeight - rect.y - rect.height, rect.width, rect.height);
        }

        private void EnsureCamera()
        {
            if (_camera != null)
            {
                return;
            }

            _camera = Camera.main;
            if (_camera == null)
            {
                _camera = new GameObject("Camera").AddComponent<Camera>();
            }
        }

        private void EnsureAudio()
        {
            if (_audio != null)
            {
                return;
            }

            _audio = GetComponent<AudioSource>();
            if (_audio == null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0f;
            }
        }
    }
}
