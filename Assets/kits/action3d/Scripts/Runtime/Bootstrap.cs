using System;
using System.Collections.Generic;
using Action3D.Core;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Action3D.Runtime
{
    // 画面の文 (HUD) を持たないのは、キットの進行から表示の文と UI の型を外すため。ゲームは GameStarted で Game を受け取り、
    // そのイベントと状態から自分の UI を作る。ポーズと設定の画面も持たず、Settings の状態とイベントからゲームが作る。
    public sealed class Bootstrap : MonoBehaviour
    {
        // 設定の保存先のキーの頭。キットごとに分けるのは、別のキットの音量やキーの割り当てと混ざらないようにするため。
        public const string SettingsKeyPrefix = "Action3D";

        public const string StopNewGame = "newGame";

        [SerializeField]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField]
        private AssetOverride<TextAsset> _enemies;

        [SerializeField]
        private AssetOverride<TextAsset> _stages;

        [SerializeField]
        private AssetOverride<TextAsset> _camera;

        [SerializeField]
        private AssetOverride<TextAsset> _inputActions;

        [SerializeField]
        private AssetOverride<TextAsset> _feedback;

        [SerializeField]
        private Look _look = new Look();

        [SerializeField]
        private Sounds _sounds = new Sounds();

        [SerializeField]
        private Camera _sceneCamera;

        [SerializeField, Tooltip("取った星とコインの最高数を残すセーブの名前。ゲームごとに変えると、別のゲームのセーブを読まない")]
        private string _saveSlot = Game.DefaultSaveSlot;

        private ISaveStorage _storage;
        private AudioSource _audio;
        private CameraRig _rig;
        private StageView _view;
        private FeedbackPlayer _feel;
        private SettingsMenuHost _settings;
        private string _hitStopReason;
        private bool _wasPaused;
        private float _clock;

        // 止まった後の 1 フレームで刻みを溜め込みすぎないよう、1 フレームに進める刻みの数は tuning.json の maxStepsPerFrame で抑える。
        private FrameClock<InputFrame> _steps;

        public event Action<Game> GameStarted;

        public Content Content { get; private set; }

        public OrbitSpec OrbitSpec { get; private set; }

        public Orbit Orbit { get; private set; }

        public FeedbackSpec FeedbackSpec { get; private set; }

        // 画面効果を出すなら、ゲームが ScreenEffects を入れる。
        public FeedbackPlayer Feedback => _feel;

        // ポーズと設定の進行。ゲームの UI は Opened・Closed と Menu の状態から画面を作り、Move・Adjust・Decide・Back を渡す。
        public SettingsMenuHost Settings => _settings;

        public bool IsPaused => _settings != null && _settings.IsOpen;

        public Game Game { get; private set; }

        public Controls Controls { get; private set; }

        public StageView View => _view;

        public Camera Camera => _sceneCamera;

        public CameraRig Rig => _rig;

        public Look Look => _look;

        public Sounds Sounds => _sounds;

        public string SaveSlot => string.IsNullOrWhiteSpace(_saveSlot) ? Game.DefaultSaveSlot : _saveSlot.Trim();

        public bool IsReady => Game != null && Controls != null;

        // 差し替えの欄に入っている JSON。空の欄は null で、Play ではキットの Resources/Action3D のファイルを読む。
        public DataFileSet Files => ResourcePaths.NewFiles()
            .Set(ResourcePaths.TuningFile, _tuning.Asset)
            .Set(ResourcePaths.EnemiesFile, _enemies.Asset)
            .Set(ResourcePaths.StagesFile, _stages.Asset)
            .Set(ResourcePaths.CameraFile, _camera.Asset)
            .Set(ResourcePaths.InputActionsFile, _inputActions.Asset)
            .Set(ResourcePaths.FeedbackFile, _feedback.Asset);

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
            _enemies = files[ResourcePaths.EnemiesFile];
            _stages = files[ResourcePaths.StagesFile];
            _camera = files[ResourcePaths.CameraFile];
            _inputActions = files[ResourcePaths.InputActionsFile];
            _feedback = files[ResourcePaths.FeedbackFile];
        }

        public void Wire(Camera camera)
        {
            _sceneCamera = camera;
        }

        // 取った星を書く置き場。Awake より前に入れなければ、Play では FileSaveStorage を使う。
        public void UseSaves(ISaveStorage storage)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        }

        // 別のステージを遊ぶゲームが同じ名前のセーブを読むと、知らない星を読み飛ばしたうえで自分の星で書き潰すので、シーンを組むときにゲームごとの名前を入れる。
        public void UseSaveSlot(string slot)
        {
            if (string.IsNullOrWhiteSpace(slot))
            {
                throw new ArgumentException("the save slot must not be empty", nameof(slot));
            }

            _saveSlot = slot.Trim();
        }

        // シーンの組み立てと Play で同じ読み方をするよう、読む元を差し替えの参照か Resources から決めるところまでをここに置く。
        public static Content LoadContent(TextAsset tuning, TextAsset enemies, TextAsset stages, ICollection<string> problems)
        {
            return ContentJson.Read(
                KitDataPaths.Source(tuning, ResourcePaths.TuningPath),
                KitDataPaths.Source(enemies, ResourcePaths.EnemiesPath),
                KitDataPaths.Source(stages, ResourcePaths.StagesPath),
                problems);
        }

        // 空の欄はキットの Resources/Action3D のファイルで埋めて読む。
        public static Content LoadContent(DataFileSet files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var resolved = files.WithResources(ResourcePaths.Folder);
            return ContentJson.Read(
                resolved.Source(ResourcePaths.TuningFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.EnemiesFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.StagesFile, ResourcePaths.Folder),
                problems);
        }

        public static Content LoadContentFromResources(ICollection<string> problems)
        {
            return LoadContent(ResourcePaths.NewFiles(), problems);
        }

        public static OrbitSpec LoadOrbit(TextAsset camera, ICollection<string> problems)
        {
            return OrbitJson.Read(KitDataPaths.Source(camera, ResourcePaths.CameraPath), problems);
        }

        public static OrbitSpec LoadOrbit(DataFileSet files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            return OrbitJson.Read(files.WithResources(ResourcePaths.Folder).Source(ResourcePaths.CameraFile, ResourcePaths.Folder), problems);
        }

        // 手触りの誤りで遊べなくならないよう、読めなければ何も出さない空の組で続け、理由を problems に 1 行残す。
        public static FeedbackSpec LoadFeedback(TextAsset feedback, ICollection<string> problems)
        {
            return ReadFeedback(KitDataPaths.Source(feedback, ResourcePaths.FeedbackPath), problems);
        }

        public static FeedbackSpec LoadFeedback(DataFileSet files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            return ReadFeedback(files.WithResources(ResourcePaths.Folder).Source(ResourcePaths.FeedbackFile, ResourcePaths.Folder), problems);
        }

        // Awake の外でも同じ読み方を確かめられるよう、差し替えの参照を先に見て空なら Resources を読むところを分ける。
        public Content ReadContent(ICollection<string> problems)
        {
            return LoadContent(Files, problems);
        }

        public OrbitSpec ReadOrbit(ICollection<string> problems)
        {
            return LoadOrbit(Files, problems);
        }

        public FeedbackSpec ReadFeedback(ICollection<string> problems)
        {
            return LoadFeedback(Files, problems);
        }

        public TextAsset ResolveInputActions()
        {
            return Resolve(_inputActions.Asset, ResourcePaths.InputActionsPath);
        }

        // 負けた後や、ゲームが UI から始め直すときに呼ぶ。取った星を残したまま、ハブから遊び直す。
        public void NewGame()
        {
            if (Content == null)
            {
                throw new InvalidOperationException("the bootstrap has not read its JSON yet; it does so in Awake");
            }

            Orbit ??= new Orbit(OrbitSpec ?? OrbitSpec.Default);
            ClearFeel(StopNewGame);
            _wasPaused = false;
            _steps = new FrameClock<InputFrame>(
                Content.Spec.StepsPerSecond,
                Content.Spec.MaxStepsPerFrame,
                (input, presses) => input.WithPresses(presses),
                () => Game.Outcome == Outcome.None,
                input => Game.Step(input));
            if (Game != null)
            {
                // 置き場が無いときや書けなかったときの星は Game の中にしか無いので、Game を作り直さず Restart で残す。StageEntered から ShowStage が走る。
                Game.Restart();
                GameStarted?.Invoke(Game);
                return;
            }

            Game = new Game(Content, _storage, SaveSlot, line => Debug.Log(line, this));
            Subscribe(Game);
            ShowStage();
            GameStarted?.Invoke(Game);
        }

        // Pause の押下で開け閉めする。UI の無いゲームでも、これだけで止めて戻せる。
        public bool TogglePause()
        {
            return _settings != null && _settings.Toggle();
        }

        // 機器から読まずに 1 フレームを進める。Update はこれに今の入力を渡す。input の CameraYaw は使わず、回した後のカメラの向きに替える。
        public void Advance(System.Numerics.Vector2 look, System.Numerics.Vector2 point, InputFrame input, float deltaSeconds)
        {
            if (!IsReady || _steps == null)
            {
                throw new InvalidOperationException("the bootstrap has no game yet; it starts one in Start");
            }

            if (IsPaused)
            {
                // 開く前に刻みへ預けた押下を、閉じた後の最初の刻みで跳ぶ・踏みつけるに使わない。
                if (!_wasPaused)
                {
                    _wasPaused = true;
                    _steps.Reset();
                }

                return;
            }

            _wasPaused = false;
            var settings = AppliedControlSettings.Current;
            Orbit.Turn(Controls.Tune(look, settings, InputDeviceKind.Gamepad), Controls.Tune(point, settings, InputDeviceKind.KeyboardMouse), deltaSeconds);
            var frame = new InputFrame(input.Move, Orbit.Yaw, input.JumpPressed, input.JumpHeld, input.PoundPressed);
            _steps.Advance(frame, frame.Presses, deltaSeconds);
            _clock += deltaSeconds;
            if (_view != null && _view.Fits(Game))
            {
                _view.Sync(Game, _clock);
            }

            AimCamera();
        }

        private static TextAsset Resolve(TextAsset set, string resourcePath)
        {
            return new AssetOverride<TextAsset>(set).Resolve(() => Resources.Load<TextAsset>(resourcePath));
        }

        private static FeedbackSpec ReadFeedback(ContentSource source, ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            return ContentSourceReader.ReadOr(source, FeedbackJson.Parse, FeedbackSpec.Default, Log.Tag, problems);
        }

        // 開いている間は Action3D の map のアクションが止まるので、Pause だけを残し、UI の無いゲームでも Pause で閉じられるようにする。
        private static SettingsMenuSpec KeepingPause(SettingsMenuSpec spec)
        {
            foreach (var kept in spec.KeepEnabled)
            {
                if (string.Equals(kept, Controls.PausePath, StringComparison.Ordinal))
                {
                    return spec;
                }
            }

            var keep = new List<string>(spec.KeepEnabled) { Controls.PausePath };
            return new SettingsMenuSpec(spec.Pages, spec.TimeMode, spec.SuspendMaps, keep);
        }

        private void Awake()
        {
            var problems = new List<string>();
            Content = ReadContent(problems);
            OrbitSpec = ReadOrbit(problems);
            FeedbackSpec = ReadFeedback(problems);
            foreach (var problem in problems)
            {
                Debug.LogError(problem);
            }

            var input = ResolveInputActions();
            if (input == null)
            {
                Debug.LogError($"{Log.Tag} no input actions at Resources/{ResourcePaths.InputActionsPath}.json; the game cannot be played");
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

            _storage ??= CreateStorage();
            _audio = GetComponent<AudioSource>();
            if (_audio == null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0f;
            }

            Orbit = new Orbit(OrbitSpec);
            EnsureCamera();
            SetUpFeel();
            SetUpSettings();
        }

        // 手触りの値は feedback.json の 1 か所から決めるので、FeedbackPlayer が自分で Resources を読む前に読んだ組を入れる。
        private void SetUpFeel()
        {
            _feel = GetComponent<FeedbackPlayer>();
            if (_feel == null)
            {
                _feel = gameObject.AddComponent<FeedbackPlayer>();
            }

            _feel.Use(FeedbackSpec ?? FeedbackSpec.Default);
            _hitStopReason = _feel.HitStopSpec.Reason;

            // 1 人で遊ぶキットなので、ヒットストップで時間を遅くするのを許す。ネット対戦中は TimeScaleArbiter が断る。
            TimeScaleArbiter.ApplyRules(SlowMotion.On, this);
        }

        private void SetUpSettings()
        {
            _settings = GetComponent<SettingsMenuHost>();
            if (_settings == null)
            {
                _settings = gameObject.AddComponent<SettingsMenuHost>();
            }

            _settings.Use(KeepingPause(_settings.Spec));
            _settings.Configure(new SettingsMenuHostOptions(SettingsKeyPrefix, Controls.Actions, new PlayerBindingsOptions(Controls.MapName)));

            // 開いている間はヒットストップの秒数と振動を止めるので、開いているかを TimeScaleArbiter に渡す。
            TimeScaleArbiter.Pause = _settings;
            if (Controls.Pause == null)
            {
                Debug.LogWarning($"{Log.Tag} the input actions have no '{Controls.PausePath}'; the pause menu opens only from the game's own UI", this);
            }
        }

        // やり直しとシーンの破棄で、遅くした時間・振動・ポーズで止めた時間と入力を次へ残さない。
        private void ClearFeel(string reason)
        {
            if (_settings != null)
            {
                _settings.Close();
            }

            if (_hitStopReason != null)
            {
                TimeScaleArbiter.Cancel(_hitStopReason);
            }

            if (_feel != null)
            {
                _feel.StopRumble(reason);
            }
        }

        private void Feel(string key)
        {
            if (_feel != null)
            {
                _feel.Play(key);
            }
        }

        // Awake で始めないのは、ほかの部品が自分の Awake で GameStarted に付く前に出してしまい、最初の Game を受け取れないため。
        private void Start()
        {
            if (Controls == null || Game != null)
            {
                return;
            }

            NewGame();
        }

        // 置き場を作れない環境 (書き込めない persistentDataPath など) でも遊べるよう、セーブを Game の中にだけ残して続ける。
        private static ISaveStorage CreateStorage()
        {
            try
            {
                return FileSaveStorage.CreateDefault();
            }
            catch (Exception e) when (e is ArgumentException || e is System.IO.IOException || e is UnauthorizedAccessException || e is NotSupportedException)
            {
                Debug.LogWarning($"{Log.Tag} the save folder could not be used ({e.Message}); the stars are kept only until the game is closed");
                return null;
            }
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

            if (_view != null)
            {
                UnityObjects.DestroySafely(_view.gameObject);
            }

            // 入力の定義を消す前に閉じるのは、止めたアクションを消えた定義の上で戻そうとしないため。
            ClearFeel(GamepadMotors.StopDisabled);
            if (_settings is object && ReferenceEquals(TimeScaleArbiter.Pause, _settings))
            {
                TimeScaleArbiter.Pause = null;
            }

            Controls?.Dispose();
            Controls = null;
        }

        // カメラの向きはこのフレームの入力で先に回し、回した向きで移動の入力を読む。カメラを置くのは CameraRig の LateUpdate。
        // 終わった後のゲームパッドの Start は Restart と Pause の両方に当たるので、遊び直しを先に見る。
        private void Update()
        {
            if (!IsReady)
            {
                return;
            }

            if (Game.Outcome != Outcome.None && Controls.Restart.WasPressedThisFrame())
            {
                NewGame();
                return;
            }

            var pause = Controls.Pause;
            if (pause != null && pause.WasPressedThisFrame())
            {
                TogglePause();
            }

            Advance(Controls.ReadLook(), Controls.ReadPoint(), Controls.Read(Orbit.Yaw), Time.deltaTime);
        }

        private void AimCamera()
        {
            if (_rig == null)
            {
                return;
            }

            var focus = Orbit.Focus(Game.Player.Feet);
            _rig.Offset = Orbit.Offset(focus, Game.Stage).ToUnity();
        }

        private void EnsureCamera()
        {
            if (_sceneCamera == null)
            {
                _sceneCamera = Camera.main;
            }

            if (_sceneCamera == null)
            {
                _sceneCamera = new GameObject("Camera").AddComponent<Camera>();
            }

            _rig = _sceneCamera.GetComponent<CameraRig>();
            if (_rig == null)
            {
                _rig = _sceneCamera.gameObject.AddComponent<CameraRig>();
            }

            _rig.TargetCamera = _sceneCamera;
            _rig.Follow(() => Orbit.Focus(Game.Player.Feet));
        }

        // 入ったステージの見た目を作り直し、カメラを自機の後ろへ戻して、追従の遅れを捨てる。
        private void ShowStage()
        {
            if (_view != null)
            {
                DestroyView(_view);
                _view = null;
            }

            _view = StageView.Create(Game, _look);
            Orbit.Reset(Game.Player.Facing);
            SnapCamera();
        }

        private void SnapCamera()
        {
            if (_rig == null || Game == null)
            {
                return;
            }

            AimCamera();
            _rig.Snap();
        }

        private static void DestroyView(StageView view)
        {
            // 消す前に隠すのは、Destroy がフレームの終わりまで待つ間に、前のステージと新しいステージの見た目が重なって映らないため。
            view.gameObject.SetActive(false);
            UnityObjects.DestroySafely(view.gameObject);
        }

        private void Subscribe(Game game)
        {
            game.StageEntered += OnStageEntered;
            game.StarTaken += OnStarTaken;
            game.CoinTaken += OnCoinTaken;
            game.DoorOpened += OnDoorOpened;
            game.EnemyStomped += OnEnemyStomped;
            game.Fell += OnFell;
            game.PlayerHurt += OnPlayerHurt;
            game.LifeLost += OnLifeLost;
            game.Ended += OnEnded;
            game.PlayerMoved += OnPlayerMoved;
        }

        private void Unsubscribe(Game game)
        {
            game.StageEntered -= OnStageEntered;
            game.StarTaken -= OnStarTaken;
            game.CoinTaken -= OnCoinTaken;
            game.DoorOpened -= OnDoorOpened;
            game.EnemyStomped -= OnEnemyStomped;
            game.Fell -= OnFell;
            game.PlayerHurt -= OnPlayerHurt;
            game.LifeLost -= OnLifeLost;
            game.Ended -= OnEnded;
            game.PlayerMoved -= OnPlayerMoved;
        }

        private void OnStageEntered(StageSpec stage, DoorSpec door) => ShowStage();

        private void OnStarTaken(StageSpec stage, PickupSpec star, bool first)
        {
            _sounds.Star.Play(_audio);
            Feel(FeedbackKeys.StarTaken);
        }

        private void OnCoinTaken(StageSpec stage, PickupSpec coin)
        {
            _sounds.Coin.Play(_audio);
            Feel(FeedbackKeys.CoinTaken);
        }

        private void OnDoorOpened(StageSpec stage, DoorSpec door) => _sounds.DoorOpened.Play(_audio);

        private void OnEnemyStomped(Enemy enemy)
        {
            _sounds.Stomp.Play(_audio);
            Feel(FeedbackKeys.EnemyStomped);
        }

        private void OnFell(StageSpec stage, Checkpoint checkpoint)
        {
            _sounds.Fell.Play(_audio);
            Feel(FeedbackKeys.Fell);
            SnapCamera();
        }

        // 落ちたときの体力の減りは fell の行で出すので、playerHurt を重ねない。
        private void OnPlayerHurt(int damage, string sourceId)
        {
            _sounds.Hurt.Play(_audio);
            if (!string.Equals(sourceId, Game.FallSourceId, StringComparison.Ordinal))
            {
                Feel(FeedbackKeys.PlayerHurt);
            }
        }

        private void OnLifeLost(int livesLeft) => Feel(FeedbackKeys.LifeLost);

        private void OnEnded(Outcome outcome)
        {
            var won = outcome == Outcome.Won;
            (won ? _sounds.Won : _sounds.Lost).Play(_audio);
            Feel(won ? FeedbackKeys.Won : FeedbackKeys.Lost);
        }

        private void OnPlayerMoved(PlayerEvent events)
        {
            if ((events & (PlayerEvent.Jumped | PlayerEvent.DoubleJumped | PlayerEvent.WallJumped)) != 0)
            {
                _sounds.Jump.Play(_audio);
            }

            if ((events & PlayerEvent.PoundStarted) != 0)
            {
                _sounds.Pound.Play(_audio);
            }

            if ((events & PlayerEvent.PoundLanded) != 0)
            {
                Feel(FeedbackKeys.PoundLanded);
            }
        }
    }
}
