using System;
using System.Collections.Generic;
using Brawler.Core;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Brawler.Runtime
{
    // 画面の文 (HUD) を持たないのは、キットの進行から表示の文と UI の型を外すため。ゲームは GameStarted で Game を受け取り、
    // GameEventRaised と Game の状態 (Lives・Score・PlayerFighter など) から自分の UI を作る。
    public sealed class Bootstrap : MonoBehaviour
    {
        // キット同士で音量や割り当ての保存が混ざらないよう、キットの名前にする。
        public const string SettingsKeyPrefix = "Brawler";

        // ヒットストップは Game が自分の HitStop で時間を遅くするので、FeedbackPlayer にも遅くさせると二重に止まる。台詞が無いので BGM を下げる部品も要らない。
        public const KitHostParts DefaultHostParts = KitHostParts.All & ~(KitHostParts.HitStop | KitHostParts.SpeechDucking);

        [SerializeField]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField]
        private AssetOverride<TextAsset> _moves;

        [SerializeField]
        private AssetOverride<TextAsset> _enemies;

        [SerializeField]
        private AssetOverride<TextAsset> _stages;

        [SerializeField]
        private AssetOverride<TextAsset> _view;

        [SerializeField]
        private AssetOverride<TextAsset> _inputActions;

        [SerializeField, Tooltip("出来事のキーごとの効果音の JSON。空なら Resources/" + ResourcePaths.SoundsPath + " を読む")]
        private AssetOverride<TextAsset> _sounds;

        [SerializeField, Tooltip("大きな出来事の振動と音の JSON。空なら Resources/" + ResourcePaths.FeedbackPath + " を読む")]
        private AssetOverride<TextAsset> _feedback;

        [SerializeField, Tooltip("タッチ操作の並べ方の JSON。空なら Resources/" + ResourcePaths.TouchControlsPath + " を読む。Touchscreen の無い機器では出さない")]
        private AssetOverride<TextAsset> _touchControls;

        [SerializeField, Tooltip("sounds.json の clips に書いた Id から効果音を引くカタログ。空なら Resources のカタログを使い、それも無ければ鳴らさずに遊ぶ")]
        private SoundCatalog _soundCatalog;

        [SerializeField, Tooltip("遊んでいる間・勝ち・負けの曲のカタログ。空なら Resources のカタログを使い、それも無ければ無音のまま遊ぶ")]
        private MusicCatalog _musicCatalog;

        [SerializeField, Tooltip("KitHost に用意させてつなぐ部品。同じ GameObject の KitHost の Parts ではなく、こちらを使う")]
        private KitHostParts _hostParts = DefaultHostParts;

        [SerializeField, Tooltip("ヒットストップの強さの JSON。空なら Resources/" + HitStopJson.ResourcePath + " を読み、それも無ければ core の既定値を使う")]
        private AssetOverride<TextAsset> _hitStop;

        [SerializeField, Tooltip("遊ぶステージの Id (stages.json の id)。空なら最初のステージ")]
        private string _stageId;

        [SerializeField, Tooltip("当てたときに時間を遅くするか。Off ならフレームで二人だけを止める")]
        private SlowMotion _slowMotion = SlowMotion.On;

        [SerializeField]
        private Look _look = new Look();

        [SerializeField]
        private Camera _camera;

        [SerializeField, Tooltip("当てたときの画面効果。空ならカメラに足す")]
        private ScreenEffects _screenEffects;

        private readonly TimeScaleArbitration _arbitration = new TimeScaleArbitration();
        private readonly List<GameEvent> _events = new List<GameEvent>();
        private readonly List<BrawlEvent> _brawlEvents = new List<BrawlEvent>();
        private readonly HashSet<string> _reportedStrengths = new HashSet<string>(StringComparer.Ordinal);
        private FrameClock<InputFrame> _steps;
        private InputFrame _input;
        private Stage _stage;
        private CameraRig _rig;
        private KitHost _host;
        private SettingsMenuHost _listenedMenu;

        public event Action<Game> GameStarted;

        public event Action<GameEvent> GameEventRaised;

        public Content Content { get; private set; }

        public ViewSpec View { get; private set; }

        public HitStop HitStop { get; private set; }

        public Game Game { get; private set; }

        public Controls Controls { get; private set; }

        public Stage Stage => _stage;

        public Camera Camera => _camera;

        public CameraRig Rig => _rig;

        public ScreenEffects ScreenEffects => _screenEffects;

        public Look Look => _look;

        // Awake で用意する。用意しなかった部品は null。
        public KitHost Host => _host;

        public SoundPlayer Sounds => _host != null ? _host.Sounds : null;

        public FeedbackPlayer Feedback => _host != null ? _host.Feedback : null;

        public MusicPlayback Music => _host != null ? _host.Music : null;

        public SettingsMenuHost PauseMenu => _host != null ? _host.PauseMenu : null;

        public bool IsPaused => _host != null && _host.IsPaused;

        public SoundCatalog SoundCatalog => _soundCatalog;

        public MusicCatalog MusicCatalog => _musicCatalog;

        public KitHostParts HostParts => _hostParts;

        public string StageId => _stageId ?? string.Empty;

        public bool IsReady => Game != null && Controls != null && _stage != null;

        public DataFileSet Files => ResourcePaths.NewFiles()
            .Set(ResourcePaths.TuningFile, _tuning.Asset)
            .Set(ResourcePaths.MovesFile, _moves.Asset)
            .Set(ResourcePaths.EnemiesFile, _enemies.Asset)
            .Set(ResourcePaths.StagesFile, _stages.Asset)
            .Set(ResourcePaths.ViewFile, _view.Asset)
            .Set(ResourcePaths.InputActionsFile, _inputActions.Asset)
            .Set(ResourcePaths.SoundsFile, _sounds.Asset)
            .Set(ResourcePaths.FeedbackFile, _feedback.Asset);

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
            _moves = files[ResourcePaths.MovesFile];
            _enemies = files[ResourcePaths.EnemiesFile];
            _stages = files[ResourcePaths.StagesFile];
            _view = files[ResourcePaths.ViewFile];
            _inputActions = files[ResourcePaths.InputActionsFile];
            _sounds = files[ResourcePaths.SoundsFile];
            _feedback = files[ResourcePaths.FeedbackFile];
        }

        public void UseStage(string stageId)
        {
            _stageId = stageId;
        }

        public static Content LoadContentFromResources(ICollection<string> problems)
        {
            return LoadContent(ResourcePaths.NewFiles(), problems);
        }

        // 空の欄はキットの Resources/Brawler のファイルで埋めて読む。
        public static Content LoadContent(DataFileSet files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var resolved = files.WithResources(ResourcePaths.Folder);
            return ContentJson.Read(
                resolved.Source(ResourcePaths.TuningFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.MovesFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.EnemiesFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.StagesFile, ResourcePaths.Folder),
                problems);
        }

        public static ViewSpec LoadView(DataFileSet files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var source = files.WithResources(ResourcePaths.Folder).Source(ResourcePaths.ViewFile, ResourcePaths.Folder);
            return ViewJson.Read(source.Text, source.Name, problems);
        }

        // 音の誤りで遊べなくならないよう、読めなければ行の無いまま続ける。
        public static SoundSpec LoadSounds(DataFileSet files)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var source = files.WithResources(ResourcePaths.Folder).Source(ResourcePaths.SoundsFile, ResourcePaths.Folder);
            return source.Found ? SoundPlayer.ReadSpec(source.Text, source.Name) : SoundSpec.Default;
        }

        // 手触りの誤りで遊べなくならないよう、読めなければ振動を出さずに続ける。行の無い出来事の音は sounds.json のとおりに鳴る。
        public static FeedbackSpec LoadFeedback(DataFileSet files)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var source = files.WithResources(ResourcePaths.Folder).Source(ResourcePaths.FeedbackFile, ResourcePaths.Folder);
            return source.Found ? FeedbackPlayer.ReadSpec(source.Text, source.Name) : FeedbackSpec.Default;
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

        public SoundSpec ReadSounds()
        {
            return LoadSounds(Files);
        }

        public FeedbackSpec ReadFeedback()
        {
            return LoadFeedback(Files);
        }

        public HitStopSpec ReadHitStop(ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            var asset = _hitStop.Resolve(() => Resources.Load<TextAsset>(HitStopJson.ResourcePath));
            if (asset == null)
            {
                return HitStopSpec.Default;
            }

            try
            {
                return HitStopJson.Parse(asset.text, asset.name);
            }
            catch (TuningJsonException e)
            {
                problems.Add(ContentLog.SourceRejected(Log.Tag, e.Message));
                return HitStopSpec.Default;
            }
        }

        public TextAsset ResolveInputActions()
        {
            return _inputActions.Resolve(() => Resources.Load<TextAsset>(ResourcePaths.InputActionsPath));
        }

        public TextAsset ResolveTouchControls()
        {
            return _touchControls.Resolve(() => Resources.Load<TextAsset>(ResourcePaths.TouchControlsPath));
        }

        // 欄の Id のステージが無ければ、遊べないままにせず最初のステージで始め、その旨を problems に残す。
        public static StageSpec ChooseStage(Content content, string stageId, ICollection<string> problems)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            var first = content.Stages.Stages[0];
            if (string.IsNullOrWhiteSpace(stageId))
            {
                return first;
            }

            var found = content.Stages.Find(stageId.Trim());
            if (found != null)
            {
                return found;
            }

            problems.Add(Log.StageMissing(stageId.Trim(), first.Id));
            return first;
        }

        public static MusicCue MusicCueFor(Outcome outcome)
        {
            switch (outcome)
            {
                case Outcome.Won:
                    return MusicCue.Victory;
                case Outcome.Lost:
                    return MusicCue.Defeat;
                default:
                    return MusicCue.Match;
            }
        }

        public void NewGame()
        {
            if (Content == null || View == null || HitStop == null)
            {
                throw new InvalidOperationException("the content is read in Awake; call NewGame after it");
            }

            var problems = new List<string>();
            var stage = ChooseStage(Content, _stageId, problems);
            foreach (var problem in problems)
            {
                Debug.LogWarning(problem, this);
            }

            // ポーズを閉じると開く前の速さに戻すので、Game のヒットストップを消して戻す前に閉じる。
            if (_host != null && _host.IsPrepared)
            {
                _host.Settle();
            }

            RestoreTime();
            Game = new Game(Content, stage.Id, HitStop, _slowMotion, false);
            ResetSteps();
            _input = InputFrame.None;
            if (_stage != null)
            {
                Destroy(_stage.gameObject);
            }

            _stage = Stage.Create(Game, _look, View);
            FollowPlayer();
            PlayMusic();
            Debug.Log(Log.Started(stage.Id, stage.Sections.Count, Game.Lives), this);
            GameStarted?.Invoke(Game);
        }

        // 描画の 1 フレームぶん進める。止めている間と勝ち負けが決まった後は刻みを進めない。進めた刻みの数を返す。
        public int Advance(InputFrame input, float deltaSeconds)
        {
            if (!IsReady)
            {
                throw new InvalidOperationException("the game starts in Start; call Advance after it");
            }

            if (IsPaused || Game.IsOver)
            {
                return 0;
            }

            var steps = _steps.Advance(input, input.Presses, deltaSeconds);
            _stage.Sync(Game);
            return steps;
        }

        // 遊んでいる間だけ開く。勝ち負けが決まった後は、同じボタン (パッドの Start) をやり直しに使う。
        public bool OpenPause()
        {
            var menu = PauseMenu;
            if (!IsReady || menu == null || !menu.IsConfigured || Game.IsOver)
            {
                return false;
            }

            return menu.IsOpen || menu.Open();
        }

        public bool ClosePause()
        {
            var menu = PauseMenu;
            return menu != null && menu.IsOpen && menu.Close();
        }

        public bool TogglePause()
        {
            // 割り当ての入力待ちの Esc / Start は待ちをやめるためのもので、開け閉めには使わない。
            if (PlayerBindings.IsCapturingInput)
            {
                return false;
            }

            return IsPaused ? ClosePause() : OpenPause();
        }

        // 出来事のキーで振動と音を出す。feedback.json に行のある出来事はその行で出し、行に音が無ければ sounds.json の同じキーを鳴らす。
        public void Cue(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

            var feedback = Feedback;
            var entry = feedback != null ? feedback.Spec.Find(key) : null;
            if (entry != null)
            {
                feedback.Play(key);
            }

            var sounds = Sounds;
            if ((entry == null || !entry.HasSound) && sounds != null)
            {
                sounds.Play(key);
            }
        }

        private void Awake()
        {
            var problems = new List<string>();
            Content = ReadContent(problems);
            View = ReadView(problems);
            HitStop = new HitStop(ReadHitStop(problems), _arbitration);
            foreach (var problem in problems)
            {
                Debug.LogError(problem, this);
            }

            var input = ResolveInputActions();
            if (input == null)
            {
                Debug.LogError(Log.NoInputActions(KitDataPaths.SourceName(ResourcePaths.InputActionsPath)), this);
                enabled = false;
                return;
            }

            try
            {
                Controls = Controls.Load(input.text);
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException)
            {
                Debug.LogError(Log.InputActionsRejected(input.name, e.Message), this);
                enabled = false;
                return;
            }

            EnsureCamera();
            PrepareHost();
        }

        // カメラの ScreenEffects を KitHost に拾わせるので、カメラを用意した後に呼ぶ。
        private void PrepareHost()
        {
            _host = GetComponent<KitHost>();
            if (_host == null)
            {
                _host = gameObject.AddComponent<KitHost>();
            }

            if (!_host.IsPrepared)
            {
                UseKitTouchControls();
                _host.Prepare(new KitHostOptions(SettingsKeyPrefix, Controls.Actions, InputActions.MapName, Controls.Pause, _hostParts));
            }

            // 置いてある部品に作り手が入れた JSON があっても、このキットの出来事のキーはキットの JSON にしか無いので、キットの組を入れる。
            var sounds = _host.Sounds;
            if (sounds != null)
            {
                sounds.Use(ReadSounds());
                if (_soundCatalog != null)
                {
                    sounds.Catalog = _soundCatalog;
                }
            }

            var feedback = _host.Feedback;
            if (feedback != null)
            {
                feedback.Use(ReadFeedback());
            }

            var music = _host.Music;
            if (music != null && _musicCatalog != null)
            {
                music.Catalog = _musicCatalog;
            }

            _listenedMenu = _host.PauseMenu;
            if (_listenedMenu != null)
            {
                _listenedMenu.Closed += OnPauseClosed;
            }
        }

        // KitHost はタッチ操作の並べ方を Resources の決まったパスから読むので、その読み口だけをキットのフォルダの JSON に向ける。
        private void UseKitTouchControls()
        {
            var touch = ResolveTouchControls();
            if (touch == null)
            {
                return;
            }

            var read = _host.ResourceReader;
            _host.ResourceReader = path => string.Equals(path, TouchControlsJson.ResourcePath, StringComparison.Ordinal)
                ? touch
                : read != null ? read(path) : Resources.Load<TextAsset>(path);
        }

        // Awake で始めると、同じシーンの他の部品が Awake や OnEnable で GameStarted を聞く前に出てしまうので、最初のゲームは Start で始める。
        private void Start()
        {
            if (Game == null)
            {
                NewGame();
            }
        }

        private void OnEnable()
        {
            Controls?.Enable();
        }

        // 止めている途中で無効にしたり Play を抜けたりしても、遅い時間を残さない。
        private void OnDisable()
        {
            Controls?.Disable();
            RestoreTime();
        }

        private void OnDestroy()
        {
            // 閉じると止めていた操作を有効に戻すので、操作を捨てる前に閉じる。
            ClosePause();
            if (_listenedMenu != null)
            {
                _listenedMenu.Closed -= OnPauseClosed;
                _listenedMenu = null;
            }

            RestoreTime();
            Controls?.Dispose();
            Controls = null;
            if (_stage != null)
            {
                Destroy(_stage.gameObject);
            }
        }

        private void Update()
        {
            if (!IsReady)
            {
                return;
            }

            StepTime(Time.unscaledDeltaTime);
            GatePause();
            if (Game.IsOver)
            {
                if (!IsPaused && Controls.Restart.WasPressedThisFrame())
                {
                    NewGame();
                }

                return;
            }

            if (IsPaused)
            {
                return;
            }

            _input = Controls.Read();
            Advance(_input, Time.deltaTime);
            GatePause();
        }

        // KitHost は Pause が有効な間に押されたら開け閉めするので、終わった後は止めて、同じ Start をやり直しだけに効かせる。
        // やり直した後に有効へ戻すのを次のフレームの頭にするのは、やり直しに押した Start で、同じフレームにポーズまで開かないようにするため。
        // 終わった後でもフォーカスを失って開いたポーズは、Pause で閉じられるよう有効に戻す。
        private void GatePause()
        {
            var pause = Controls.Pause;
            if (Game.IsOver && !IsPaused)
            {
                if (pause.enabled)
                {
                    pause.Disable();
                }

                return;
            }

            // マップごと止まっている間 (Bootstrap を無効にした間や割り当ての入力待ち) は、Pause だけを先に動かさない。
            if (!pause.enabled && !PlayerBindings.IsCapturingInput && (IsPaused || Controls.Restart.enabled))
            {
                pause.Enable();
            }
        }

        // ポーズの間と、その前に刻みが進まなかったフレームの押下を、閉じた後の最初の刻みに持ち込まない。
        private void OnPauseClosed()
        {
            _steps?.Reset();
        }

        private void ResetSteps()
        {
            _steps = new FrameClock<InputFrame>(
                Content.Tuning.StepsPerSecond,
                Content.Tuning.MaxStepsPerFrame,
                (input, presses) => input.WithPresses(presses),
                () => !Game.IsOver,
                StepOnce);
        }

        private void StepOnce(InputFrame input)
        {
            _events.Clear();
            _brawlEvents.Clear();
            Game.Step(input, _events, _brawlEvents);
            Report();
        }

        // 置き場所は CameraRig が LateUpdate で決めるので、ここでは透視と描く奥行きだけを合わせる。
        private void LateUpdate()
        {
            if (!IsReady || _camera == null)
            {
                return;
            }

            BeltCamera.Lens(_camera, View);
        }

        // 区画の中で映す範囲の真ん中を追わせ、始めの位置へすぐ置く。Game を作り直したときに、新しい Game の自機へ付け直す。
        private void FollowPlayer()
        {
            if (_rig == null)
            {
                return;
            }

            // 帯を横から映すカメラを、速さで寄せたり傾けたりしないよう、手触りには止まっている入力を渡す。
            _rig.Follow(
                () => BeltCamera.Focus(BeltCamera.TargetX(Game, View, Aspect()), View, Content.Tuning.LaneDepth).ToNumerics(),
                () => default(CameraFeelInput));
            _rig.Snap();
        }

        private float Aspect()
        {
            return _camera != null && _camera.aspect > 0f ? _camera.aspect : 16f / 9f;
        }

        // ポーズの間はポーズが止めた速さを優先し、Game のヒットストップの速さで上書きしない。
        private void StepTime(float realDeltaSeconds)
        {
            if (_arbitration.Step(
                Mathf.Max(0f, realDeltaSeconds), IsPaused, Time.timeScale, Time.fixedDeltaTime, null, out var timeScale, out var fixedDeltaTime))
            {
                Time.timeScale = timeScale;
                Time.fixedDeltaTime = fixedDeltaTime;
            }
        }

        private void RestoreTime()
        {
            if (!_arbitration.HasRequests && !_arbitration.IsApplied)
            {
                return;
            }

            _arbitration.CancelAll();
            if (_arbitration.Step(0f, false, Time.timeScale, Time.fixedDeltaTime, null, out var timeScale, out var fixedDeltaTime))
            {
                Time.timeScale = timeScale;
                Time.fixedDeltaTime = fixedDeltaTime;
            }
        }

        private void EnsureCamera()
        {
            if (_camera == null)
            {
                _camera = Camera.main;
            }

            if (_camera == null)
            {
                _camera = new GameObject("Camera").AddComponent<Camera>();
                _camera.clearFlags = CameraClearFlags.SolidColor;
                _camera.backgroundColor = Color.black;
            }

            _rig = _camera.GetComponent<CameraRig>();
            if (_rig == null)
            {
                _rig = _camera.gameObject.AddComponent<CameraRig>();
            }

            _rig.TargetCamera = _camera;
            _rig.UseFollow(View.CameraFollow);
            _rig.BaseFov = View.FieldOfView;
            _rig.Offset = BeltCamera.Offset(View);
            BeltCamera.Lens(_camera, View);

            if (_screenEffects == null)
            {
                _screenEffects = _camera.GetComponent<ScreenEffects>();
                if (_screenEffects == null)
                {
                    _screenEffects = _camera.gameObject.AddComponent<ScreenEffects>();
                }
            }
        }

        private void Report()
        {
            foreach (var e in _brawlEvents)
            {
                OnStruck(e);
            }

            foreach (var e in _events)
            {
                Debug.Log(Log.Line(e), this);
                Cue(SoundKeys.For(e.Kind));
                if (e.Kind == GameEventKind.Won || e.Kind == GameEventKind.Lost)
                {
                    PlayMusic();
                }

                GameEventRaised?.Invoke(e);
            }
        }

        private void OnStruck(BrawlEvent e)
        {
            Cue(SoundKeys.For(e, Game.Player));
            switch (e.Kind)
            {
                case BrawlEventKind.Hit:
                    Pulse(View.HitPulse);
                    ReportHitStop(e.HitStop);
                    break;
                case BrawlEventKind.SpecialPaid:
                    Pulse(View.SpecialPulse);
                    break;
            }
        }

        // 曲の一覧が無ければ MusicPlayback は鳴らさずに場面だけを覚えるので、そのまま続ける。
        private void PlayMusic()
        {
            var music = Music;
            if (music != null)
            {
                music.Play(MusicCueFor(Game.Outcome));
            }
        }

        // 技の JSON に書いた強さがヒットストップの JSON に無いと止まらないので、強さごとに 1 度だけ知らせる。
        private void ReportHitStop(HitStopResult result)
        {
            if (result.Outcome == HitStopOutcome.UnknownStrength && _reportedStrengths.Add(result.StrengthId ?? string.Empty))
            {
                Debug.LogWarning($"{HitStop.Format(result)}; add it to the strengths of the hit stop data", this);
            }
        }

        private void Pulse(string pulseId)
        {
            if (_screenEffects != null && !string.IsNullOrEmpty(pulseId))
            {
                _screenEffects.Pulse(pulseId);
            }
        }
    }
}
