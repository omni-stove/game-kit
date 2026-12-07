using System;
using System.Collections.Generic;
using GameKit.Navigation;
using GameKit.Runtime;
using Tactics.Core;
using UnityEngine;

namespace Tactics.Runtime
{
    // 画面の文 (HUD) を持たないのは、キットの進行から表示の文と UI の型を外すため。ゲームは GameStarted で Game を受け取り、
    // そのイベントと状態 (Commander を含む) から自分の UI を作る。
    public sealed class Bootstrap : MonoBehaviour
    {
        [SerializeField]
        private AssetOverride<TextAsset> _rules;

        [SerializeField]
        private AssetOverride<TextAsset> _terrain;

        [SerializeField]
        private AssetOverride<TextAsset> _units;

        [SerializeField]
        private AssetOverride<TextAsset> _ai;

        [SerializeField]
        private AssetOverride<TextAsset> _map;

        [SerializeField]
        private AssetOverride<TextAsset> _inputActions;

        [SerializeField]
        private Look _look = new Look();

        [SerializeField]
        private Sounds _sounds = new Sounds();

        [SerializeField]
        private BoardStage _stage;

        [SerializeField]
        private Camera _camera;

        private AudioSource _audio;
        private float _enemyWait;

        // 範囲とカーソルの出し直しを Tick の終わりにまとめる。Commander と自分のどちらが先に Game のイベントを受けても、
        // そろった後の Commander の状態を見て出すため。
        private bool _showDirty;

        // Game は移動と攻撃を 1 度の呼び出しで決めるので、歩きを見せている間に届いた攻撃・撃破・フェーズの音と記録を
        // 歩き終えてから順に出す。体力バーと撃破の消え方も、そのときの Sync まで待たせる。
        private readonly Queue<Action> _afterWalk = new Queue<Action>();

        public event Action<Game> GameStarted;

        public Content Content { get; private set; }

        public Game Game { get; private set; }

        // GameStarted の前に新しい試合のものに替わる。
        public Commander Commander { get; private set; }

        public Controls Controls { get; private set; }

        public BoardStage Stage => _stage;

        public Camera Camera => _camera;

        public Look Look => _look;

        public Sounds Sounds => _sounds;

        public bool IsReady => Game != null && Controls != null;

        // 欄に入れた JSON。空の欄は Play の始めにキットの Resources/Tactics のファイルで埋める。
        public DataFileSet Data => ResourcePaths.EmptyData()
            .Set(ResourcePaths.RulesFile, _rules.Asset)
            .Set(ResourcePaths.TerrainFile, _terrain.Asset)
            .Set(ResourcePaths.UnitsFile, _units.Asset)
            .Set(ResourcePaths.AiFile, _ai.Asset)
            .Set(ResourcePaths.MapFile, _map.Asset)
            .Set(ResourcePaths.InputActionsFile, _inputActions.Asset);

        public void Wire(BoardStage stage, Camera camera)
        {
            _stage = stage;
            _camera = camera;
        }

        // シーンビルダーがキットの外の JSON を欄に入れる口。Play の Awake はここで入れたファイルを読む。
        public void UseData(DataFileSet data)
        {
            data = data ?? ResourcePaths.EmptyData();
            _rules = data[ResourcePaths.RulesFile];
            _terrain = data[ResourcePaths.TerrainFile];
            _units = data[ResourcePaths.UnitsFile];
            _ai = data[ResourcePaths.AiFile];
            _map = data[ResourcePaths.MapFile];
            _inputActions = data[ResourcePaths.InputActionsFile];
        }

        // シーンの組み立てと Play で同じ読み方をするよう、読む元を差し替えの参照か Resources から決めるところまでをここに置く。
        public static Content LoadContent(
            TextAsset rules, TextAsset terrain, TextAsset units, TextAsset ai, TextAsset map, ICollection<string> problems)
        {
            return ContentJson.Read(
                KitDataPaths.Source(rules, ResourcePaths.RulesPath),
                KitDataPaths.Source(terrain, ResourcePaths.TerrainPath),
                KitDataPaths.Source(units, ResourcePaths.UnitsPath),
                KitDataPaths.Source(ai, ResourcePaths.AiPath),
                KitDataPaths.Source(map, ResourcePaths.MapPath),
                problems);
        }

        public static Content LoadContent(DataFileSet data, ICollection<string> problems)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            return LoadContent(
                data[ResourcePaths.RulesFile],
                data[ResourcePaths.TerrainFile],
                data[ResourcePaths.UnitsFile],
                data[ResourcePaths.AiFile],
                data[ResourcePaths.MapFile],
                problems);
        }

        public static Content LoadContentFromResources(ICollection<string> problems)
        {
            return LoadContent(ResourcePaths.KitData, problems);
        }

        // 盤の中心 (center) から rules の cameraOffset だけ離して置き、中心を向かせる。シーンの組み立てと Play で同じ置き方にするため。
        public static void Aim(Camera camera, Vector3 center, RulesSpec rules)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            var offset = rules.CameraOffset;
            camera.transform.position = center + new Vector3(offset.X, offset.Y, offset.Z);
            camera.transform.LookAt(center, Vector3.up);
        }

        // Awake を通さずに内容を渡して始める。EditMode では Awake が呼ばれないので、テストはここから始める。
        public void Begin(Content content)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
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

            if (Game != null)
            {
                Unsubscribe(Game, Commander);
            }

            _afterWalk.Clear();
            Game = new Game(Content, new UtilityAi());

            // 自分より先に Commander を Game のイベントにつなぐ。フェーズの始まりで Commander が Browse に戻ってから、こちらが出し直すため。
            Commander = new Commander(Game);
            Subscribe(Game, Commander);
            EnsureStage();
            _stage.Place(Game);
            if (_camera != null)
            {
                Aim(_camera, _stage.transform.position, Content.Rules);
            }

            _enemyWait = Content.Rules.EnemyStepSeconds;
            Game.Start();
            ShowCommander();
            GameStarted?.Invoke(Game);
        }

        // 1 フレーム分を進める。入力機器を読まずに操作と経過秒を受けるのは、EditMode のテストからも Play と同じ手順で進めるため。
        public void Tick(Command? command, bool restart, float deltaSeconds)
        {
            if (Game == null)
            {
                throw new InvalidOperationException("Begin with the content before ticking");
            }

            if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds) || deltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            // 決着を見てから操作を読む。決着させた決定 (Enter) と同じフレームの押下で、遊び直してしまわないようにするため。
            if (Game.Phase == Phase.Ended)
            {
                if (restart)
                {
                    NewGame();
                    return;
                }

                _stage.Animate(deltaSeconds);
                ShowWhenWalked();
                return;
            }

            var animating = _stage.Animate(deltaSeconds);
            switch (Game.Phase)
            {
                case Phase.Player:
                    if (command.HasValue)
                    {
                        Command(command.Value);
                    }

                    break;
                case Phase.Enemy:
                    StepEnemyWhenDue(animating, deltaSeconds);
                    break;
            }

            ShowWhenWalked();
            if (_showDirty)
            {
                ShowCommander();
            }
        }

        private void ShowWhenWalked()
        {
            if (_stage.IsAnimating)
            {
                return;
            }

            while (_afterWalk.Count > 0)
            {
                _afterWalk.Dequeue()();
            }

            _stage.Sync(Game);
        }

        private void ShowAfterWalk(Action show)
        {
            if (_stage.IsAnimating)
            {
                _afterWalk.Enqueue(show);
                return;
            }

            show();
        }

        private void Command(Command command)
        {
            if (!Commander.Handle(command))
            {
                return;
            }

            switch (command.Kind)
            {
                case CommandKind.Confirm:
                    _sounds.Confirm.Play(_audio);
                    break;
                case CommandKind.Cancel:
                    // 取り消しは UnitMoved を出さないので、歩きの途中なら打ち切り、Sync で元のマスへ置き直させる。
                    _stage.StopAnimating();
                    _sounds.Cancel.Play(_audio);
                    break;
            }
        }

        // 移動を見せている間は数えない。間隔は 1 体の歩きを見せ終えてからの待ちにするため。
        private void StepEnemyWhenDue(bool animating, float deltaSeconds)
        {
            if (animating)
            {
                return;
            }

            _enemyWait -= deltaSeconds;
            if (_enemyWait > 0f)
            {
                return;
            }

            _enemyWait = Content.Rules.EnemyStepSeconds;
            Game.StepEnemy();
        }

        private void ShowCommander()
        {
            _showDirty = false;
            if (!Commander.IsAccepting)
            {
                _stage.HideRanges();
                _stage.HideCursor();
                return;
            }

            // Browse で乗せた敵の脅威範囲も、ChooseTarget の届くマスも、攻撃の板で見せる。
            var kind = Commander.Mode == CommanderMode.ChooseMove ? Highlight.Move : Highlight.Attack;
            _stage.HideRange(kind == Highlight.Move ? Highlight.Attack : Highlight.Move);
            _stage.ShowRange(kind, Commander.Range);
            _stage.ShowCursor(Commander.Cursor);
        }

        private void Awake()
        {
            var problems = new List<string>();
            var data = Data.WithResources(ResourcePaths.Folder);
            var content = LoadContent(data, problems);
            foreach (var problem in problems)
            {
                Debug.LogError(problem);
            }

            var input = data[ResourcePaths.InputActionsFile];
            if (input == null)
            {
                Debug.LogError($"{Log.Tag} no input actions at Resources/{ResourcePaths.InputActionsPath}.json; the game cannot be played");
                enabled = false;
                return;
            }

            try
            {
                Controls = Controls.Load(input.text, content.Rules);
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException)
            {
                Debug.LogError($"{Log.Tag} the input actions '{input.name}' could not be used: {e.Message}");
                enabled = false;
                return;
            }

            Begin(content);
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
            if (Game != null)
            {
                Unsubscribe(Game, Commander);
            }

            Controls?.Dispose();
            Controls = null;
        }

        private void Update()
        {
            if (!IsReady)
            {
                return;
            }

            var delta = Time.deltaTime;
            Tick(Controls.Read(delta), Controls.ReadRestart(), delta);
        }

        private void EnsureStage()
        {
            if (_stage != null && _stage.Fits(Game, _look))
            {
                return;
            }

            // 盤やユニットの数、差し替えの見た目がシーンを組んだときと違えば、組み直さなくても遊べるよう Play の間だけ作り直す。
            if (_stage != null)
            {
                Debug.LogWarning($"{Log.Tag} the stage in the scene does not match the map or the look; rebuilding it for this play (rerun the scene builder to keep it)");
                UnityObjects.DestroySafely(_stage.gameObject);
            }

            _stage = BoardStage.Create(Game, _look);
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

        private void Subscribe(Game game, Commander commander)
        {
            game.PhaseStarted += OnPhaseStarted;
            game.UnitMoved += OnUnitMoved;
            game.UnitAttacked += OnUnitAttacked;
            game.UnitKilled += OnUnitKilled;
            game.Ended += OnEnded;
            commander.CursorMoved += OnCursorMoved;
            commander.ModeChanged += OnModeChanged;
            commander.RangeChanged += OnRangeChanged;
        }

        private void Unsubscribe(Game game, Commander commander)
        {
            game.PhaseStarted -= OnPhaseStarted;
            game.UnitMoved -= OnUnitMoved;
            game.UnitAttacked -= OnUnitAttacked;
            game.UnitKilled -= OnUnitKilled;
            game.Ended -= OnEnded;
            if (commander == null)
            {
                return;
            }

            commander.CursorMoved -= OnCursorMoved;
            commander.ModeChanged -= OnModeChanged;
            commander.RangeChanged -= OnRangeChanged;
        }

        private void OnPhaseStarted(Phase phase, int turn)
        {
            _showDirty = true;
            if (phase == Phase.Enemy)
            {
                _enemyWait = Content.Rules.EnemyStepSeconds;
            }

            var team = phase == Phase.Player ? Faction.Player : Faction.Enemy;
            ShowAfterWalk(() =>
            {
                _sounds.TurnStarted.Play(_audio);
                Debug.Log(Log.TurnStarted(turn, team));
            });
        }

        private void OnUnitMoved(Unit unit, IReadOnlyList<Cell> path)
        {
            // 前の歩きに待たせた攻撃は、次の歩きより前に見せ終える。
            _stage.StopAnimating();
            ShowWhenWalked();
            _stage.Walk(unit, path);
            _sounds.Move.Play(_audio);
        }

        private void OnUnitAttacked(Strike strike)
        {
            ShowAfterWalk(() =>
            {
                _sounds.Attack.Play(_audio);
                if (strike.Damage > 0)
                {
                    _sounds.Hit.Play(_audio);
                }
            });
        }

        private void OnUnitKilled(Unit unit)
        {
            var turn = Game.Turn;
            var cell = unit.Cell;
            ShowAfterWalk(() =>
            {
                _sounds.Killed.Play(_audio);
                Debug.Log(Log.UnitDefeated(turn, unit.Team, unit.Kind.Id, cell));
            });
        }

        private void OnEnded(Outcome outcome)
        {
            _showDirty = true;
            var turn = Game.Turn;
            ShowAfterWalk(() =>
            {
                (outcome == Outcome.Won ? _sounds.Won : _sounds.Lost).Play(_audio);
                var winner = outcome == Outcome.Won ? Faction.Player : Faction.Enemy;
                Debug.Log(Log.Ended(turn, winner, outcome == Outcome.TurnLimit));
            });
        }

        private void OnCursorMoved(Cell cell)
        {
            _showDirty = true;
            _sounds.Cursor.Play(_audio);
        }

        private void OnModeChanged(CommanderMode mode)
        {
            _showDirty = true;
        }

        private void OnRangeChanged(IReadOnlyList<Cell> range)
        {
            _showDirty = true;
        }
    }
}
