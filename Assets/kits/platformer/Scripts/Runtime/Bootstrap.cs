using System;
using System.Collections.Generic;
using GameKit.Runtime;
using Platformer.Core;
using UnityEngine;

namespace Platformer.Runtime
{
    // 画面の文 (HUD) を持たないのは、キットの進行から表示の文と UI の型を外すため。ゲームは GameStarted で Game を受け取り、
    // そのイベントと状態 (Health・Player.Abilities・Room など) から自分の UI を作る。
    // 手触り・効果音・BGM・ポーズと設定・タッチ操作は、同じ GameObject の KitHost に用意させる。ポーズの画面は KitHost の仮の画面で、ゲームが差し替える。
    // KitHost と仮の画面より先に Update を走らせるのは、勝ち負けの後にやり直しと同じボタン (パッドの Start) で開いたポーズを、やり直したフレームと見分けて閉じるため。
    [DefaultExecutionOrder(-100)]
    public sealed class Bootstrap : MonoBehaviour
    {
        // 設定の保存先のキーの頭。キットごとに分け、ほかのキットの設定と混ぜない。
        public const string SettingsKeyPrefix = "Platformer";

        [SerializeField]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField]
        private AssetOverride<TextAsset> _abilities;

        [SerializeField]
        private AssetOverride<TextAsset> _enemies;

        [SerializeField]
        private AssetOverride<TextAsset> _behaviors;

        [SerializeField]
        private AssetOverride<TextAsset> _rooms;

        [SerializeField]
        private AssetOverride<TextAsset> _inputActions;

        [SerializeField, Tooltip("出来事ごとのヒットストップ・振動・鳴らす音のキーの JSON。空なら Resources/Platformer/feedback.json を読む")]
        private AssetOverride<TextAsset> _feedback;

        [SerializeField, Tooltip("効果音のキーごとのクリップ・音量・間引きの JSON。空なら Resources/Platformer/sounds.json を読む")]
        private AssetOverride<TextAsset> _sounds;

        [SerializeField]
        private Look _look = new Look();

        [SerializeField, Tooltip("効果音のキー (sounds.json の clips。書かなければ key) ごとのクリップ。空なら Resources のカタログを使い、それも無ければ鳴らさずに遊ぶ")]
        private SoundCatalog _soundCatalog;

        [SerializeField, Tooltip("遊んでいる間 (Match)・勝ち (Victory)・負け (Defeat) の曲。空なら Resources のカタログを使い、それも無ければ無音のまま遊ぶ")]
        private MusicCatalog _musicCatalog;

        [SerializeField]
        private Camera _camera;

        [SerializeField, Tooltip("敵のビヘイビアツリーの揺らぎの種。同じ種なら同じ入力で同じ動きになる")]
        private int _seed;

        [SerializeField, Tooltip("セーブ地点の進みを残すセーブの名前。ゲームごとに変えると、別のゲームのセーブを読まない")]
        private string _saveSlot = Game.DefaultSaveSlot;

        private GameKit.Core.ISaveStorage _storage;
        private Stage _stage;
        private CameraRig _rig;
        private KitHost _host;
        private SettingsMenuHost _settings;
        private RunRecorder _recorder;
        private BestRun _best;
        private GhostRun _ghost;
        private GhostView _ghostView;
        private bool _ghostChecked;
        private int _restartedFrame = -1;

        // 止まった後の 1 フレームで刻みを溜め込みすぎないよう、1 フレームに進める刻みの数は tuning.json の maxStepsPerFrame で抑える。
        // GameKit.Core を using しないのは、Platformer.Core の AbilitySpec と同じ名前の型があり、どちらか決まらなくなるため。
        private GameKit.Core.FrameClock<InputFrame> _steps;

        public event Action<Game> GameStarted;

        public Content Content { get; private set; }

        public Game Game { get; private set; }

        public Controls Controls { get; private set; }

        public Stage Stage => _stage;

        public Camera Camera => _camera;

        // 自機を追ってカメラを置く。Awake でカメラに付ける。
        public CameraRig Rig => _rig;

        public Look Look => _look;

        // 手触り・音・ポーズなどを用意した部品。Awake で同じ GameObject から引くか足して、Platformer の操作で用意する。
        public KitHost Host => _host;

        // 差し替えの欄に入っているカタログ。空なら null で、SoundPlayer と MusicPlayback が Resources のカタログを探す。
        public SoundCatalog SoundCatalog => _soundCatalog;

        public MusicCatalog MusicCatalog => _musicCatalog;

        // Game のイベントから効果音のキーを鳴らす。Awake で KitHost が付ける。
        public SoundPlayer Sounds => _host != null ? _host.Sounds : null;

        // Game のイベントからヒットストップ・振動・効果音を出す。Awake で KitHost が付ける。
        public FeedbackPlayer Feedback => _host != null ? _host.Feedback : null;

        // 遊んでいる間・勝ち・負けの曲を鳴らす。Awake で KitHost が付ける。
        public MusicPlayback Music => _host != null ? _host.Music : null;

        // ポーズと設定の進行。Awake で KitHost が付けて Platformer の操作のマップにつなぐ。ゲームは Opened・Closed・Menu から画面を作る。
        public SettingsMenuHost Settings => _settings;

        public bool IsPaused => _settings != null && _settings.IsOpen;

        // 今の回の記録。Continue で前からあるセーブに戻った回は IsDiscarded が立ち、ゴールしても残さない。
        public RunRecorder Recorder => _recorder;

        // 一番速くゴールした回の記録。Awake で保存先から読む。
        public BestRun BestRun => _best;

        // 始めから遊んでいる間だけ、一番速い回を流し直すゴースト。記録が無いか tuning.json の ghost が false なら null。
        public GhostRun Ghost => _ghost;

        public GhostView GhostView => _ghostView;

        // 記録の頭に入れる、読んだ JSON の値。Awake で決める。
        public ulong ContentHash { get; private set; }

        public string SaveSlot => string.IsNullOrWhiteSpace(_saveSlot) ? Game.DefaultSaveSlot : _saveSlot.Trim();

        public bool IsReady => Game != null && Controls != null && _stage != null;

        // 差し替えの欄に入っている JSON。空の欄は null で、Play ではキットの Resources/Platformer のファイルを読む。
        public DataFileSet Files => ResourcePaths.NewFiles()
            .Set(ResourcePaths.TuningFile, _tuning.Asset)
            .Set(ResourcePaths.AbilitiesFile, _abilities.Asset)
            .Set(ResourcePaths.EnemiesFile, _enemies.Asset)
            .Set(ResourcePaths.BehaviorsFile, _behaviors.Asset)
            .Set(ResourcePaths.RoomsFile, _rooms.Asset)
            .Set(ResourcePaths.InputActionsFile, _inputActions.Asset)
            .Set(ResourcePaths.FeedbackFile, _feedback.Asset)
            .Set(ResourcePaths.SoundsFile, _sounds.Asset);

        // やり直しのボタンを押したフレームは、同じボタンで開いたポーズを新しい遊びに持ち込まないよう開かない。
        private bool CanPause => IsReady && Game.Outcome == Outcome.None && Time.frameCount != _restartedFrame;

        public void Wire(Camera camera)
        {
            _camera = camera;
        }

        // セーブ地点の進みを書く置き場。Awake より前に入れなければ、Play では FileSaveStorage を使う。
        public void UseSaves(GameKit.Core.ISaveStorage storage)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        }

        // 別の部屋を遊ぶゲームが同じ名前のセーブを読むと、知らない部屋のセーブを断って始めからになるので、シーンを組むときにゲームごとの名前を入れる。
        public void UseSaveSlot(string slot)
        {
            if (string.IsNullOrWhiteSpace(slot))
            {
                throw new ArgumentException("the save slot must not be empty", nameof(slot));
            }

            _saveSlot = slot.Trim();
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
            _abilities = files[ResourcePaths.AbilitiesFile];
            _enemies = files[ResourcePaths.EnemiesFile];
            _behaviors = files[ResourcePaths.BehaviorsFile];
            _rooms = files[ResourcePaths.RoomsFile];
            _inputActions = files[ResourcePaths.InputActionsFile];
            _feedback = files[ResourcePaths.FeedbackFile];
            _sounds = files[ResourcePaths.SoundsFile];
        }

        // シーンの組み立てと Play で同じ読み方をするよう、読む元を差し替えの参照か Resources から決めるところまでをここに置く。
        public static Content LoadContent(
            TextAsset tuning, TextAsset abilities, TextAsset enemies, TextAsset behaviors, TextAsset rooms, ICollection<string> problems)
        {
            return ContentJson.Read(
                KitDataPaths.Source(tuning, ResourcePaths.TuningPath),
                KitDataPaths.Source(abilities, ResourcePaths.AbilitiesPath),
                KitDataPaths.Source(enemies, ResourcePaths.EnemiesPath),
                KitDataPaths.Source(behaviors, ResourcePaths.BehaviorsPath),
                KitDataPaths.Source(rooms, ResourcePaths.RoomsPath),
                problems);
        }

        public static Content LoadContentFromResources(ICollection<string> problems)
        {
            return LoadContent(ResourcePaths.NewFiles(), problems);
        }

        // 空の欄はキットの Resources/Platformer のファイルで埋めて読む。
        public static Content LoadContent(DataFileSet files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var resolved = files.WithResources(ResourcePaths.Folder);
            return ContentJson.Read(
                resolved.Source(ResourcePaths.TuningFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.AbilitiesFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.EnemiesFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.BehaviorsFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.RoomsFile, ResourcePaths.Folder),
                problems);
        }

        // 空の欄はキットの Resources/Platformer のファイルで埋め、LoadContent と同じ文から作る。
        public static ulong ContentHashOf(DataFileSet files)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var resolved = files.WithResources(ResourcePaths.Folder);
            var texts = new List<string>();
            foreach (var name in ResourcePaths.ContentFiles)
            {
                texts.Add(resolved.Source(name, ResourcePaths.Folder).Text);
            }

            return GameHash.Content(texts);
        }

        // 手触りの誤りで遊べなくならないよう、読めなければ何も出さずに続ける。
        public static GameKit.Core.FeedbackSpec LoadFeedback(DataFileSet files)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var source = files.WithResources(ResourcePaths.Folder).Source(ResourcePaths.FeedbackFile, ResourcePaths.Folder);
            if (!source.Found)
            {
                Debug.LogWarning($"{Log.Tag} no '{source.Name}' was found; no hit stop or rumble is played");
                return GameKit.Core.FeedbackSpec.Default;
            }

            return FeedbackPlayer.ReadSpec(source.Text, source.Name);
        }

        // 音の誤りで遊べなくならないよう、読めなければ行の無いまま続ける。行が無くても、カタログにキーと同じ Id のクリップがあれば鳴る。
        public static GameKit.Core.SoundSpec LoadSounds(DataFileSet files)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var source = files.WithResources(ResourcePaths.Folder).Source(ResourcePaths.SoundsFile, ResourcePaths.Folder);
            if (!source.Found)
            {
                Debug.LogWarning($"{Log.Tag} no '{source.Name}' was found; only the catalog clips named after the sound keys are played");
                return GameKit.Core.SoundSpec.Default;
            }

            return SoundPlayer.ReadSpec(source.Text, source.Name);
        }

        // Awake の外でも同じ読み方を確かめられるよう、差し替えの参照を先に見て空なら Resources を読むところを分ける。
        public Content ReadContent(ICollection<string> problems)
        {
            return LoadContent(Files, problems);
        }

        public GameKit.Core.FeedbackSpec ReadFeedback()
        {
            return LoadFeedback(Files);
        }

        public GameKit.Core.SoundSpec ReadSounds()
        {
            return LoadSounds(Files);
        }

        public TextAsset ResolveInputActions()
        {
            return _inputActions.Resolve(() => Resources.Load<TextAsset>(ResourcePaths.InputActionsPath));
        }

        public void NewGame()
        {
            if (Content == null)
            {
                throw new InvalidOperationException("the content is read in Awake; call NewGame after it");
            }

            Settle();
            if (Game != null)
            {
                Unsubscribe(Game);
            }

            _recorder?.Dispose();
            Game = new Game(Content, _storage, SaveSlot, OnLogged, _seed);
            _recorder = new RunRecorder(Game, ContentHash, _seed, DateTime.UtcNow);
            _ghost = StartGhost();
            _ghostChecked = false;
            ResetSteps();
            Subscribe(Game);
            if (_stage == null)
            {
                _stage = Stage.Create(Game, _look);
            }
            else
            {
                _stage.Sync(Game);
            }

            if (_ghost != null && _ghostView == null)
            {
                _ghostView = GhostView.Create(_look, Content.Spec);
            }

            _ghostView?.Sync(_ghost, Game);
            FollowPlayer();
            PlayMusic(GameKit.Core.MusicCue.Match);
            GameStarted?.Invoke(Game);
        }

        // 負けたら最後のセーブへ戻り、勝ったら始めから遊び直す。勝った後にセーブへ戻すと、ゴールの手前からやり直すだけになるため。
        public void Restart()
        {
            if (Game == null || Game.Outcome == Outcome.Won)
            {
                NewGame();
                return;
            }

            Settle();
            Game.Continue();
            ResetSteps();
            SyncViews();
            SnapCamera();
            PlayMusic(GameKit.Core.MusicCue.Match);
        }

        // 遊んでいる間だけ開く。勝ち負けが決まった後は、同じボタン (パッドの Start) をやり直しに使う。
        public bool OpenPause()
        {
            if (!CanPause || _settings == null || !_settings.IsConfigured)
            {
                return false;
            }

            return _settings.IsOpen || _settings.Open();
        }

        public bool ClosePause()
        {
            return _settings != null && _settings.IsOpen && _settings.Close();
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

        // 描画の 1 フレームぶん進める。止めている間と勝ち負けが決まった後は刻みを進めず、見た目だけを今の進行に合わせる。進めた刻みの数を返す。
        public int Advance(InputFrame input, double deltaSeconds)
        {
            if (!IsReady)
            {
                throw new InvalidOperationException("the game starts in Start; call Advance after it");
            }

            var steps = 0;
            if (!IsPaused && Game.Outcome == Outcome.None)
            {
                steps = _steps.Advance(input, input.Presses, deltaSeconds);
            }

            SyncViews();
            return steps;
        }

        private static void OnLogged(string line) => Debug.Log(line);

        // 負けている間とポーズの間に溜まった端数の秒と押下を、遊び直した・閉じた後の最初の刻みに持ち込まない。
        private void ResetSteps()
        {
            _steps = new GameKit.Core.FrameClock<InputFrame>(
                Content.Spec.StepsPerSecond,
                Content.Spec.MaxStepsPerFrame,
                (input, presses) => input.WithPresses(presses),
                () => Game.Outcome == Outcome.None,
                StepOnce);
        }

        // 記録は Game.Step の前に取る。Step の中で勝つと、その刻みまでを記録として閉じるため。
        private void StepOnce(InputFrame input)
        {
            _recorder?.Record(input);
            Game.Step(input);
            StepGhost();
        }

        private void StepGhost()
        {
            if (_ghost == null || _ghost.IsEnded)
            {
                return;
            }

            _ghost.Advance();
            if (_ghost.IsEnded && !_ghostChecked)
            {
                _ghostChecked = true;
                if (!_ghost.Matches)
                {
                    Debug.LogWarning(Log.GhostMismatch(
                        _ghost.Replay.Header.FinalStateHash.ToString("X16", System.Globalization.CultureInfo.InvariantCulture),
                        GameHash.Of(_ghost.Game).ToString()));
                }
            }
        }

        // 記録が読めないときは、ゴーストを出さずに遊ばせる。
        private GhostRun StartGhost()
        {
            if (!Content.Spec.Ghost || _best?.Best == null)
            {
                return null;
            }

            try
            {
                return new GhostRun(Content, _best.Best);
            }
            catch (ArgumentException e)
            {
                Debug.LogWarning(Log.GhostUnreadable(e.Message));
                return null;
            }
        }

        private void KeepRun()
        {
            if (_recorder == null || _best == null)
            {
                return;
            }

            if (_recorder.IsDiscarded)
            {
                Debug.Log(Log.GhostDiscarded());
                return;
            }

            var replay = _recorder.Finish();
            if (replay != null)
            {
                _best.Offer(replay);
            }
        }

        // ヒットストップで遅くした時間・揺れている振動・ポーズで止めた時間・下げた BGM を、遊び直した後に残さない。
        private void Settle()
        {
            if (_host != null)
            {
                _host.Settle();
            }
        }

        private void Awake()
        {
            var problems = new List<string>();
            Content = ReadContent(problems);
            foreach (var problem in problems)
            {
                Debug.LogError(problem);
            }

            var input = ResolveInputActions();
            if (input == null)
            {
                Debug.LogError(Log.NoInputActions(KitDataPaths.SourceName(ResourcePaths.InputActionsPath)));
                enabled = false;
                return;
            }

            try
            {
                Controls = Controls.Load(input.text);
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException)
            {
                Debug.LogError(Log.InputActionsRejected(input.name, e.Message));
                enabled = false;
                return;
            }

            _storage ??= CreateStorage();
            EnsureCamera();
            ContentHash = ContentHashOf(Files);
            _best = new BestRun(_storage, SaveSlot, OnLogged);
            _best.Load(ContentHash, Content.Spec.StepsPerSecond);
            SetUpHost();
        }

        private void SetUpHost()
        {
            _host = GetComponent<KitHost>();
            if (_host == null)
            {
                _host = gameObject.AddComponent<KitHost>();
            }

            if (_host.IsPrepared)
            {
                Debug.LogWarning($"{Log.Tag} the {nameof(KitHost)} on '{name}' was prepared before the bootstrap with the key prefix '{_host.Options.KeyPrefix}'; using its parts as they are");
            }
            else
            {
                PrepareSettingsSpec();
                ReadTouchControlsFromTheKit();
                _host.Prepare(new KitHostOptions(SettingsKeyPrefix, Controls.Actions, InputActions.MapName, Controls.Pause));
            }

            var sounds = _host.Sounds;
            if (sounds != null)
            {
                sounds.Use(ReadSounds());

                // 空の欄で上書きすると、SoundPlayer が Resources のカタログを探さなくなるので、入っているときだけ渡す。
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

            _settings = _host.PauseMenu;
            if (_settings != null)
            {
                _settings.Opened += OnPauseOpened;
                _settings.Closed += OnResumed;
            }
        }

        // 止めるマップと残すアクションが書かれていなければ、Platformer のマップを止めて Pause だけを残す。残さないと閉じるボタンも止まるため。
        // KitHost は同じ GameObject に置いてある SettingsMenuHost の Spec を引き継ぐので、用意させる前に置いて入れておく。
        private void PrepareSettingsSpec()
        {
            var settings = GetComponent<SettingsMenuHost>();
            if (settings == null)
            {
                settings = gameObject.AddComponent<SettingsMenuHost>();
            }

            var spec = settings.Spec;
            var keep = new List<string>(spec.KeepEnabled);
            if (!keep.Contains(InputActions.PausePath))
            {
                keep.Add(InputActions.PausePath);
            }

            var suspend = spec.SuspendMaps.Count > 0 ? spec.SuspendMaps : new[] { InputActions.MapName };
            settings.Use(new GameKit.Core.SettingsMenuSpec(spec.Pages, spec.TimeMode, suspend, keep));
        }

        // KitHost はタッチ操作の並べ方を自分の欄か Resources/Tuning から読み、キットのフォルダの JSON を渡す口を持たないので、読み手を包んでそのパスだけを差し替える。
        // KitHost の欄に JSON が入っていれば、そちらが先に使われる。
        private void ReadTouchControlsFromTheKit()
        {
            var inner = _host.ResourceReader;
            _host.ResourceReader = path => string.Equals(path, GameKit.Core.TouchControlsJson.ResourcePath, StringComparison.Ordinal)
                ? Resources.Load<TextAsset>(ResourcePaths.TouchControlsPath)
                : inner != null ? inner(path) : Resources.Load<TextAsset>(path);
        }

        // Awake で始めないのは、Awake の順は決まっておらず、ほかの部品が Awake で GameStarted に付く前に最初の GameStarted を出しうるため。
        private void Start()
        {
            NewGame();
        }

        // 置き場を作れない環境 (書き込めない persistentDataPath など) でも遊べるよう、セーブを Game の中にだけ残して続ける。
        private static GameKit.Core.ISaveStorage CreateStorage()
        {
            try
            {
                return FileSaveStorage.CreateDefault();
            }
            catch (Exception e) when (e is ArgumentException || e is System.IO.IOException || e is UnauthorizedAccessException || e is NotSupportedException)
            {
                Debug.LogWarning(Log.SaveFolderUnavailable(e.Message));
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

        // 止めた時間・ヒットストップ・振動は、KitHost が自分の OnDestroy で戻す。
        private void OnDestroy()
        {
            if (_settings is object)
            {
                _settings.Opened -= OnPauseOpened;
                _settings.Closed -= OnResumed;
            }

            // MusicPlayback がシーンを越えて残る物に付いていると、勝ちや負けの曲を次のシーンへ持ち込むので止める。
            PlayMusic(GameKit.Core.MusicCue.None);
            if (Game != null)
            {
                Unsubscribe(Game);
            }

            _recorder?.Dispose();
            _recorder = null;
            _ghost = null;
            Controls?.Dispose();
            Controls = null;
            if (_stage != null)
            {
                Destroy(_stage.gameObject);
            }

            if (_ghostView != null)
            {
                Destroy(_ghostView.gameObject);
            }
        }

        private void Update()
        {
            if (!IsReady)
            {
                return;
            }

            // Pause のボタンは KitHost が読んで開け閉めする。ここでも読むと、開いた同じフレームに閉じてしまう。
            if (!IsPaused && Game.Outcome != Outcome.None)
            {
                if (Controls.Restart.WasPressedThisFrame())
                {
                    _restartedFrame = Time.frameCount;
                    Restart();
                }

                SyncViews();
                return;
            }

            Advance(Controls.Read(), Time.deltaTime);
        }

        // 置き場所は CameraRig が LateUpdate で決めるので、ここでは正射影の大きさと奥行きだけを合わせる。
        private void LateUpdate()
        {
            if (!IsReady || _camera == null)
            {
                return;
            }

            SideCamera.Lens(_camera, Content.Spec.CameraHeight, Content.Spec.CameraDistance);
        }

        private void SyncViews()
        {
            if (_stage != null)
            {
                _stage.Sync(Game);
            }

            if (_ghostView != null)
            {
                _ghostView.Sync(_ghost, Game);
            }
        }

        private void OnResumed()
        {
            if (Game != null)
            {
                ResetSteps();
            }
        }

        // KitHost の Pause のボタン・仮の画面・フォーカスを失ったときのポーズは OpenPause を通らずに開くので、遊んでいない間に開いたら閉じ直す。
        private void OnPauseOpened()
        {
            if (CanPause || _settings == null)
            {
                return;
            }

            Debug.Log($"{Log.Tag} the pause opens only while playing; closing it again");
            _settings.Close();
        }

        private void PlayMusic(GameKit.Core.MusicCue cue)
        {
            var music = Music;
            if (music != null)
            {
                music.Play(cue);
            }
        }

        private void PlaySound(string key)
        {
            var sounds = Sounds;
            if (sounds != null)
            {
                sounds.Play(key);
            }
        }

        // 音は feedback.json の行の sound から、手触りと一緒に鳴る。
        private void Feel(string key)
        {
            var feedback = Feedback;
            if (feedback != null)
            {
                feedback.Play(key);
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
            SideCamera.Lens(_camera, Content.Spec.CameraHeight, Content.Spec.CameraDistance);
        }

        // 部屋の中で映す範囲の真ん中を追わせる。Game を作り直したときに、新しい Game の自機へ付け直す。
        private void FollowPlayer()
        {
            if (_rig == null)
            {
                return;
            }

            _rig.Offset = SideCamera.Offset(Content.Spec.CameraDistance);

            // 先読みを付けると、部屋の端で止めた点より先へカメラが進んで部屋の外を映す。遅れの上限も、部屋を移る間の流れを引き寄せないよう外す。
            _rig.UseFollow(new GameKit.Core.CameraFollowSpec(
                lookaheadSeconds: 0f,
                lookaheadMaxDistance: 0f,
                maxLagDistance: float.MaxValue));

            // 横から映すカメラを、速さで寄せたり傾けたりしないよう、手触りには止まっている入力を渡す。
            _rig.Follow(() => CameraFocus().ToNumerics(), () => default(GameKit.Core.CameraFeelInput));
            SnapCamera();
        }

        private Vector3 CameraFocus()
        {
            var focus = Game.Player.Body.Box.Center;
            return SideCamera.Focus(new Vector2(focus.X, focus.Y), new Vector2(Game.Grid.Width, Game.Grid.Height), Content.Spec.CameraHeight, _camera.aspect);
        }

        // 部屋は原点に組み直すので、追従の遅れを残すと前の部屋の位置から流れて見える。部屋に入ったら今の部屋へ置き直す。
        private void SnapCamera()
        {
            if (_rig != null && Game != null)
            {
                _rig.Snap();
            }
        }

        private void Subscribe(Game game)
        {
            game.RoomEntered += OnRoomEntered;
            game.AbilityGained += OnAbilityGained;
            game.Saved += OnSaved;
            game.PlayerHurt += OnPlayerHurt;
            game.PlayerAttacked += OnPlayerAttacked;
            game.EnemyHurt += OnEnemyHurt;
            game.EnemyKilled += OnEnemyKilled;
            game.EnemyShot += OnEnemyShot;
            game.Ended += OnEnded;
        }

        private void Unsubscribe(Game game)
        {
            game.RoomEntered -= OnRoomEntered;
            game.AbilityGained -= OnAbilityGained;
            game.Saved -= OnSaved;
            game.PlayerHurt -= OnPlayerHurt;
            game.PlayerAttacked -= OnPlayerAttacked;
            game.EnemyHurt -= OnEnemyHurt;
            game.EnemyKilled -= OnEnemyKilled;
            game.EnemyShot -= OnEnemyShot;
            game.Ended -= OnEnded;
        }

        private void OnRoomEntered(RoomSpec room, string exitId)
        {
            PlaySound(SoundKeys.RoomEntered);
            SnapCamera();
        }

        private void OnAbilityGained(AbilitySpec ability, PickupSpec pickup) => Feel(FeedbackKeys.AbilityGained);

        private void OnSaved(Progress progress) => Feel(FeedbackKeys.Saved);

        private void OnPlayerHurt(int damage, string sourceId) => Feel(FeedbackKeys.PlayerHurt);

        private void OnPlayerAttacked() => PlaySound(SoundKeys.Attack);

        private void OnEnemyHurt(Enemy enemy, int damage) => Feel(FeedbackKeys.AttackHit);

        private void OnEnemyKilled(Enemy enemy) => Feel(FeedbackKeys.EnemyKilled);

        private void OnEnemyShot(Enemy enemy) => PlaySound(SoundKeys.EnemyShot);

        private void OnEnded(Outcome outcome)
        {
            var won = outcome == Outcome.Won;
            Feel(won ? FeedbackKeys.Won : FeedbackKeys.Lost);
            PlayMusic(won ? GameKit.Core.MusicCue.Victory : GameKit.Core.MusicCue.Defeat);
            if (won)
            {
                KeepRun();
            }
        }
    }
}
