using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Navigation;
using GameKit.Runtime;
using Tactics.Core;
using UnityEngine;

namespace Tactics.Runtime
{
    // 画面の文 (HUD) を持たないのは、キットの進行から表示の文と UI の型を外すため。ゲームは GameStarted で Game を受け取り、
    // そのイベントと状態 (Commander を含む) から自分の UI を作る。音・手触り・ポーズと設定・タッチ操作は同じ GameObject の KitHost に任せる。
    [RequireComponent(typeof(KitHost))]
    public sealed class Bootstrap : MonoBehaviour
    {
        // 設定の保存先のキーの頭。ほかのキットの音量や割り当てと混ざらないよう、キットの名前にする。
        public const string SettingsKeyPrefix = "Tactics";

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

        [SerializeField, Tooltip("出来事のキーごとの効果音の JSON。空ならキットの Resources/" + ResourcePaths.SoundsPath + ".json")]
        private AssetOverride<TextAsset> _soundList;

        [SerializeField, Tooltip("大きな出来事の振動・ヒットストップ・音の JSON。空ならキットの Resources/" + ResourcePaths.FeedbackPath + ".json")]
        private AssetOverride<TextAsset> _feedback;

        [SerializeField, Tooltip("タッチ操作の並べ方の JSON。空ならキットの Resources/" + ResourcePaths.TouchControlsPath + ".json")]
        private AssetOverride<TextAsset> _touchControls;

        [SerializeField, Tooltip("効果音のクリップ。Id は sounds.json の key (confirm・cursor・won など)。空なら Resources のカタログを使い、それも無ければ鳴らさずに遊ぶ")]
        private SoundCatalog _soundCatalog;

        [SerializeField, Tooltip("BGM の一覧。遊んでいる間・勝ち・負けの曲を入れる。空なら Resources のカタログを使い、それも無ければ無音で遊ぶ")]
        private MusicCatalog _musicCatalog;

        [SerializeField]
        private Look _look = new Look();

        [SerializeField]
        private BoardStage _stage;

        [SerializeField]
        private Camera _camera;

        private KitHost _host;
        private SettingsMenuHost _watchedMenu;
        private float _enemyWait;

        // ポーズを閉じた最初のフレームの押下を捨てる。メニューを閉じた押下や、開く前に押していた分を、盤の操作として持ち込まないため。
        private bool _heldByPause;

        // 範囲とカーソルの出し直しを Tick の終わりにまとめる。Commander と自分のどちらが先に Game のイベントを受けても、
        // そろった後の Commander の状態を見て出すため。
        private bool _showDirty;

        // Game は移動と攻撃を 1 度の呼び出しで決めるので、歩きを見せている間に届いた攻撃・撃破・フェーズの音と記録を
        // 歩き終えてから順に出す。体力バーと撃破の消え方も、そのときの Sync まで待たせる。
        private readonly Queue<Action> _afterWalk = new Queue<Action>();

        public event Action<Game> GameStarted;

        // 鳴らした出来事のキー (SoundKeys)。字幕や画面の合図を付けるゲームが、音と同じ時に受け取れるようにする。
        public event Action<string> Cued;

        public Content Content { get; private set; }

        public Game Game { get; private set; }

        // GameStarted の前に新しい試合のものに替わる。
        public Commander Commander { get; private set; }

        public Controls Controls { get; private set; }

        public SoundSpec SoundSpec { get; private set; }

        public FeedbackSpec FeedbackSpec { get; private set; }

        public KitHost Host => _host;

        public bool IsPaused => _host != null && _host.IsPaused;

        public BoardStage Stage => _stage;

        public Camera Camera => _camera;

        public Look Look => _look;

        public SoundCatalog SoundCatalog => _soundCatalog;

        public MusicCatalog MusicCatalog => _musicCatalog;

        public bool IsReady => Game != null && Controls != null;

        // 欄に入れた JSON。空の欄は Play の始めにキットの Resources/Tactics のファイルで埋める。
        public DataFileSet Data => ResourcePaths.EmptyData()
            .Set(ResourcePaths.RulesFile, _rules.Asset)
            .Set(ResourcePaths.TerrainFile, _terrain.Asset)
            .Set(ResourcePaths.UnitsFile, _units.Asset)
            .Set(ResourcePaths.AiFile, _ai.Asset)
            .Set(ResourcePaths.MapFile, _map.Asset)
            .Set(ResourcePaths.InputActionsFile, _inputActions.Asset)
            .Set(ResourcePaths.SoundsFile, _soundList.Asset)
            .Set(ResourcePaths.FeedbackFile, _feedback.Asset);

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
            _soundList = data[ResourcePaths.SoundsFile];
            _feedback = data[ResourcePaths.FeedbackFile];
        }

        // Play の前に入れる。Play の途中で入れても、KitHost とつないだ後は使われない。
        public void UseCatalogs(SoundCatalog sounds, MusicCatalog music)
        {
            _soundCatalog = sounds;
            _musicCatalog = music;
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

        // 読めない sounds.json はどのキーにも既定の行を置いた組に戻し、誤りの場所は problems に残す。音の誤りで遊べなくしないため。
        public static SoundSpec LoadSounds(DataFileSet data, ICollection<string> problems)
        {
            var all = RequireData(data).WithResources(ResourcePaths.Folder);
            return ContentSourceReader.ReadOr(
                all.Source(ResourcePaths.SoundsFile, ResourcePaths.Folder), SoundJson.Parse, SoundKeys.Defaults, Log.Tag, problems);
        }

        // 読めない feedback.json は行の無い組に戻す。行の無い出来事は音だけを鳴らす。
        public static FeedbackSpec LoadFeedback(DataFileSet data, ICollection<string> problems)
        {
            var all = RequireData(data).WithResources(ResourcePaths.Folder);
            return ContentSourceReader.ReadOr(
                all.Source(ResourcePaths.FeedbackFile, ResourcePaths.Folder), FeedbackJson.Parse, FeedbackSpec.Default, Log.Tag, problems);
        }

        // 割り当てのマップを渡すのは、渡さなければ KitHost が "Player" を探し、ポーズの間にキットのマップを止めないため。
        public static KitHostOptions HostOptions(Controls controls)
        {
            if (controls == null)
            {
                throw new ArgumentNullException(nameof(controls));
            }

            return new KitHostOptions(SettingsKeyPrefix, controls.Actions, Controls.MapName, controls.Pause);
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
            Begin(content, null);
        }

        // controls を渡すと、まだ用意していない KitHost をキットの保存先で用意してつなぐ。先に Prepare した KitHost はそのまま使う。
        // controls は呼んだ側が持ち続け、この部品が消えるときに一緒に捨てる。
        public void Begin(Content content, Controls controls)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            if (controls != null)
            {
                Controls = controls;
            }

            EnsureCamera();
            ConnectHost();
            NewGame();
        }

        public void NewGame()
        {
            if (Content == null)
            {
                throw new InvalidOperationException("Begin with the content before starting a game");
            }

            var wasPaused = IsPaused;
            if (Game != null)
            {
                Unsubscribe(Game, Commander);

                // 前の試合のポーズで止めた時間・ヒットストップ・振動を持ち越さない。
                if (_host != null && _host.IsPrepared)
                {
                    _host.Settle();
                }
            }

            _afterWalk.Clear();
            _heldByPause = wasPaused;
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
            PlayMusic(MusicCue.Match);
            Game.Start();
            ShowCommander();
            GameStarted?.Invoke(Game);
        }

        // ゲームの UI のボタンからも呼べる。用意した KitHost が無ければ何もしない。
        public bool TogglePause()
        {
            return _host != null && _host.TogglePause();
        }

        public void Tick(Command? command, bool restart, float deltaSeconds)
        {
            Tick(command, restart, false, deltaSeconds);
        }

        // 1 フレーム分を進める。入力機器を読まずに操作と経過秒を受けるのは、EditMode のテストからも Play と同じ手順で進めるため。
        public void Tick(Command? command, bool restart, bool pause, float deltaSeconds)
        {
            if (Game == null)
            {
                throw new InvalidOperationException("Begin with the content before ticking");
            }

            if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds) || deltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            if (IsPaused)
            {
                HoldForPause();

                // 画面があれば閉じるのは画面に任せる。画面の中の Escape は前のページへ戻る操作なので、ここで閉じると戻れなくなる。
                if (pause && _host.PauseScreen == null)
                {
                    _host.TogglePause();
                }

                return;
            }

            if (_heldByPause)
            {
                _heldByPause = false;
                command = null;
                restart = false;
                pause = false;
            }

            if (pause && WantsPause(command, restart) && TogglePause())
            {
                HoldForPause();
                return;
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

        // Escape は取り消しにも、パッドの Start はやり直しにも割り当ててあるので、選んでいる駒の取り消しと決着の後のやり直しを先にする。
        private bool WantsPause(Command? command, bool restart)
        {
            if (Game.Phase == Phase.Ended)
            {
                return !restart;
            }

            var cancelling = command.HasValue && command.Value.Kind == CommandKind.Cancel && Commander.CanCancel;
            return !cancelling;
        }

        private void HoldForPause()
        {
            _heldByPause = true;
            Controls?.Repeat.Reset();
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
                    Cue(SoundKeys.Confirm);
                    break;
                case CommandKind.Cancel:
                    // 取り消しは UnitMoved を出さないので、歩きの途中なら打ち切り、Sync で元のマスへ置き直させる。
                    _stage.StopAnimating();
                    Cue(SoundKeys.Cancel);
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

        // feedback.json に行のある出来事は FeedbackPlayer に任せ、行の sound で鳴らす。行の無い出来事と、行に sound の無い出来事は音だけを鳴らす。
        private void Cue(string key)
        {
            var feedback = _host != null ? _host.Feedback : null;
            var entry = feedback != null ? feedback.Spec.Find(key) : null;
            if (entry != null)
            {
                feedback.Play(key);
            }

            if (entry == null || !entry.HasSound)
            {
                var sounds = _host != null ? _host.Sounds : null;
                if (sounds != null)
                {
                    sounds.Play(key);
                }
            }

            Cued?.Invoke(key);
        }

        private void PlayMusic(MusicCue cue)
        {
            var music = _host != null ? _host.Music : null;
            if (music != null)
            {
                music.Play(cue);
            }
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

            if (!KitStartup.TryLoadControls(
                data[ResourcePaths.InputActionsFile], Log.Tag, ResourcePaths.InputActionsPath, json => Controls.Load(json, content.Rules), out var controls, this))
            {
                enabled = false;
                return;
            }

            Begin(content, controls);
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

            UnwatchPauseScreen();

            // メニューが止めたアクションを戻すのに入力の定義を使うので、定義を捨てる前に閉じる。
            if (_host != null && _host.IsPrepared)
            {
                _host.Settle();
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
            Tick(Controls.Read(delta), Controls.ReadRestart(), Controls.ReadPause(), delta);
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

        // 入力の定義が無ければ保存先と止めるマップを決められないので、controls を受けていないときは用意しない。
        private void ConnectHost()
        {
            if (_host == null)
            {
                _host = GetComponent<KitHost>();
            }

            // RequireComponent より前に組んだシーンには KitHost が無いので、組み直さなくても音とポーズが出るよう足す。
            if (_host == null && Controls != null)
            {
                _host = gameObject.AddComponent<KitHost>();
            }

            if (_host == null)
            {
                return;
            }

            if (!_host.IsPrepared)
            {
                if (Controls == null)
                {
                    return;
                }

                UseKitTouchControls();
                _host.Prepare(HostOptions(Controls));
            }

            // KitHost の Update は Pause の押下でそのまま開け閉めする。Escape とパッドの Start はこのキットでは取り消しとやり直しも兼ねるので、
            // 止めておいて、盤と決着を見てから Tick で開く。
            _host.enabled = false;
            UsePresentationData();
            WatchPauseScreen();
        }

        // KitHost は欄が空なら Resources/Tuning の並べ方を読むので、その読み口でキットの並べ方を渡す。キットの操作 (カーソル・決定・取り消し・ターン終了・ポーズ) に合わせるため。
        // KitHost の欄に入れた並べ方は読み口より先に使われるので、作り手が決めた並べ方は替えない。
        private void UseKitTouchControls()
        {
            var touch = _touchControls.IsSet ? _touchControls.Asset : Resources.Load<TextAsset>(ResourcePaths.TouchControlsPath);
            if (touch == null)
            {
                return;
            }

            var fallback = _host.ResourceReader;
            _host.ResourceReader = path => string.Equals(path, TouchControlsJson.ResourcePath, StringComparison.Ordinal)
                ? touch
                : (fallback != null ? fallback(path) : Resources.Load<TextAsset>(path));
        }

        private void UsePresentationData()
        {
            var problems = new List<string>();
            SoundSpec = LoadSounds(Data, problems);
            FeedbackSpec = LoadFeedback(Data, problems);
            foreach (var problem in problems)
            {
                Debug.LogError(problem, this);
            }

            var sounds = _host.Sounds;
            if (sounds != null)
            {
                sounds.Use(SoundSpec);
                if (_soundCatalog != null)
                {
                    sounds.Catalog = _soundCatalog;
                }
            }

            var feedback = _host.Feedback;
            if (feedback != null)
            {
                feedback.Use(FeedbackSpec);
            }

            var music = _host.Music;
            if (music != null && _musicCatalog != null)
            {
                music.Catalog = _musicCatalog;
            }
        }

        // 仮の画面は閉じている間も Escape とパッドの Start で開くので、開いている間だけ動かす。取り消しとやり直しの押下でポーズが開かないようにするため。
        private void WatchPauseScreen()
        {
            UnwatchPauseScreen();
            var menu = _host.PauseMenu;
            var screen = _host.PauseScreen;
            if (menu == null || screen == null)
            {
                return;
            }

            _watchedMenu = menu;
            menu.Opened += OnPauseOpened;
            menu.Closed += OnPauseClosed;
            screen.enabled = menu.IsOpen;
        }

        private void UnwatchPauseScreen()
        {
            if (_watchedMenu is null)
            {
                return;
            }

            _watchedMenu.Opened -= OnPauseOpened;
            _watchedMenu.Closed -= OnPauseClosed;
            _watchedMenu = null;
        }

        private void OnPauseOpened()
        {
            ShowPauseScreen(true);
        }

        private void OnPauseClosed()
        {
            ShowPauseScreen(false);
        }

        private void ShowPauseScreen(bool shown)
        {
            var screen = _host != null ? _host.PauseScreen : null;
            if (screen != null)
            {
                screen.enabled = shown;
            }
        }

        private static DataFileSet RequireData(DataFileSet data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            foreach (var name in ResourcePaths.Files)
            {
                if (!data.Contains(name))
                {
                    throw new ArgumentException("the data set has no '" + name + "' file; make it with ResourcePaths.EmptyData or DataIn", nameof(data));
                }
            }

            return data;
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
                Cue(SoundKeys.TurnStarted);
                Debug.Log(Log.TurnStarted(turn, team));
            });
        }

        private void OnUnitMoved(Unit unit, IReadOnlyList<Cell> path)
        {
            // 前の歩きに待たせた攻撃は、次の歩きより前に見せ終える。
            _stage.StopAnimating();
            ShowWhenWalked();
            _stage.Walk(unit, path);
            Cue(SoundKeys.Move);
        }

        private void OnUnitAttacked(Strike strike)
        {
            ShowAfterWalk(() =>
            {
                Cue(SoundKeys.Attack);
                if (strike.Damage > 0)
                {
                    Cue(SoundKeys.Hit);
                }
            });
        }

        private void OnUnitKilled(Unit unit)
        {
            var turn = Game.Turn;
            var cell = unit.Cell;
            ShowAfterWalk(() =>
            {
                Cue(SoundKeys.Killed);
                Debug.Log(Log.UnitDefeated(turn, unit.Team, unit.Kind.Id, cell));
            });
        }

        private void OnEnded(Outcome outcome)
        {
            _showDirty = true;
            var turn = Game.Turn;
            ShowAfterWalk(() =>
            {
                var won = outcome == Outcome.Won;
                Cue(won ? SoundKeys.Won : SoundKeys.Lost);
                PlayMusic(won ? MusicCue.Victory : MusicCue.Defeat);
                var winner = won ? Faction.Player : Faction.Enemy;
                Debug.Log(Log.Ended(turn, winner, outcome == Outcome.TurnLimit));
            });
        }

        private void OnCursorMoved(Cell cell)
        {
            _showDirty = true;
            Cue(SoundKeys.Cursor);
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
