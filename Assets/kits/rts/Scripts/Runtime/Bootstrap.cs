using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Navigation;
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
        private readonly HashSet<int> _seen = new HashSet<int>();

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

        public GridMinimap Minimap { get; private set; }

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

        // 欄に入れた JSON。名前は ResourcePaths.DataFileNames。空の欄は Play の始めにキットの Resources/Rts のファイルで埋める。
        public DataFileSet Data => ResourcePaths.NewData()
            .Set(ResourcePaths.RulesFile, _rules.Asset)
            .Set(ResourcePaths.FactionsFile, _factions.Asset)
            .Set(ResourcePaths.TerrainFile, _terrain.Asset)
            .Set(ResourcePaths.ResourcesFile, _resources.Asset)
            .Set(ResourcePaths.UnitsFile, _units.Asset)
            .Set(ResourcePaths.BuildingsFile, _buildings.Asset)
            .Set(ResourcePaths.MapsFile, _maps.Asset)
            .Set(ResourcePaths.MovementFile, _movement.Asset)
            .Set(ResourcePaths.CombatFile, _combat.Asset)
            .Set(ResourcePaths.EconomyFile, _economy.Asset)
            .Set(ResourcePaths.ViewFile, _view.Asset)
            .Set(ResourcePaths.InputActionsFile, _inputActions.Asset)
            .Set(ResourcePaths.StringsFile, _strings.Asset)
            .Set(ResourcePaths.AiFile, _ai.Asset)
            .Set(ResourcePaths.VoiceFile, _voice.Asset);

        // シーンビルダーがキットの外の JSON を欄に入れる口。Play の Awake はここで入れたファイルを読む。
        // data は ResourcePaths.DataFileNames のすべての名前を持つ組 (ResourcePaths.NewData などで作る)。
        public void UseData(DataFileSet data)
        {
            _ = data ?? throw new ArgumentNullException(nameof(data));
            _rules = data[ResourcePaths.RulesFile];
            _factions = data[ResourcePaths.FactionsFile];
            _terrain = data[ResourcePaths.TerrainFile];
            _resources = data[ResourcePaths.ResourcesFile];
            _units = data[ResourcePaths.UnitsFile];
            _buildings = data[ResourcePaths.BuildingsFile];
            _maps = data[ResourcePaths.MapsFile];
            _movement = data[ResourcePaths.MovementFile];
            _combat = data[ResourcePaths.CombatFile];
            _economy = data[ResourcePaths.EconomyFile];
            _view = data[ResourcePaths.ViewFile];
            _inputActions = data[ResourcePaths.InputActionsFile];
            _strings = data[ResourcePaths.StringsFile];
            _ai = data[ResourcePaths.AiFile];
            _voice = data[ResourcePaths.VoiceFile];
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
        public static Content LoadContent(DataFileSet data, ICollection<string> problems)
        {
            _ = data ?? throw new ArgumentNullException(nameof(data));
            return ContentJson.Read(
                data.Source(ResourcePaths.RulesFile, ResourcePaths.Folder),
                data.Source(ResourcePaths.FactionsFile, ResourcePaths.Folder),
                data.Source(ResourcePaths.TerrainFile, ResourcePaths.Folder),
                data.Source(ResourcePaths.ResourcesFile, ResourcePaths.Folder),
                data.Source(ResourcePaths.UnitsFile, ResourcePaths.Folder),
                data.Source(ResourcePaths.BuildingsFile, ResourcePaths.Folder),
                data.Source(ResourcePaths.MapsFile, ResourcePaths.Folder),
                DefeatKinds.Standard(),
                problems);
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
            if (_audio == null)
            {
                _audio = KitStartup.EnsureAudio(gameObject);
            }

            _camera = KitStartup.EnsureCamera(_camera);
            NewGame();
        }

        // 試合を降ろし、BattleStage.Create が作った盤とミニマップを消す。OnDestroy もここを通る。
        // EditMode では OnDestroy が呼ばれないので、テストはここで終える。
        public void End()
        {
            DestroyView();
            Match = null;
            _seen.Clear();
            _previous.Clear();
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
            RememberSeen();
            _previous.Clear();
            _carry = 0f;
            _dragging = false;
            _minimapDrag = false;
            _lastClickId = 0;
            Mode = PointerMode.Select;
            PlacingBuildingId = null;

            Stage = BattleStage.Create(Match, _look, _text, View.HealthBar, View.Detail);
            Minimap = new GridMinimap(Match.Game.Map.Width, Match.Game.Map.Height);
            MinimapPaint.Repaint(Minimap, Match, PlayerFactionId, _look.Colors);
            CameraRig = new OverheadCamera(View.Camera, Stage.Frame, StartFocus());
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
            var minimapRect = GridMinimap.Place(View.Minimap, input.ScreenSize, Stage.Frame);
            var overMinimap = GridMinimap.TryPointAt(minimapRect, Stage.Frame, input.Pointer, out var minimapPoint);

            var pan = input.Pan;
            if (input.PointerInside && !_dragging && !_minimapDrag)
            {
                pan += CameraRig.EdgePan(input.Pointer, input.ScreenSize);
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
                _sounds.Command.Play(_audio);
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

            _sounds.Command.Play(_audio);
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

        // 撃破の音を鳴らすか。倒れた物はもう CanSee で引けないので、前の刻みの終わりに人の陣営から見えていたかで決める。霧の中の AI どうしの戦いを聞かせないため。
        public bool HearsDestruction(MatchEvent e)
        {
            return e.FactionId == PlayerFactionId || _seen.Contains(e.EntityId);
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
                    _sounds.Select.Play(_audio);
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
                    _sounds.Command.Play(_audio);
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

                _sounds.Select.Play(_audio);
                return;
            }

            _lastClickId = 0;
            if (id != 0 && game.TryFindBuilding(id, out var building) && building.FactionId == PlayerFactionId)
            {
                Selection.SelectBuilding(id);
                _sounds.Select.Play(_audio);
                return;
            }

            if (!additive)
            {
                Selection.Clear();
            }
        }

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
            _sounds.Select.Play(_audio);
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
            _sounds.Refused.Play(_audio);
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
                MinimapPaint.Repaint(Minimap, Match, PlayerFactionId, _look.Colors);
            }

            return game.Ended ? 1f : _carry / tick;
        }

        // 刻みを 1 つずつ進めて読むので、Events には前の刻みの後に刻みの外で起きたものと、この刻みのものだけが残っている。
        // 刻みで絞らないのは、刻みの外で起きたもの (Damage を直に呼んだときなど) は前の刻みの番号を持ち、絞ると読み落とすため。
        private void Report()
        {
            var game = Match.Game;
            foreach (var e in game.Events)
            {
                var line = RtsMatchLog.Describe(e);
                if (line != null)
                {
                    Debug.Log(line);
                }

                switch (e.Kind)
                {
                    case MatchEventKind.UnitDestroyed when HearsDestruction(e):
                        _sounds.UnitDestroyed.Play(_audio);
                        break;
                    case MatchEventKind.BuildingDestroyed when HearsDestruction(e):
                        _sounds.BuildingDestroyed.Play(_audio);
                        break;
                    case MatchEventKind.BuildingPlaced when e.FactionId == PlayerFactionId:
                        _sounds.BuildingPlaced.Play(_audio);
                        break;
                    case MatchEventKind.OrderRefused when e.FactionId == PlayerFactionId:
                        _sounds.Refused.Play(_audio);
                        break;
                    case MatchEventKind.Ended:
                        (e.FactionId != null && e.FactionId == PlayerFactionId ? _sounds.Won : _sounds.Lost).Play(_audio);
                        MatchEnded?.Invoke(e.FactionId);
                        break;
                }
            }

            foreach (var e in Match.Economy.Events)
            {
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
                    _sounds.Constructed.Play(_audio);
                }
                else if (e.Kind == EconomyEventKind.Produced)
                {
                    _sounds.Produced.Play(_audio);
                }
            }

            foreach (var shot in Match.Battle.Shots)
            {
                if (Match.CanSee(PlayerFactionId, shot.AttackerId) || Match.CanSee(PlayerFactionId, shot.TargetId))
                {
                    _sounds.Shot.Play(_audio);
                    break;
                }
            }

            Stepped?.Invoke(Match);
            Match.Battle.ClearShots();
            RememberSeen();
        }

        private void RememberSeen()
        {
            _seen.Clear();
            var game = Match.Game;
            foreach (var unit in game.Units)
            {
                if (unit.Alive && Match.CanSee(PlayerFactionId, unit.Id))
                {
                    _seen.Add(unit.Id);
                }
            }

            foreach (var building in game.Buildings)
            {
                if (building.Alive && Match.CanSee(PlayerFactionId, building.Id))
                {
                    _seen.Add(building.Id);
                }
            }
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
            Stage.ShowDetail(_camera);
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

            UnityObjects.DestroySafely(Stage.gameObject);
            Stage = null;
        }

        private void Awake()
        {
            var problems = new List<string>();
            var data = Data.WithResources(ResourcePaths.Folder);
            var content = LoadContent(data, problems);
            var movement = StandardMatch.ReadMovement(data.Source(ResourcePaths.MovementFile, ResourcePaths.Folder), problems);
            var combat = StandardMatch.ReadCombat(data.Source(ResourcePaths.CombatFile, ResourcePaths.Folder), content, problems);
            var economy = EconomyJson.Read(data.Source(ResourcePaths.EconomyFile, ResourcePaths.Folder), content, problems);
            var view = ViewJson.Read(data.Source(ResourcePaths.ViewFile, ResourcePaths.Folder), problems);
            var ai = AiJson.Read(data.Source(ResourcePaths.AiFile, ResourcePaths.Folder), content, problems);
            foreach (var problem in problems)
            {
                Debug.LogError(problem);
            }

            if (_text.Source == null)
            {
                var table = TextTableLoader.LoadSingle(data[ResourcePaths.StringsFile], Log.Tag);
                if (table != null)
                {
                    Use(new TextLookup(() => table));
                }
            }

            var inputPath = KitDataPaths.PathIn(ResourcePaths.Folder, ResourcePaths.InputActionsFile);
            if (!KitStartup.TryLoadControls(data[ResourcePaths.InputActionsFile], Log.Tag, inputPath, Controls.Load, out var controls, this))
            {
                enabled = false;
                return;
            }

            Controls = controls;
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
            End();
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
            var rect = GridMinimap.Place(View.Minimap, screen, Stage.Frame);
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
                GUI.color = _look.Colors.Selection;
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

    }
}
