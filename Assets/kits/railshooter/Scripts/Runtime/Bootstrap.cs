using System;
using System.Collections.Generic;
using GameKit.Runtime;
using RailShooter.Core;
using UnityEngine;
using ContentSourceReader = GameKit.Core.ContentSourceReader;
using FeedbackJson = GameKit.Core.FeedbackJson;
using FeedbackSpec = GameKit.Core.FeedbackSpec;
using MusicCue = GameKit.Core.MusicCue;
using SoundJson = GameKit.Core.SoundJson;
using SoundSpec = GameKit.Core.SoundSpec;
using TouchControlsJson = GameKit.Core.TouchControlsJson;

namespace RailShooter.Runtime
{
    // 画面の文 (HUD) を持たないのは、キットの進行から表示の文と UI の型を外すため。ゲームは GameStarted で Game を受け取り、
    // そのイベントと状態から自分の UI を作る。音・手触り・BGM・ポーズは core の KitHost に用意させ、出来事のキーを渡すだけにする。
    public sealed class Bootstrap : MonoBehaviour
    {
        // 設定の保存先のキーの頭。キット同士で音量や割り当ての保存が混ざらないよう、キットの名前にする。
        public const string SettingsKeyPrefix = "RailShooter";

        [SerializeField]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField]
        private AssetOverride<TextAsset> _paths;

        [SerializeField]
        private AssetOverride<TextAsset> _enemies;

        [SerializeField]
        private AssetOverride<TextAsset> _stages;

        [SerializeField]
        private AssetOverride<TextAsset> _view;

        [SerializeField]
        private AssetOverride<TextAsset> _inputActions;

        [SerializeField, Tooltip("出来事のキーごとの効果音の JSON。空ならキットの Resources/" + ResourcePaths.SoundsPath)]
        private AssetOverride<TextAsset> _sounds;

        [SerializeField, Tooltip("大きな出来事の手触り (ヒットストップ・振動・音) の JSON。空ならキットの Resources/" + ResourcePaths.FeedbackPath)]
        private AssetOverride<TextAsset> _feedback;

        [SerializeField, Tooltip("タッチ操作の並べ方の JSON。空ならキットの Resources/" + ResourcePaths.TouchControlsPath + "。Touchscreen の無い機器では出さない")]
        private AssetOverride<TextAsset> _touchControls;

        [SerializeField, Tooltip("sounds.json の clips の Id ごとの効果音。空なら Resources のカタログを使い、それも無ければ音を鳴らさずに遊ぶ")]
        private SoundCatalog _soundCatalog;

        [SerializeField, Tooltip("遊んでいる間・勝ち・負けの曲の一覧。空なら Resources のカタログを使い、それも無ければ BGM を鳴らさずに遊ぶ")]
        private MusicCatalog _musicCatalog;

        [SerializeField]
        private Look _look = new Look();

        [SerializeField]
        private Camera _camera;

        [SerializeField, Tooltip("遊ぶステージの id (stages.json)。空か見つからなければ stages.json の先頭のステージ")]
        private string _stageId = StageCatalog.OpeningId;

        private GameKit.Core.FrameClock<InputFrame> _step;
        private UnityEngine.Vector2 _pendingMouseAim;
        private KitHost _host;

        public event Action<Game> GameStarted;

        public Content Content { get; private set; }

        public ViewSpec View { get; private set; }

        public Game Game { get; private set; }

        public Chase Chase { get; private set; }

        public RailStage Stage { get; private set; }

        public Controls Controls { get; private set; }

        public Camera Camera => _camera;

        public Look Look => _look;

        public SoundCatalog SoundCatalog => _soundCatalog;

        public MusicCatalog MusicCatalog => _musicCatalog;

        // PrepareHost の前は null。ゲームは音・手触り・BGM・ポーズの部品をここから引き、ポーズの画面を作る。
        public KitHost Host => _host;

        public bool IsPaused => _host != null && _host.IsPaused;

        public string StageId => _stageId;

        public bool IsReady => Game != null && Controls != null;

        // 差し替えの欄に入っている JSON。空の欄は null で、Play ではキットの Resources/RailShooter のファイルを読む。
        public DataFileSet Files => ResourcePaths.NewFiles()
            .Set(ResourcePaths.TuningFile, _tuning.Asset)
            .Set(ResourcePaths.PathsFile, _paths.Asset)
            .Set(ResourcePaths.EnemiesFile, _enemies.Asset)
            .Set(ResourcePaths.StagesFile, _stages.Asset)
            .Set(ResourcePaths.ViewFile, _view.Asset)
            .Set(ResourcePaths.InputActionsFile, _inputActions.Asset)
            .Set(ResourcePaths.SoundsFile, _sounds.Asset)
            .Set(ResourcePaths.FeedbackFile, _feedback.Asset)
            .Set(ResourcePaths.TouchControlsFile, _touchControls.Asset);

        public void Wire(Camera camera)
        {
            _camera = camera;
        }

        // 読むのは Awake の 1 度だけなので、シーンを組むときに入れる。Play の途中で入れても次に Play するまで使われない。
        // files は ResourcePaths.DataFiles の名前をすべて持つ組 (ResourcePaths.NewFiles か FilesIn で作る)。
        public void Use(DataFileSet files)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            // 1 つでも名前が欠けていれば、どの欄も替えずに断る。
            foreach (var name in ResourcePaths.DataFiles)
            {
                _ = files[name];
            }

            _tuning = files[ResourcePaths.TuningFile];
            _paths = files[ResourcePaths.PathsFile];
            _enemies = files[ResourcePaths.EnemiesFile];
            _stages = files[ResourcePaths.StagesFile];
            _view = files[ResourcePaths.ViewFile];
            _inputActions = files[ResourcePaths.InputActionsFile];
            _sounds = files[ResourcePaths.SoundsFile];
            _feedback = files[ResourcePaths.FeedbackFile];
            _touchControls = files[ResourcePaths.TouchControlsFile];
        }

        // 音のカタログは Awake の後に入れても、次に PrepareHost するまで使われない。
        public void UseSounds(SoundCatalog catalog)
        {
            _soundCatalog = catalog;
        }

        public void UseMusic(MusicCatalog catalog)
        {
            _musicCatalog = catalog;
        }

        // ここで有るかを確かめないのは、Prepare の前で中身をまだ読んでいないことがあるため。無い id は NewGame が先頭のステージに戻す。
        public void UseStage(string stageId)
        {
            _stageId = stageId?.Trim();
        }

        // シーンの組み立てと Play で同じ読み方をするよう、読む元を差し替えの参照か Resources から決めるところまでをここに置く。
        public static Content LoadContent(DataFileSet files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            return ContentJson.Read(
                Source(files, ResourcePaths.TuningFile),
                Source(files, ResourcePaths.PathsFile),
                Source(files, ResourcePaths.EnemiesFile),
                Source(files, ResourcePaths.StagesFile),
                problems);
        }

        public static ViewSpec LoadView(DataFileSet files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            return ViewJson.Read(Source(files, ResourcePaths.ViewFile), problems);
        }

        // 読めなければ行の無い組に戻し、誤りの場所を problems に残す。行が無くてもカタログの Id のとおりには鳴り、音が無くても遊べるので止めない。
        public static SoundSpec LoadSounds(DataFileSet files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            return ContentSourceReader.ReadOr(Source(files, ResourcePaths.SoundsFile), SoundJson.Parse, SoundSpec.Default, Log.Tag, problems);
        }

        // 読めなければ何も出さない空の組に戻し、誤りの場所を problems に残す。手触りが無くても遊べるので止めない。
        public static FeedbackSpec LoadFeedback(DataFileSet files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            return ContentSourceReader.ReadOr(Source(files, ResourcePaths.FeedbackFile), FeedbackJson.Parse, FeedbackSpec.Default, Log.Tag, problems);
        }

        public static Content LoadContentFromResources(ICollection<string> problems)
        {
            return LoadContent(ResourcePaths.NewFiles(), problems);
        }

        // Awake の外でも同じ読み方を確かめられるよう、差し替えの参照を先に見て空なら Resources を読むところを分ける。
        public Content ReadContent(ICollection<string> problems)
        {
            return LoadContent(Files, problems);
        }

        public ViewSpec ReadView(ICollection<string> problems)
        {
            return LoadView(Files, problems);
        }

        public SoundSpec ReadSounds(ICollection<string> problems)
        {
            return LoadSounds(Files, problems);
        }

        public FeedbackSpec ReadFeedback(ICollection<string> problems)
        {
            return LoadFeedback(Files, problems);
        }

        public TextAsset ResolveInputActions()
        {
            return _inputActions.Resolve(() => Resources.Load<TextAsset>(ResourcePaths.InputActionsPath));
        }

        public TextAsset ResolveTouchControls()
        {
            return _touchControls.Resolve(() => Resources.Load<TextAsset>(ResourcePaths.TouchControlsPath));
        }

        // 欄の id のステージが無ければ、遊べないまま止めずに先頭のステージで始め、その旨を problems に残す。
        public static StageSpec PickStage(Content content, string stageId, ICollection<string> problems)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            var stages = content.Stages.Stages;
            if (stages.Count == 0)
            {
                problems.Add(Log.Tag + " stages.json has no stage to fly");
                return null;
            }

            if (!string.IsNullOrWhiteSpace(stageId) && content.Stages.Contains(stageId.Trim()))
            {
                return content.Stages.Find(stageId.Trim());
            }

            if (!string.IsNullOrWhiteSpace(stageId))
            {
                problems.Add(Log.Tag + " no stage '" + stageId + "' in stages.json; flying '" + stages[0].Id + "' instead");
            }

            return stages[0];
        }

        // Awake を通さなくても (シーンの組み立てやテストから) 遊び始められるよう、読み込みと始めを分ける。
        public bool Prepare(ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            Content = ReadContent(problems);
            View = ReadView(problems);
            _step = new GameKit.Core.FrameClock<InputFrame>(
                View.StepsPerSecond,
                View.MaxStepsPerFrame,
                (input, presses) => input.WithPresses(presses),
                () => !Game.IsOver,
                StepWithMouseAim);
            var stage = PickStage(Content, _stageId, problems);
            if (stage == null)
            {
                return false;
            }

            _stageId = stage.Id;
            return true;
        }

        // 入力の定義が読めなければエラーを出して false を返す。
        public bool PrepareControls()
        {
            if (Controls != null)
            {
                throw new InvalidOperationException("the controls are already loaded");
            }

            if (!KitStartup.TryLoadControls(ResolveInputActions(), Log.Tag, ResourcePaths.InputActionsPath, Controls.Load, out var controls, this))
            {
                return false;
            }

            Controls = controls;
            return true;
        }

        // 同じ GameObject の KitHost (無ければ足す) に、キットの Input Actions と Pause で音・手触り・BGM・ポーズ・タッチ操作を用意させ、
        // キットの sounds.json・feedback.json・カタログを入れる。設定の保存先の頭と Touchscreen の有無を渡せるのは、テストで本物の設定と機器を使わないため。
        public KitHost PrepareHost(string settingsKeyPrefix = SettingsKeyPrefix, Func<bool> hasTouchscreen = null)
        {
            if (Controls == null)
            {
                throw new InvalidOperationException("the controls are not loaded yet; call PrepareControls first");
            }

            if (_host != null)
            {
                throw new InvalidOperationException("the kit host is already prepared");
            }

            var host = GetComponent<KitHost>();
            if (host == null)
            {
                host = gameObject.AddComponent<KitHost>();
            }

            // 作り手やほかの部品が先に用意した KitHost や、先に置いた部品の JSON は、その設定のまま使う。
            var soundsPlaced = host.IsPrepared || GetComponent<SoundPlayer>() != null || FindAnyObjectByType<SoundPlayer>() != null;
            var feedbackPlaced = host.IsPrepared || GetComponent<FeedbackPlayer>() != null || FindAnyObjectByType<FeedbackPlayer>() != null;
            if (!host.IsPrepared)
            {
                if (hasTouchscreen != null)
                {
                    host.HasTouchscreen = hasTouchscreen;
                }

                UseKitTouchControls(host);
                host.Prepare(new KitHostOptions(settingsKeyPrefix, Controls.Actions, Controls.MapName, Controls.Pause));
            }

            _host = host;
            var problems = new List<string>();
            var sounds = ReadSounds(problems);
            var feedback = ReadFeedback(problems);
            foreach (var problem in problems)
            {
                Debug.LogError(problem, this);
            }

            if (host.Sounds != null)
            {
                if (!soundsPlaced)
                {
                    host.Sounds.Use(sounds);
                }

                if (_soundCatalog != null)
                {
                    host.Sounds.Catalog = _soundCatalog;
                }
            }

            if (host.Feedback != null && !feedbackPlaced)
            {
                host.Feedback.Use(feedback);
            }

            if (host.Music != null && _musicCatalog != null)
            {
                host.Music.Catalog = _musicCatalog;
            }

            if (host.PauseMenu != null)
            {
                host.PauseMenu.Opened += OnPauseOpened;
                host.PauseMenu.Closed += OnPauseClosed;
            }

            return host;
        }

        public void NewGame()
        {
            if (Content == null || View == null)
            {
                throw new InvalidOperationException("the content is not read yet; call Prepare first");
            }

            var problems = new List<string>();
            var stage = PickStage(Content, _stageId, problems);
            foreach (var problem in problems)
            {
                Debug.LogError(problem);
            }

            if (stage == null)
            {
                throw new InvalidOperationException("stages.json has no stage to fly");
            }

            // 前の遊びのポーズで止めた時間・ヒットストップ・振動を、新しい遊びに残さない。
            if (_host != null && _host.IsPrepared)
            {
                _host.Settle();
            }

            _stageId = stage.Id;
            if (Game != null)
            {
                Unsubscribe(Game);
            }

            Game = Content.NewGame(_stageId);
            Subscribe(Game);
            Log.Follow(Game, line => Debug.Log(line));
            Chase = new Chase(View, Game.Spec);
            Chase.Snap(Game);
            _step?.Reset();
            _pendingMouseAim = UnityEngine.Vector2.zero;

            if (Stage != null)
            {
                UnityObjects.DestroySafely(Stage.gameObject);
            }

            Stage = RailStage.Create(Game, _look, View);
            PlaceCamera();
            Play(MusicCue.Match);
            GameStarted?.Invoke(Game);
        }

        // UI が無くても開け閉めできるよう開ける。遊んでいる間だけ開き、終わった後は開かない。開いていれば閉じる。
        public bool TogglePause()
        {
            if (_host == null || (!IsPaused && (Game == null || Game.IsOver)))
            {
                return false;
            }

            return _host.TogglePause();
        }

        // 1 歩を進める。Update は固定の刻みの数だけこれを呼ぶ。
        public void Tick(InputFrame input)
        {
            if (Game == null)
            {
                throw new InvalidOperationException("no game has started");
            }

            var seconds = _step != null ? (float)_step.StepSeconds : 1f / ViewSpec.DefaultStepsPerSecond;
            Game.Step(input, seconds);
            Chase.Step(Game, seconds);
        }

        // 1 フレームの入力で固定の刻みの数だけ進め、進めた刻みの数を返す。ポーズ中は進めず、押下も預けない。
        // 押した・離した瞬間を FrameClock に預けるのは、刻みが 0 回のフレームに押して離したボタンを次の刻みで使うため。
        public int Frame(InputFrame input, float deltaTime)
        {
            if (Game == null || _step == null)
            {
                throw new InvalidOperationException("no game has started");
            }

            if (IsPaused)
            {
                return 0;
            }

            return _step.Advance(input, input.Presses, deltaTime);
        }

        // 空の欄はキットの Resources を読む。DataFileSet.WithResources で埋めないのは、出どころの名前を Resources のファイルの名前にして、誤りのログで作り手が開くファイルを示すため。
        private static GameKit.Core.ContentSource Source(DataFileSet files, string file)
        {
            var asset = files[file];
            var resourcePath = KitDataPaths.PathIn(ResourcePaths.Folder, file);
            if (asset != null)
            {
                return KitDataPaths.Source(asset, resourcePath);
            }

            var shipped = Resources.Load<TextAsset>(resourcePath);
            return new GameKit.Core.ContentSource(shipped != null ? shipped.text : null, KitDataPaths.SourceName(resourcePath));
        }

        private void Awake()
        {
            var problems = new List<string>();
            var ready = Prepare(problems);
            foreach (var problem in problems)
            {
                Debug.LogError(problem);
            }

            if (!ready || !PrepareControls())
            {
                enabled = false;
                return;
            }

            _camera = KitStartup.EnsureCamera(_camera);
            PrepareHost();
            NewGame();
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
                Unsubscribe(Game);
            }

            if (_host != null && _host.PauseMenu != null)
            {
                _host.PauseMenu.Opened -= OnPauseOpened;
                _host.PauseMenu.Closed -= OnPauseClosed;
            }

            Controls?.Dispose();
            Controls = null;

            // Stage はシーンの根に作るので、ブートストラップの子として一緒には消えない。
            if (Stage != null)
            {
                UnityObjects.DestroySafely(Stage.gameObject);
                Stage = null;
            }
        }

        private void Update()
        {
            if (!IsReady)
            {
                return;
            }

            SyncPauseAction();
            if (IsPaused)
            {
                return;
            }

            if (Game.IsOver)
            {
                if (Controls.Restart.WasPressedThisFrame())
                {
                    NewGame();
                }

                return;
            }

            var input = Controls.Read();
            // マウスの動いた量は InputFrame の長さ 1 の切り詰めを通さず、生の値を溜めて動いた量として Ship に渡す。切ると描画のフレームレートで照準の動く量が変わるため。
            if (Controls.AimIsMouseDelta)
            {
                var raw = Controls.ReadAimRaw();
                _pendingMouseAim += new UnityEngine.Vector2(raw.X, raw.Y);
                input = input.WithAim(System.Numerics.Vector2.Zero);
            }

            var steps = Frame(input, Time.deltaTime);
            Stage.Sync(Game, CameraRotation(), steps * (float)_step.StepSeconds);
        }

        // パッドの Start は Pause と Restart の両方に割り当てているので、終わった後に Pause を止めて、やり直しだけを効かせる。
        // やり直した後に有効へ戻すのを次の Update まで待つのは、やり直しに押した Start を同じフレームに KitHost がポーズとして拾わないようにするため。
        // 開いている間は、終わった後 (画面の外に出て開いたときなど) でも閉じられるよう止めない。
        private void SyncPauseAction()
        {
            var pause = Controls?.Pause;
            if (pause == null || Game == null)
            {
                return;
            }

            var wanted = IsPaused || (!Game.IsOver && Controls.Restart.enabled);
            if (pause.enabled == wanted)
            {
                return;
            }

            if (wanted)
            {
                pause.Enable();
            }
            else
            {
                pause.Disable();
            }
        }

        // 溜めたマウスの照準は、刻みが進むフレームの最初の刻みの前に 1 度だけ動かす。刻みごとに分けると、1 フレームの刻みの数で照準の動く量が変わるため。
        private void StepWithMouseAim(InputFrame input)
        {
            if (_pendingMouseAim != UnityEngine.Vector2.zero)
            {
                var amount = _pendingMouseAim * View.MouseAimSensitivity;
                Game.Ship.ShiftAim(new System.Numerics.Vector2(amount.x, amount.y));
                _pendingMouseAim = UnityEngine.Vector2.zero;
            }

            Tick(input);
        }

        private void LateUpdate()
        {
            if (IsReady)
            {
                PlaceCamera();
            }
        }

        private Quaternion CameraRotation()
        {
            return RailStage.Rotation(Chase.Pose(Game));
        }

        private void PlaceCamera()
        {
            if (_camera == null)
            {
                return;
            }

            var pose = Chase.Pose(Game);
            _camera.transform.SetPositionAndRotation(pose.Position.ToUnity(), RailStage.Rotation(pose));
        }

        // KitHost はタッチ操作の並べ方を自分の欄か core の Resources のパスからしか読まず、後から渡す口も無いので、
        // 欄が空のときに core のパスを引かれたら、キットの touch-controls.json を返す。ほかのパスは前の読み方のまま読む。
        private void UseKitTouchControls(KitHost host)
        {
            var touch = ResolveTouchControls();
            if (touch == null)
            {
                return;
            }

            var previous = host.ResourceReader;
            host.ResourceReader = path =>
            {
                if (string.Equals(path, TouchControlsJson.ResourcePath, StringComparison.Ordinal))
                {
                    return touch;
                }

                return previous != null ? previous(path) : Resources.Load<TextAsset>(path);
            };
        }

        // 出来事の音はすべてここから鳴らす。feedback.json に行のある大きな出来事は、手触りと一緒に行の sound で鳴らし、同じ音を二重に鳴らさない。
        private void Play(string key)
        {
            if (_host == null)
            {
                return;
            }

            var feedback = _host.Feedback;
            var entry = feedback != null ? feedback.Spec.Find(key) : null;
            if (entry != null)
            {
                feedback.Play(key);
            }

            if ((entry == null || !entry.HasSound || feedback.Sounds == null) && _host.Sounds != null)
            {
                _host.Sounds.Play(key);
            }
        }

        private void Play(MusicCue cue)
        {
            if (_host != null && _host.Music != null)
            {
                _host.Music.Play(cue);
            }
        }

        // 閉じる前の時間と押下を持ち越すと、閉じたフレームに止まっていた分の刻みと横転がまとめて出るので、開くときと閉じるときに捨てる。
        private void OnPauseOpened()
        {
            _step?.Reset();
            _pendingMouseAim = UnityEngine.Vector2.zero;
        }

        private void OnPauseClosed()
        {
            _step?.Reset();
            _pendingMouseAim = UnityEngine.Vector2.zero;
        }

        private void Subscribe(Game game)
        {
            game.ShotFired += OnShotFired;
            game.TargetMarked += OnTargetMarked;
            game.EnemyShotFired += OnEnemyShotFired;
            game.EnemyShotDeflected += OnEnemyShotDeflected;
            game.PlayerHit += OnPlayerHit;
            game.EnemyDestroyed += OnEnemyDestroyed;
            game.ChainDestroyed += OnChainDestroyed;
            game.RingPassed += OnRingPassed;
            game.BossAppeared += OnBossAppeared;
            game.BossPartDestroyed += OnBossPartDestroyed;
            game.Decided += OnDecided;
        }

        private void Unsubscribe(Game game)
        {
            game.ShotFired -= OnShotFired;
            game.TargetMarked -= OnTargetMarked;
            game.EnemyShotFired -= OnEnemyShotFired;
            game.EnemyShotDeflected -= OnEnemyShotDeflected;
            game.PlayerHit -= OnPlayerHit;
            game.EnemyDestroyed -= OnEnemyDestroyed;
            game.ChainDestroyed -= OnChainDestroyed;
            game.RingPassed -= OnRingPassed;
            game.BossAppeared -= OnBossAppeared;
            game.BossPartDestroyed -= OnBossPartDestroyed;
            game.Decided -= OnDecided;
        }

        private void OnShotFired(Shot shot) => Play(SoundKeys.ForShot(shot.Kind));

        private void OnTargetMarked(Target target) => Play(SoundKeys.Marked);

        private void OnEnemyShotFired(EnemyShot shot) => Play(SoundKeys.EnemyShot);

        private void OnEnemyShotDeflected(EnemyShot shot) => Play(SoundKeys.Deflected);

        private void OnPlayerHit(EnemyShot shot) => Play(SoundKeys.PlayerHit);

        private void OnEnemyDestroyed(Enemy enemy) => Play(SoundKeys.EnemyDown);

        private void OnChainDestroyed(Chain chain) => Play(SoundKeys.Chain);

        private void OnRingPassed(RingSpec ring, int healed) => Play(SoundKeys.Ring);

        private void OnBossAppeared(Boss boss) => Play(SoundKeys.BossAppeared);

        private void OnBossPartDestroyed(BossPart part) => Play(SoundKeys.BossPartDown);

        private void OnDecided(Outcome outcome)
        {
            Play(SoundKeys.ForOutcome(outcome));
            Play(outcome == Outcome.Won ? MusicCue.Victory : MusicCue.Defeat);

            // 決まった刻みのうちに止め、同じフレームに押した Start を KitHost がポーズとして拾わないようにする。
            SyncPauseAction();
        }
    }
}
