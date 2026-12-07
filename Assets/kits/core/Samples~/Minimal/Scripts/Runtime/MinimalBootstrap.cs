using System;
using System.Collections.Generic;
using System.IO;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace GameKit.Samples.Minimal
{
    // IPauseState を持つのは、CutscenePlayer が TimeScaleArbiter.Pause を見て、同意を尋ねる間と一時停止の間はカットを進めないようにするため。
    public sealed class MinimalBootstrap : MonoBehaviour, IPauseState
    {
        public const string LogTag = MinimalTexts.LogTag;

        // シューターのセーブ (saves) と別のフォルダーにし、同じプロジェクトでも互いのファイルに触れないようにする。
        public const string SaveFolderName = "GameKitMinimal";

        // シューターの音量 (GameKit.VolumeSettings) と別のキーにし、同じプロジェクトに入れても互いのミュートを読まないようにする。
        public const string DefaultVolumeKey = "GameKit.Minimal.VolumeSettings";

        // 止まった後の 1 フレームで壁を抜けないよう、1 回に進める時間を抑える。
        public const float MaxStepSeconds = 0.1f;

        // オフラインのサンプルなので、ヒットストップは断らない。
        public const SlowMotion HitStopRule = SlowMotion.On;

        [SerializeField]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField]
        private AssetOverride<TextAsset> _inputActions;

        [SerializeField, Tooltip("陣営と関係の JSON。空なら Resources/" + MinimalResources.FactionsPath + " から読む")]
        private AssetOverride<TextAsset> _factions;

        [SerializeField, Tooltip("ヒットストップの強さの JSON。空なら Resources/" + MinimalResources.HitStopPath + " から読む")]
        private AssetOverride<TextAsset> _hitStop;

        [SerializeField, Tooltip("暗転・明転の長さとシーンの Id の JSON。空なら Resources/" + MinimalResources.SceneTransitionPath + " から読む")]
        private AssetOverride<TextAsset> _sceneTransition;

        [SerializeField, Tooltip("ボタン表示の表の JSON。空なら Resources/" + MinimalResources.ButtonGlyphsPath + " から読む")]
        private AssetOverride<TextAsset> _buttonGlyphs;

        [SerializeField, Tooltip("保存が無いときの音量の JSON。空なら Resources/" + MinimalResources.VolumePath + " から読む")]
        private AssetOverride<TextAsset> _volumeDefaults;

        [SerializeField, Tooltip("自動の一時停止のきっかけの JSON。空なら Resources/" + MinimalResources.AutoPausePath + " から読む")]
        private AssetOverride<TextAsset> _autoPauseTuning;

        [SerializeField, Tooltip("陣営の色と色覚のモードごとの色の JSON。空なら Resources/" + MinimalResources.PalettesPath + " から読む")]
        private AssetOverride<TextAsset> _palettes;

        [SerializeField, Tooltip("タッチのスティックとボタンの JSON。空なら Resources/" + MinimalResources.TouchControlsPath + " から読む")]
        private AssetOverride<TextAsset> _touchControls;

        [SerializeField, Tooltip("起動時に尋ねる文書の JSON。空なら Resources/" + MinimalResources.ConsentPath + " から読む")]
        private AssetOverride<TextAsset> _consentDocuments;

        [SerializeField, Tooltip("1 日の長さと光のキーフレームの JSON。空なら Resources/" + MinimalResources.TimeOfDayPath + " から読む")]
        private AssetOverride<TextAsset> _timeOfDayTuning;

        [SerializeField, Tooltip("ロード画面のヒントの JSON。空なら Resources/" + MinimalResources.LoadingHintsPath + " から読む")]
        private AssetOverride<TextAsset> _loadingHints;

        [SerializeField, Tooltip("オフラインで持っていることにする DLC の JSON。空なら Resources/" + MinimalResources.OwnershipPath + " から読む")]
        private AssetOverride<TextAsset> _ownership;

        [SerializeField, Tooltip("デイリーの課題の JSON。空なら Resources/" + MinimalResources.ChallengesPath + " から読む")]
        private AssetOverride<TextAsset> _challenges;

        [SerializeField, Tooltip("テレメトリの送り先の JSON。空なら Resources/" + MinimalResources.TelemetryPath + " から読む")]
        private AssetOverride<TextAsset> _telemetry;

        [SerializeField, Tooltip("ストーリーから呼ぶカットの一覧の JSON。空なら Resources/" + MinimalResources.CutscenePath + " から読む")]
        private AssetOverride<TextAsset> _cutsceneJson;

        [SerializeField, Tooltip("試合の前に流すストーリーの JSON。空なら Resources/" + MinimalResources.OpeningStoryPath + " から読む")]
        private AssetOverride<TextAsset> _openingStory;

        [SerializeField, Tooltip("的のかけらの他に持てる物と、始めに持つ物の JSON。空なら Resources/" + MinimalResources.ItemsPath + " から読む")]
        private AssetOverride<TextAsset> _items;

        [SerializeField, Tooltip("装備のスロットと装備の補正の JSON。空なら Resources/" + MinimalResources.EquipmentPath + " から読む")]
        private AssetOverride<TextAsset> _equipment;

        [SerializeField, Tooltip("クラフトのレシピの JSON。空なら Resources/" + MinimalResources.RecipesPath + " から読む")]
        private AssetOverride<TextAsset> _recipes;

        [SerializeField, Tooltip("図鑑の段階と項目の JSON。空なら Resources/" + MinimalResources.CodexPath + " から読む")]
        private AssetOverride<TextAsset> _codex;

        [SerializeField, Tooltip("ファストトラベルの移動先の JSON。空なら Resources/" + MinimalResources.FastTravelPath + " から読む")]
        private AssetOverride<TextAsset> _fastTravel;

        [SerializeField, Tooltip("探索済みの範囲を数える格子の JSON。空なら Resources/" + MinimalResources.MapRevealPath + " から読む")]
        private AssetOverride<TextAsset> _mapReveal;

        [SerializeField, Tooltip("カメラの追従の JSON。CameraRig の欄が空のときに使い、これも空なら Resources/" + MinimalResources.CameraFollowPath + " から読む")]
        private AssetOverride<TextAsset> _cameraFollow;

        [SerializeField, Tooltip("カメラの手触りの JSON。CameraRig の欄が空のときに使い、これも空なら Resources/" + MinimalResources.CameraFeelPath + " から読む")]
        private AssetOverride<TextAsset> _cameraFeel;

        [SerializeField, Tooltip("画面効果の JSON。ScreenEffects の欄が空のときに使い、これも空なら Resources/" + MinimalResources.ScreenEffectsPath + " から読む")]
        private AssetOverride<TextAsset> _screenEffectsTuning;

        [SerializeField, Tooltip("ストーリーのカメラの命令を流す部品。空ならストーリーを流さずに試合を始める")]
        private CutscenePlayer _cutscene;

        [SerializeField, Tooltip("ストーリーの台詞を出す窓。空ならこの物に足す")]
        private MessageWindow _messageWindow;

        [SerializeField, Tooltip("ストーリーのカメラの命令を CutscenePlayer につなぐ部品。空ならこの物に足す")]
        private StoryCutsceneDirector _storyDirector;

        [SerializeField, Tooltip("プレイヤーを追うカメラの部品。空ならカメラに足す")]
        private CameraRig _cameraRig;

        [SerializeField, Tooltip("当てたときに画面を弾ませる部品。空ならカメラに足す")]
        private ScreenEffects _screenEffects;

        [SerializeField]
        private MinimalLook _look = new MinimalLook();

        [SerializeField]
        private MinimalStage _stage;

        [SerializeField]
        private Camera _camera;

        [SerializeField, Tooltip("音量をかけるコンポーネント。空ならこの物に足す")]
        private VolumeApplier _volume;

        [SerializeField, Tooltip("ILoadingScreen を持つコンポーネント。空ならコードで仮の暗転 (LoadingCurtain) を作る")]
        private MonoBehaviour _loadingScreen;

        [SerializeField, Tooltip("当てたときの音を鳴らす AudioSource。空ならこの物に足す")]
        private AudioSource _audio;

        [SerializeField, Tooltip("時刻で色と向きを変える光。空なら RenderSettings.sun")]
        private Light _sun;

        [SerializeField, Tooltip("中断と復帰で一時停止を開くコンポーネント。空ならこの物に足す")]
        private AutoPauser _autoPauser;

        [SerializeField, Tooltip("ゲーム内の時刻を進めるコンポーネント。空ならこの物に足す")]
        private TimeOfDayController _timeOfDay;

        private readonly TimeScaleArbitration _arbitration = new TimeScaleArbitration();
        private readonly List<TimeScaleRequest> _expired = new List<TimeScaleRequest>();
        private readonly HashSet<string> _reportedStrengths = new HashSet<string>(StringComparer.Ordinal);
        private MinimalRecordStore _records;
        private VolumeSettingsStore _volumeStore;
        private LastUsedInputDevice _device;
        private SceneTransitionDriver _transitions;
        private LoadingCurtain _fade;
        private readonly System.Random _hintRandom = new System.Random();
        private bool[] _friendly;
        private bool _restartedDuringSwitch;
        private bool _reportedScreen;
        private TouchControlsSpec _touchSpec;
        private GameObject _touch;
        private bool _listeningForDevices;
        private InputActionReference _skipReference;
        private FileSaveStorage _local;
        private TextLookup _storyText;
        private float _choiceAxis;
        private MinimalTravelMarkers _travelMarkers;
        private readonly List<FastTravelPoint> _found = new List<FastTravelPoint>();
        private MinimalCameraWork _cameraWork;

        public event Action<MinimalTarget> TargetBroken;

        // 知らせの文のキーと、文に入れる名前のキー (無ければ null)。文は HUD が今の言語で引く。
        public event Action<string, string> Noticed;

        public event Action<MinimalTarget> TargetSpared;

        public event Action PlayerFell;

        public MinimalSpec Spec { get; private set; }

        public FactionTable Factions { get; private set; }

        public HitStop HitStop { get; private set; }

        public SceneTransitionSpec TransitionSpec { get; private set; }

        public MinimalGame Game { get; private set; }

        public MinimalContent Content { get; private set; } = MinimalContent.Empty;

        public MinimalDiscovery Discovery { get; private set; }

        public MinimalTravelMarkers TravelMarkers => _travelMarkers;

        public MinimalTexts Texts { get; private set; }

        public MinimalControls Controls { get; private set; }

        public MinimalButtonHints Hints { get; private set; }

        public VolumeSettings Volume { get; private set; }

        public VolumeSettingsStore VolumeStore => _volumeStore;

        public MinimalRecord Record { get; private set; } = MinimalRecord.Empty;

        public MinimalStage Stage => _stage;

        public Camera Camera => _camera;

        public CameraRig CameraRig => _cameraRig;

        public ScreenEffects ScreenEffects => _screenEffects;

        public MinimalCameraWork CameraWork => _cameraWork;

        public VolumeApplier VolumeApplier => _volume;

        public TimeScaleArbitration TimeScale => _arbitration;

        public SceneTransition Transition => _transitions?.Current;

        public bool IsSwitching => _transitions != null && _transitions.IsRunning;

        public bool IsReady => Game != null && Controls != null && Texts != null && Hints != null && Consent != null && Discovery != null;

        // クラウドの保存先を持つゲームが差し込む口。null なら手元だけで保存し、同意しても何も送らない。
        public static Func<ICloudSaveBackend> CloudBackendSource { get; set; }

        public MinimalConsent Consent { get; private set; }

        public MinimalTelemetry Telemetry { get; private set; }

        public CloudSaveSync CloudSave { get; private set; }

        public MinimalColors Colors { get; private set; }

        public MinimalChallenges Challenges { get; private set; }

        public MinimalPlatform Platform { get; private set; }

        public LoadingHintPicker LoadingHints { get; private set; }

        // 今の暗転で出しているヒントの文のキー。暗転していなければ null。
        public string LoadingHintKey { get; private set; }

        public AutoPauser AutoPauser => _autoPauser;

        public AutoPauseCause? PauseCause { get; private set; }

        public bool IsPaused => _autoPauser != null && _autoPauser.IsOpen;

        public TimeOfDayController TimeOfDay => _timeOfDay;

        public Light Sun => _sun;

        public GameObject TouchControls => _touch;

        public CutscenePlayer Cutscene => _cutscene;

        public MessageWindow MessageWindow => _messageWindow;

        public StoryCutsceneDirector StoryDirector => _storyDirector;

        public CutsceneCatalog Cutscenes { get; private set; } = CutsceneCatalog.Empty;

        // 読めなければ null で、ストーリーを流さずに試合を始める。
        public StoryScript OpeningStory { get; private set; }

        public MinimalOpening Opening { get; private set; }

        // ストーリーを終えた後もカットが保持したカメラを戻すまでは、CutscenePlayer がカメラを持っているとみなす。
        public bool HoldsCamera =>
            (Opening != null && Opening.IsPlaying) || (_cutscene != null && (_cutscene.IsPlaying || _cutscene.IsHolding));

        // 同意を尋ねている間と一時停止の間は、遊びを進めない。
        public bool IsHeld => (Consent != null && Consent.IsAsking) || IsPaused;

        bool IPauseState.IsOpen => IsHeld;

        // 欄に入れた画面が ILoadingScreen でなければ、黙って暗転を飛ばさずに仮の暗転へ替えて知らせる。
        public ILoadingScreen LoadingScreen
        {
            get
            {
                if (_loadingScreen != null)
                {
                    if (_loadingScreen is ILoadingScreen screen)
                    {
                        return screen;
                    }

                    if (!_reportedScreen)
                    {
                        _reportedScreen = true;
                        Debug.LogError($"{LogTag} {_loadingScreen.GetType().Name} is not an {nameof(ILoadingScreen)}; using the stand-in fade", this);
                    }
                }

                if (_fade == null)
                {
                    _fade = GetComponent<LoadingCurtain>();
                    if (_fade == null)
                    {
                        _fade = gameObject.AddComponent<LoadingCurtain>();
                    }
                }

                return _fade;
            }
        }

        public void Wire(MinimalStage stage, Camera camera)
        {
            _stage = stage;
            _camera = camera;
        }

        public void Wire(MinimalStage stage, Camera camera, VolumeApplier volume)
        {
            Wire(stage, camera);
            _volume = volume;
        }

        public void Wire(MinimalStage stage, Camera camera, VolumeApplier volume, Light sun, AutoPauser autoPauser, TimeOfDayController timeOfDay)
        {
            Wire(stage, camera, volume);
            _sun = sun;
            _autoPauser = autoPauser;
            _timeOfDay = timeOfDay;
        }

        public void Wire(
            MinimalStage stage, Camera camera, VolumeApplier volume, Light sun, AutoPauser autoPauser, TimeOfDayController timeOfDay, CutscenePlayer cutscene)
        {
            Wire(stage, camera, volume, sun, autoPauser, timeOfDay);
            _cutscene = cutscene;
        }

        public void Wire(
            MinimalStage stage,
            Camera camera,
            VolumeApplier volume,
            Light sun,
            AutoPauser autoPauser,
            TimeOfDayController timeOfDay,
            CutscenePlayer cutscene,
            CameraRig cameraRig,
            ScreenEffects screenEffects)
        {
            Wire(stage, camera, volume, sun, autoPauser, timeOfDay, cutscene);
            _cameraRig = cameraRig;
            _screenEffects = screenEffects;
        }

        public void Wire(
            MinimalStage stage,
            Camera camera,
            VolumeApplier volume,
            Light sun,
            AutoPauser autoPauser,
            TimeOfDayController timeOfDay,
            CutscenePlayer cutscene,
            CameraRig cameraRig,
            ScreenEffects screenEffects,
            MessageWindow messageWindow,
            StoryCutsceneDirector storyDirector)
        {
            Wire(stage, camera, volume, sun, autoPauser, timeOfDay, cutscene, cameraRig, screenEffects);
            _messageWindow = messageWindow;
            _storyDirector = storyDirector;
        }

        // やり直すたびにカットを見せないよう、カットは起動して最初の試合の前にだけ流し、ここではすぐ始める。
        public void NewGame()
        {
            CreateGame();
            Game.Start();
        }

        private void CreateGame()
        {
            if (Game != null)
            {
                Game.Ended -= OnEnded;
                Game.TargetHit -= OnTargetHit;
                Game.TargetSpared -= OnTargetSpared;
                Game.TargetBroken -= OnTargetBroken;
                Game.PlayerFell -= OnPlayerFell;
                Game.CraftFinished -= OnCraftFinished;
            }

            Game = new MinimalGame(Spec, Factions, Content);
            Game.Ended += OnEnded;
            Game.TargetHit += OnTargetHit;
            Game.TargetSpared += OnTargetSpared;
            Game.TargetBroken += OnTargetBroken;
            Game.PlayerFell += OnPlayerFell;
            Game.CraftFinished += OnCraftFinished;
            _stage.Place(Spec);
            _cameraWork?.Watch(Game);
        }

        // 同じシーンのやり直しは、読み込まずにゲームを作り直す。エディターでは Build Settings に無いシーンを SceneManager で読めず、
        // サンプルのシーンはどこに取り込まれるかで置き場所が変わるため。
        public bool Restart()
        {
            if (!IsReady || IsSwitching || IsHeld)
            {
                return false;
            }

            _restartedDuringSwitch = false;
            LoadingHintKey = LoadingHints.Next(MinimalLoading.TagsFor(Game.Outcome), _hintRandom)?.TextKey;
            var transition = _transitions.Begin(TransitionSpec, Spec.RestartSceneId, LoadingScreen);
            if (!transition.IsOver)
            {
                Debug.Log(SceneTransitionLog.Started(transition), this);
            }
            else
            {
                LoadingHintKey = null;
            }

            ShowLoadingHint();
            return true;
        }

        public VolumeSettings ToggleMute()
        {
            if (_volumeStore == null || _volume == null)
            {
                throw new InvalidOperationException("the volume is not set up yet");
            }

            var next = Volume.WithMuted(VolumeChannel.Master, !Volume.IsMuted(VolumeChannel.Master));
            _volumeStore.Save(next);
            _volume.Apply(next);
            Volume = next;
            Debug.Log($"{LogTag} master muted={next.IsMuted(VolumeChannel.Master)}; saved to '{_volumeStore.Key}'", this);
            return next;
        }

        public ColorVisionMode SelectNextColorVision()
        {
            if (Colors == null)
            {
                throw new InvalidOperationException("the colors are not set up yet");
            }

            var mode = Colors.SelectNext();
            Debug.Log($"{LogTag} color vision is now {mode}; saved to '{Colors.Store.Key}'", this);
            return mode;
        }

        // プレイヤーの「再開」から呼ぶ。自動では閉じない (AutoPause の決まり)。
        public bool Resume()
        {
            if (_autoPauser == null || !_autoPauser.Close())
            {
                return false;
            }

            PauseCause = null;
            return true;
        }

        public bool AnswerConsent(bool accept)
        {
            if (Consent == null)
            {
                return false;
            }

            try
            {
                return Consent.Answer(accept);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // 保存できない答えは手元でも変えない (ConsentStore の決まり) ので、もう一度尋ねる。
                Debug.LogError($"{LogTag} the consent could not be saved: {e.Message}; asking again", this);
                return false;
            }
        }

        public static MinimalSpec ReadSpec(string text, string sourceName)
        {
            return MinimalData.Read(text, sourceName, MinimalResources.TuningPath, MinimalSpecJson.Parse, MinimalSpec.Default);
        }

        // 調整値と陣営の表が食い違うと勝てない並びになることがあるので、そのときは両方を既定に戻して遊べるようにする。
        public static bool TryCheck(MinimalSpec spec, FactionTable factions, out bool[] friendly, out string problem)
        {
            try
            {
                var hostile = MinimalGame.HostileFlags(spec, factions);
                friendly = new bool[hostile.Length];
                for (var i = 0; i < hostile.Length; i++)
                {
                    friendly[i] = !hostile[i];
                }

                problem = null;
                return true;
            }
            catch (ArgumentException e)
            {
                friendly = null;
                problem = e.Message;
                return false;
            }
        }

        public static bool NamesScene(string scenePath, string sceneName, string sceneAssetPath)
        {
            if (string.IsNullOrWhiteSpace(scenePath))
            {
                return false;
            }

            var wanted = scenePath.Trim().Replace('\\', '/');
            if (string.Equals(wanted, sceneName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(wanted, sceneAssetPath, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            // SceneManager はパスを拡張子無しでも受けるので、同じ書き方を同じシーンとみなす。
            const string extension = ".unity";
            return !string.IsNullOrEmpty(sceneAssetPath)
                && sceneAssetPath.EndsWith(extension, StringComparison.OrdinalIgnoreCase)
                && string.Equals(wanted, sceneAssetPath.Substring(0, sceneAssetPath.Length - extension.Length), StringComparison.OrdinalIgnoreCase);
        }

        private void Awake()
        {
            Spec = ReadSpec(_tuning);
            Factions = MinimalData.ReadFactions(Text(_factions, MinimalResources.FactionsPath, out var factionsName), factionsName);
            if (!TryCheck(Spec, Factions, out _friendly, out var problem))
            {
                Debug.LogError($"{LogTag} the tuning and the factions do not fit: {problem}; using the built-in defaults for both");
                Spec = MinimalSpec.Default;
                Factions = MinimalFactions.Default;
                TryCheck(Spec, Factions, out _friendly, out _);
            }

            Content = MinimalData.CheckContent(Spec, Factions, new MinimalContent(
                MinimalData.ReadItems(Text(_items, MinimalResources.ItemsPath, out var itemsName), itemsName),
                MinimalData.ReadEquipment(Text(_equipment, MinimalResources.EquipmentPath, out var equipmentName), equipmentName),
                MinimalData.ReadRecipes(Text(_recipes, MinimalResources.RecipesPath, out var recipesName), recipesName)));

            HitStop = new HitStop(
                MinimalData.ReadHitStop(Text(_hitStop, MinimalResources.HitStopPath, out var hitStopName), hitStopName),
                _arbitration);
            TransitionSpec = MinimalData.ReadSceneTransition(Text(_sceneTransition, MinimalResources.SceneTransitionPath, out var transitionName), transitionName);
            _transitions = new SceneTransitionDriver(StartLoad);
            _transitions.Ended += OnTransitionEnded;
            Texts = new MinimalTexts();

            var input = MinimalData.Load(_inputActions, MinimalResources.InputActionsPath);
            if (input == null)
            {
                Debug.LogError($"{LogTag} no input actions at Resources/{MinimalResources.InputActionsPath}.json; the sample cannot be played");
                enabled = false;
                return;
            }

            try
            {
                Controls = MinimalControls.Load(input.text);
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException)
            {
                Debug.LogError($"{LogTag} the input actions '{input.name}' could not be used: {e.Message}");
                enabled = false;
                return;
            }

            _device = new LastUsedInputDevice(InputDeviceKind.KeyboardMouse);
            _device.Listen();
            Hints = new MinimalButtonHints(
                MinimalData.ReadButtonGlyphs(Text(_buttonGlyphs, MinimalResources.ButtonGlyphsPath, out var glyphsName), glyphsName),
                Controls,
                _device);

            EnsureVolume();
            _volumeStore = new VolumeSettingsStore(
                DefaultVolumeKey,
                MinimalData.ReadVolumeDefaults(Text(_volumeDefaults, MinimalResources.VolumePath, out var volumeName), volumeName));
            Volume = _volume.ApplySaved(_volumeStore);
            EnsureAudio();

            var folder = Path.Combine(Application.persistentDataPath, SaveFolderName);
            var local = new FileSaveStorage(folder);
            _local = local;

            // 同意の答えは同意を待つ同期に通さず手元へ置く。同意の前に同意の記録を送らないため。
            Consent = new MinimalConsent(
                MinimalData.ReadConsent(Text(_consentDocuments, MinimalResources.ConsentPath, out var consentName), consentName),
                local,
                null,
                message => Debug.LogWarning($"{LogTag} {message}"));
            Telemetry = new MinimalTelemetry(
                MinimalData.ReadTelemetry(Text(_telemetry, MinimalResources.TelemetryPath, out var telemetryName), telemetryName),
                folder,
                Consent);
            CloudSave = new CloudSaveSync(
                local,
                CloudBackendSource?.Invoke(),
                Syncs,
                StartupSlots,
                () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                () => Consent.CloudSaveAllowed);
            if (CloudSave.Backend == null)
            {
                Debug.Log(CloudSaveLog.Off("no cloud backend is set on " + nameof(MinimalBootstrap) + "." + nameof(CloudBackendSource)), this);
            }

            _records = new MinimalRecordStore(CloudSave, MinimalRecordStore.DefaultSlot, message => Debug.LogWarning($"{LogTag} {message}"));
            Record = _records.Load();
            Challenges = new MinimalChallenges(
                MinimalData.ReadChallenges(Text(_challenges, MinimalResources.ChallengesPath, out var challengesName), challengesName),
                ProgressionSpec.Default,
                CloudSave,
                message => Debug.LogWarning($"{LogTag} {message}"));
            Challenges.Load();
            CloudSave.SlotPulled += OnSlotPulled;

            Discovery = new MinimalDiscovery(
                MinimalData.ReadCodex(Text(_codex, MinimalResources.CodexPath, out var codexName), codexName),
                MinimalData.ReadMapReveal(Text(_mapReveal, MinimalResources.MapRevealPath, out var mapName), mapName),
                MinimalData.ReadFastTravel(Text(_fastTravel, MinimalResources.FastTravelPath, out var travelName), travelName),
                local,
                message => Debug.LogWarning($"{LogTag} {message}"));
            try
            {
                Discovery.Load();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // 読めなくても遊べるので、空から始めてログに残す。次に保存したときに書き直す。
                Debug.LogError($"{LogTag} the codex and the explored map could not be read: {e.Message}; starting from nothing", this);
            }

            Platform = MinimalPlatform.Offline(
                MinimalData.ReadOwnership(Text(_ownership, MinimalResources.OwnershipPath, out var ownershipName), ownershipName));
            Platform.CheckOwnership();
            Platform.Invites.Received += OnInviteReceived;

            LoadingHints = new LoadingHintPicker(
                MinimalData.ReadLoadingHints(Text(_loadingHints, MinimalResources.LoadingHintsPath, out var hintsName), hintsName));
            Colors = new MinimalColors(MinimalData.ReadPalettes(Text(_palettes, MinimalResources.PalettesPath, out var palettesName), palettesName));
            Colors.Changed += ApplyColors;
            _touchSpec = MinimalData.ReadTouchControls(Text(_touchControls, MinimalResources.TouchControlsPath, out var touchName), touchName);
            Cutscenes = MinimalData.ReadCutscenes(Text(_cutsceneJson, MinimalResources.CutscenePath, out var cutsceneName), cutsceneName);
            OpeningStory = MinimalData.ReadOpeningStory(Text(_openingStory, MinimalResources.OpeningStoryPath, out var storyName), storyName, Cutscenes);

            EnsureAutoPauser();
            EnsureTimeOfDay();
            EnsureStage();
            BuildTravelMarkers();
            EnsureCamera();
            EnsureCameraWork();
            ApplyColors();
            CreateGame();
            SetUpOpening();
            if (MinimalTouch.HasTouchscreen)
            {
                BuildTouch();
            }
        }

        public static bool Syncs(string slot)
        {
            return slot == MinimalRecordStore.DefaultSlot || slot == MinimalChallenges.ProfileSlot || slot == MinimalChallenges.ChallengesSlot;
        }

        public static IReadOnlyList<string> StartupSlots { get; } = new[]
        {
            MinimalRecordStore.DefaultSlot,
            MinimalChallenges.ProfileSlot,
            MinimalChallenges.ChallengesSlot,
        };

        private void OnEnable()
        {
            Controls?.Enable();
            if (!_listeningForDevices)
            {
                InputSystem.onDeviceChange += OnDeviceChange;
                _listeningForDevices = true;
            }
        }

        private void OnDisable()
        {
            if (_listeningForDevices)
            {
                InputSystem.onDeviceChange -= OnDeviceChange;
                _listeningForDevices = false;
            }

            Controls?.Disable();
            RestoreTime();
        }

        private void OnDestroy()
        {
            if (_transitions != null)
            {
                _transitions.Ended -= OnTransitionEnded;
            }

            // AudioListener.volume は Play を抜けても残るので、ミュートのままエディターの音まで消さないよう戻す。保存したミュートは次の起動で読み直す。
            if (_volume != null && !_volume.HasMixer)
            {
                AudioListener.volume = 1f;
            }

            if (_touch != null)
            {
                Destroy(_touch);
                _touch = null;
            }

            if (_travelMarkers != null)
            {
                Destroy(_travelMarkers.gameObject);
                _travelMarkers = null;
            }

            // 歩いて開いたマスは回の終わりまで書かないので、途中で Play を抜けても残す。
            SaveDiscovery();

            if (Colors != null)
            {
                Colors.Changed -= ApplyColors;
            }

            if (CloudSave != null)
            {
                CloudSave.SlotPulled -= OnSlotPulled;
            }

            if (Platform != null)
            {
                Platform.Invites.Received -= OnInviteReceived;
            }

            if (_autoPauser != null)
            {
                _autoPauser.Opened -= OnPauseOpened;
            }

            Opening?.Dispose();
            Opening = null;
            _cameraWork?.Dispose();
            _cameraWork = null;
            if (ReferenceEquals(TimeScaleArbiter.Pause, this))
            {
                TimeScaleArbiter.Pause = null;
            }

            if (_skipReference != null)
            {
                if (_storyDirector != null && _storyDirector.SkipEventAction == _skipReference)
                {
                    _storyDirector.SkipEventAction = null;
                }

                Destroy(_skipReference);
                _skipReference = null;
            }

            // 終わるときは同意がある間に書いた分を送り切ってから閉じる (TelemetryRecorder の決まり)。
            Telemetry?.Dispose();
            Telemetry = null;
            Hints?.Dispose();
            Hints = null;
            _device?.Dispose();
            _device = null;
            Controls?.Dispose();
            Controls = null;
        }

        private void Update()
        {
            if (!IsReady)
            {
                return;
            }

            // ヒットストップで遅くした時間で数えると、遅くするほど長引くので、実時間で進める。
            StepTime(Time.unscaledDeltaTime);
            CloudSave.Tick(Time.realtimeSinceStartupAsDouble);
            Telemetry.Tick(Time.unscaledDeltaTime);

            // 一時停止は時間の速さを 0 にして時刻も止めるが、同意を尋ねる間は速さを変えないので、時刻はここで止める。
            if (_timeOfDay != null)
            {
                _timeOfDay.Paused = Consent.IsAsking || _timeOfDay.Spec.Paused;
            }

            if (IsSwitching)
            {
                _transitions.Step(Time.unscaledDeltaTime);
                ShowLoadingHint();
                return;
            }

            if (Controls.IsRebinding)
            {
                return;
            }

            // 言語・音・色覚は、同意を尋ねている間も一時停止の間も変えられるようにする。尋ねる文を読める言語や色で答えられるようにするため。
            if (Controls.Language.WasPressedThisFrame())
            {
                var language = Texts.SelectNext();
                Debug.Log($"{LogTag} language is now {GameLanguages.Code(language)}; saved to '{Texts.Store.Key}'");

                // 窓は見せている台詞の文を覚えているので、引き直させて今の台詞も新しい言語で出す。
                if (_messageWindow != null && _storyText != null)
                {
                    _messageWindow.Use(_storyText);
                }
            }

            if (Controls.Mute.WasPressedThisFrame())
            {
                ToggleMute();
            }

            if (Controls.ColorVision.WasPressedThisFrame())
            {
                SelectNextColorVision();
            }

            if (Consent.IsAsking)
            {
                if (Controls.Accept.WasPressedThisFrame())
                {
                    AnswerConsent(true);
                }
                else if (Controls.Decline.WasPressedThisFrame())
                {
                    AnswerConsent(false);
                }

                return;
            }

            if (IsPaused)
            {
                if (Controls.Resume.WasPressedThisFrame())
                {
                    Resume();
                }

                return;
            }

            // 同意を尋ねる文の後ろでストーリーが進まないよう、答え終わってから流し始める。
            if (Opening != null && Opening.IsWaiting)
            {
                Opening.Begin();
            }

            // CameraRig と CutscenePlayer のどちらの LateUpdate が先に走っても、カメラの命令とストーリーの間は CameraRig に書かせない。
            _cameraWork?.Hold(HoldsCamera);

            // イベントスキップの入力は StoryCutsceneDirector が自分で読むので、ここでは台詞の入力を渡し、遊びの入力を止める。
            if (Opening != null && Opening.IsPlaying)
            {
                Opening.Handle(ReadStoryInput());

                // 最後の台詞を送った押下で跳ばないよう、ストーリーを終えたフレームも遊びの入力を読まない。
                if (Opening.LocksInput || Opening.IsDone)
                {
                    return;
                }
            }

            if (Controls.Rebind.WasPressedThisFrame())
            {
                Controls.StartRebind();
                return;
            }

            if (Controls.ResetBindings.WasPressedThisFrame())
            {
                Controls.RestoreDefaultBindings();
                Debug.Log($"{LogTag} bindings are back to the defaults");
            }

            if (Game.State == GameModeState.Ended && Controls.Restart.WasPressedThisFrame())
            {
                Restart();
                return;
            }

            if (Game.State == GameModeState.Playing)
            {
                ReadGearInput();
            }
            else if (Controls.Travel.WasPressedThisFrame())
            {
                // ラウンドが終わったあとの移動も TravelTo に断らせ、理由を知らせるため。
                Travel();
            }

            var step = Mathf.Min(Time.deltaTime, MaxStepSeconds);
            Game.Step(Controls.Read(), step);
            _cameraWork?.Step(step);
            if (Game.State == GameModeState.Playing)
            {
                Explore();
            }

            _stage.PlacePlayer(Game.PlayerPosition, Game.Facing);
            Platform.Show(Game);
        }

        public EquipmentResult CycleEquipment()
        {
            RequireGame();
            var slots = Game.Equipment.Spec.Slots;
            var before = slots.Count > 0 ? Game.Equipment.ItemIn(slots[0].Id) : null;
            var result = Game.CycleEquipment(out var slotId);
            var after = slotId != null ? Game.Equipment.ItemIn(slotId) : null;
            Debug.Log(MinimalLog.Equipment(slotId, result, Game.Equipment), this);
            var shown = after ?? before;
            Noticed?.Invoke(
                MinimalTextKeys.EquipNoticeKey(result, after != null),
                result == EquipmentResult.Done && shown != null ? ItemNameKey(shown) : null);
            return result;
        }

        public CraftResult Craft()
        {
            RequireGame();
            var result = Game.CraftFirstReady(out var recipe);
            ReportCraft(recipe, result);
            return result;
        }

        public FastTravelPoint SelectNextDestination()
        {
            RequireGame();
            var point = Discovery.SelectNextDestination();
            Debug.Log(MinimalLog.Selected(point), this);
            return point;
        }

        public FastTravelRefusal Travel()
        {
            RequireGame();
            var refusal = Discovery.TravelTo(Game, out var destination, out var blockerId);
            if (refusal != FastTravelRefusal.None)
            {
                Debug.Log(MinimalLog.TravelRefused(refusal, Discovery.Destination?.Id, blockerId), this);
                Noticed?.Invoke(MinimalTextKeys.TravelNoticeKey(refusal), null);
                return refusal;
            }

            Debug.Log(MinimalLog.Traveled(destination), this);
            _stage.PlacePlayer(Game.PlayerPosition, Game.Facing);
            _cameraWork?.Snap();
            Noticed?.Invoke(MinimalTextKeys.TravelNoticeKey(refusal), destination.NameKey);
            Explore();
            SaveDiscovery();
            return refusal;
        }

        private void ReadGearInput()
        {
            if (Controls.Equip.WasPressedThisFrame())
            {
                CycleEquipment();
            }

            if (Controls.Craft.WasPressedThisFrame())
            {
                Craft();
            }

            if (Controls.Destination.WasPressedThisFrame())
            {
                SelectNextDestination();
            }

            if (Controls.Travel.WasPressedThisFrame())
            {
                Travel();
            }
        }

        private void RequireGame()
        {
            if (Game == null || Discovery == null)
            {
                throw new InvalidOperationException("the game is not set up yet");
            }
        }

        private void Explore()
        {
            var revealed = Discovery.Walk(Game.PlayerPosition, _found);
            if (revealed > 0)
            {
                Debug.Log(MinimalLog.Explore(revealed, Discovery.Map), this);
            }

            if (_found.Count == 0)
            {
                return;
            }

            foreach (var point in _found)
            {
                Debug.Log(MinimalLog.Discovered(point), this);
                Noticed?.Invoke(MinimalTextKeys.NoticeTravelFound, point.NameKey);
            }

            if (_travelMarkers != null)
            {
                _travelMarkers.Show(Discovery.Travel);
            }

            SaveDiscovery();
        }

        private void ReportCraft(Recipe recipe, CraftResult result)
        {
            Debug.Log(MinimalLog.Craft(recipe?.Id, result, Game.Inventory), this);
            Noticed?.Invoke(MinimalTextKeys.CraftNoticeKey(result), recipe != null ? RecipeNameKey(recipe) : null);
        }

        private void ReportCodex(IReadOnlyList<CodexDiscovery> raised)
        {
            if (raised.Count == 0)
            {
                return;
            }

            foreach (var discovery in raised)
            {
                Debug.Log(MinimalLog.Codex(discovery, Discovery.CodexCompleted, Discovery.CodexTotal), this);
                if (discovery.Completed)
                {
                    Noticed?.Invoke(MinimalTextKeys.NoticeCodexComplete, discovery.Entry.DisplayNameKey);
                }
                else if (discovery.IsFirst)
                {
                    Noticed?.Invoke(MinimalTextKeys.NoticeCodexNew, discovery.Entry.DisplayNameKey);
                }
            }

            SaveDiscovery();
        }

        private void SaveDiscovery()
        {
            if (Discovery == null)
            {
                return;
            }

            try
            {
                Discovery.Save();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // 保存できなくても遊びは続けられるので、止めずにログに残す。次に保存したときに書き直す。
                Debug.LogError($"{LogTag} the codex and the explored map could not be saved: {e.Message}", this);
            }
        }

        private string ItemNameKey(string itemId)
        {
            return Game.Inventory.Catalog.TryFind(itemId, out var item) ? item.NameKey : string.Empty;
        }

        private string RecipeNameKey(Recipe recipe)
        {
            return recipe.NameKey.Length > 0 ? recipe.NameKey : ItemNameKey(recipe.OutputItemId);
        }

        private void BuildTravelMarkers()
        {
            if (_travelMarkers != null)
            {
                return;
            }

            _travelMarkers = MinimalTravelMarkers.Create(Discovery.Travel.Spec, _look);
            _travelMarkers.Show(Discovery.Travel);
        }

        private static MinimalSpec ReadSpec(AssetOverride<TextAsset> tuning)
        {
            var text = Text(tuning, MinimalResources.TuningPath, out var name);
            return ReadSpec(text, name);
        }

        private static string Text(AssetOverride<TextAsset> fromScene, string resourcePath, out string sourceName)
        {
            var asset = MinimalData.Load(fromScene, resourcePath);
            sourceName = asset != null ? asset.name : resourcePath;
            return asset != null ? asset.text : null;
        }

        private void StepTime(float realDeltaSeconds)
        {
            _expired.Clear();
            // 止めている間に調停が時間の速さを書き戻すと、一時停止の 0 を上書きしてしまうので、止めている間は調停も止める。
            if (_arbitration.Step(
                Mathf.Max(0f, realDeltaSeconds), IsHeld, Time.timeScale, Time.fixedDeltaTime, _expired, out var timeScale, out var fixedDeltaTime))
            {
                Time.timeScale = timeScale;
                Time.fixedDeltaTime = fixedDeltaTime;
            }
        }

        // 止めている途中で Play を抜けたりこの物を消したりしても、遅い時間を残さない。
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

        private void EnsureStage()
        {
            if (_stage != null && _stage.Fits(Spec, _friendly))
            {
                return;
            }

            // 調整値の的の数や陣営がシーンを組んだときと違えば、組み直さなくても遊べるよう Play の間だけ作り直す。
            if (_stage != null)
            {
                Debug.LogWarning($"{LogTag} the stage in the scene does not match the tuning; rebuilding it for this play (rerun the scene builder to keep it)");
                Destroy(_stage.gameObject);
            }

            _stage = MinimalStage.Create(Spec, _look, _friendly);
        }

        private void EnsureAutoPauser()
        {
            if (_autoPauser == null)
            {
                _autoPauser = GetComponent<AutoPauser>();
                if (_autoPauser == null)
                {
                    _autoPauser = gameObject.AddComponent<AutoPauser>();
                }
            }

            _autoPauser.Use(MinimalData.ReadAutoPause(Text(_autoPauseTuning, MinimalResources.AutoPausePath, out var sourceName), sourceName));
            _autoPauser.Opened -= OnPauseOpened;
            _autoPauser.Opened += OnPauseOpened;
        }

        // 部品に JSON を入れてあればそれを使い、無ければサンプルの JSON を読む。キットの既定 (Resources/Tuning/time-of-day) はサンプルに無いため。
        private void EnsureTimeOfDay()
        {
            if (_timeOfDay == null)
            {
                _timeOfDay = GetComponent<TimeOfDayController>();
                if (_timeOfDay == null)
                {
                    _timeOfDay = gameObject.AddComponent<TimeOfDayController>();
                }
            }

            if (_timeOfDay.TimeOfDayTuning == null)
            {
                _timeOfDay.ApplySpec(MinimalData.ReadTimeOfDay(Text(_timeOfDayTuning, MinimalResources.TimeOfDayPath, out var sourceName), sourceName));
            }

            if (_timeOfDay.TargetLight == null)
            {
                _timeOfDay.TargetLight = _sun != null ? _sun : RenderSettings.sun;
            }

            if (_timeOfDay.TargetLight == null)
            {
                Debug.LogWarning($"{LogTag} no light to drive with the time of day; set the sun on the bootstrap or rerun the scene builder", this);
            }
        }

        private void ApplyColors()
        {
            if (_stage == null || Colors == null)
            {
                return;
            }

            _stage.TintTargets(Colors.Friendly, Colors.Enemy);
        }

        private void BuildTouch()
        {
            if (_touch != null || Controls == null || _touchSpec == null)
            {
                return;
            }

            // この物の子にしないのは、消えるときに入力の定義 (Controls) より後まで画面の操作を残さず、先に消すため。
            _touch = MinimalTouch.Build(null, _touchSpec, Controls.Actions);
            Debug.Log($"{LogTag} a touchscreen is present; built {_touchSpec.Sticks.Count} stick(s) and {_touchSpec.Buttons.Count} button(s)", this);
        }

        // Device Simulator のように Play の途中でタッチの画面が足されても、その場で画面の操作を出す。
        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device is Touchscreen && change == InputDeviceChange.Added)
            {
                BuildTouch();
            }
        }

        private void ShowLoadingHint()
        {
            if (!(LoadingScreen is LoadingCurtain fade))
            {
                return;
            }

            // 言語を切り替えても同じヒントを新しい言語で出せるよう、キーを持ち、文は毎回引く。
            fade.Hint = LoadingHintKey != null && Texts != null
                ? Texts.Table.Format(MinimalTextKeys.LoadingHint, Texts.Table.Get(LoadingHintKey))
                : null;
        }

        private void OnPauseOpened(AutoPauseCause cause)
        {
            PauseCause = cause;
        }

        // クラウドの方が新しくて手元を書き換えたときは、読み込み済みの記録を読み直す。読み直さないと、次の保存で古い中身に戻してしまう。
        private void OnSlotPulled(string slot)
        {
            if (slot == MinimalRecordStore.DefaultSlot)
            {
                Record = _records.Load();
            }
            else if (slot == MinimalChallenges.ProfileSlot || slot == MinimalChallenges.ChallengesSlot)
            {
                Challenges.Load();
            }
        }

        private void OnInviteReceived(PlatformInvite invite)
        {
            Debug.Log($"{LogTag} received an invite ({invite.Id}); the offline platform cannot join sessions", this);
        }

        private void SaveChallenges(ChallengeUpdate update)
        {
            foreach (var completed in update.Completed)
            {
                Debug.Log($"{LogTag} challenge '{completed.Id}' completed; +{update.Award.Xp} xp", this);
            }

            try
            {
                Challenges.Save();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // 保存できなくても遊びは続けられるので、止めずにログに残す。次に保存したときに書き直す。
                Debug.LogError($"{LogTag} the challenges could not be saved: {e.Message}", this);
            }
        }

        // サンプルのカットとストーリーは時間を止めない (JSON の timeScaleReason が空)。試合を始める前に流すので、止める動きがまだ無いため。
        private void SetUpOpening()
        {
            TimeScaleArbiter.Pause = this;
            if (OpeningStory != null && _cutscene == null)
            {
                Debug.LogWarning($"{LogTag} no {nameof(CutscenePlayer)} is set on the bootstrap; starting the round without the opening story (rerun the scene builder)", this);
            }

            EnsureStory();
            StoryScriptRunner runner = null;
            if (OpeningStory != null)
            {
                try
                {
                    runner = MinimalOpening.CreateRunner(OpeningStory, Cutscenes);
                }
                catch (ArgumentException e)
                {
                    Debug.LogError($"{LogTag} the opening story '{OpeningStory.Id}' cannot run: {e.Message}; starting the round without it", this);
                }
            }

            if (_cutscene != null && _cutscene.TargetCamera == null)
            {
                _cutscene.TargetCamera = _camera;
            }

            Opening = new MinimalOpening(runner, _storyDirector, _messageWindow, _cutscene, Cutscenes, _local, OnOpeningEnded);
        }

        // 部品の JSON の欄が空ならサンプルの JSON を入れる。キットの既定 (Resources/Tuning/story-cutscene) はサンプルに無いため。
        private void EnsureStory()
        {
            if (_messageWindow == null)
            {
                _messageWindow = GetComponent<MessageWindow>();
                if (_messageWindow == null)
                {
                    _messageWindow = gameObject.AddComponent<MessageWindow>();
                }
            }

            _storyText = new TextLookup(() => Texts.Table);
            _messageWindow.Use(_storyText);

            if (_storyDirector == null)
            {
                _storyDirector = GetComponent<StoryCutsceneDirector>();
                if (_storyDirector == null)
                {
                    _storyDirector = gameObject.AddComponent<StoryCutsceneDirector>();
                }
            }

            if (!_storyDirector.Tuning.IsSet)
            {
                _storyDirector.Use(MinimalData.ReadStoryCutscene(
                    Text(default, MinimalResources.StoryCutscenePath, out var storyCutsceneName), storyCutsceneName));
            }

            // 入力の定義は Play の始めに JSON から作るので、シーンに置けない参照をここで作って渡す。Bind で読み始めるので、その前に渡す。
            if (_storyDirector.SkipEventAction == null)
            {
                _skipReference = InputActionReference.Create(Controls.SkipEvent);
                _storyDirector.SkipEventAction = _skipReference;
            }
        }

        private MinimalStoryInput ReadStoryInput()
        {
            if (Controls.IsRebinding)
            {
                return MinimalStoryInput.None;
            }

            var y = Controls.Move.ReadValue<Vector2>().y;
            var step = MinimalOpening.SelectionStep(_choiceAxis, y);
            _choiceAxis = y;
            return new MinimalStoryInput(
                Controls.Advance.WasPressedThisFrame(),
                Controls.AutoAdvance.WasPressedThisFrame(),
                Controls.SkipRead.WasPressedThisFrame(),
                Controls.SkipAll.WasPressedThisFrame(),
                step);
        }

        private void OnOpeningEnded(bool completed)
        {
            _cameraWork?.Hold(false);

            // ストーリーの間に NewGame で始め直していれば、もう始まっているので二度は始めない。
            if (Game == null || Game.State != GameModeState.Waiting)
            {
                return;
            }

            Debug.Log(
                completed
                    ? $"{LogTag} the round starts after the opening story '{OpeningStory.Id}'"
                    : $"{LogTag} the round starts without the opening story",
                this);
            Game.Start();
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

        // 部品の欄に JSON を入れてあればそれを使い、無ければサンプルの JSON を入れる。キットの既定 (Resources/Tuning/camera-* と screen-effects) はサンプルに無いため。
        private void EnsureCameraWork()
        {
            if (_cameraRig == null)
            {
                _cameraRig = _camera.GetComponent<CameraRig>();
                if (_cameraRig == null)
                {
                    _cameraRig = _camera.gameObject.AddComponent<CameraRig>();
                }
            }

            if (_cameraRig.TargetCamera == null)
            {
                _cameraRig.TargetCamera = _camera;
            }

            if (_cameraRig.FollowTuning == null)
            {
                _cameraRig.FollowTuning = MinimalData.Load(_cameraFollow, MinimalResources.CameraFollowPath);
            }

            if (_cameraRig.FeelTuning == null)
            {
                _cameraRig.FeelTuning = MinimalData.Load(_cameraFeel, MinimalResources.CameraFeelPath);
            }

            if (_screenEffects == null)
            {
                _screenEffects = _camera.GetComponent<ScreenEffects>();
                if (_screenEffects == null)
                {
                    _screenEffects = _camera.gameObject.AddComponent<ScreenEffects>();
                }
            }

            if (_screenEffects.Tuning == null)
            {
                _screenEffects.Use(MinimalData.ReadScreenEffects(Text(_screenEffectsTuning, MinimalResources.ScreenEffectsPath, out var sourceName), sourceName));
            }

            _cameraWork = new MinimalCameraWork(_cameraRig, _screenEffects, Spec);
        }

        private void EnsureVolume()
        {
            if (_volume != null)
            {
                return;
            }

            _volume = GetComponent<VolumeApplier>();
            if (_volume == null)
            {
                _volume = gameObject.AddComponent<VolumeApplier>();
            }
        }

        private void EnsureAudio()
        {
            if (_audio == null)
            {
                _audio = GetComponent<AudioSource>();
                if (_audio == null)
                {
                    _audio = gameObject.AddComponent<AudioSource>();
                }
            }

            _audio.playOnAwake = false;
            _audio.spatialBlend = 0f;
        }

        private Func<float> StartLoad(string scenePath)
        {
            var scene = SceneManager.GetActiveScene();
            if (!NamesScene(scenePath, scene.name, scene.path))
            {
                // 別のシーンへ移るとこの物ごと消え、暗転が途中で止まるので、ここでは読み込まずに断る。別のシーンへは SceneTransitionRunner で移る。
                Debug.LogError(
                    $"{LogTag} '{scenePath}' is not the active scene '{scene.path}'; the sample only restarts its own scene (use SceneTransitionRunner to switch scenes)",
                    this);
                return null;
            }

            NewGame();
            _restartedDuringSwitch = true;
            return () => 1f;
        }

        private void OnTransitionEnded(SceneTransition transition)
        {
            LoadingHintKey = null;
            ShowLoadingHint();
            if (transition.Stage != SceneTransitionStage.Failed)
            {
                Debug.Log(SceneTransitionLog.Finished(transition), this);
                return;
            }

            Debug.LogError(SceneTransitionLog.Failed(transition), this);

            // 切り替えのデータの誤りでやり直せなくならないよう、暗転を通さずにその場で始め直す。
            if (!_restartedDuringSwitch)
            {
                NewGame();
            }
        }

        private void RequestHitStop(string strengthId)
        {
            var result = HitStop.Hit(strengthId, HitStopRule, false);
            if (result.Outcome == HitStopOutcome.UnknownStrength && _reportedStrengths.Add(strengthId))
            {
                Debug.LogWarning($"{HitStop.Format(result)}; add it to the strengths of the hit stop data", this);
            }
        }

        private void PlayHit()
        {
            if (_audio == null)
            {
                return;
            }

            var clip = _look.HitSound.Resolve(MinimalSounds.Hit);
            if (clip != null)
            {
                _audio.PlayOneShot(clip);
            }
        }

        private void OnTargetHit(MinimalTarget target)
        {
            PlayHit();
            RequestHitStop(Spec.HitStopStrengthId);
            ReportCodex(Discovery.SeeTarget(target));
        }

        // 図鑑の知らせを的の知らせの後に出し、初めて載ったときは図鑑の方を見せる。
        private void OnTargetSpared(MinimalTarget target)
        {
            TargetSpared?.Invoke(target);
            ReportCodex(Discovery.SeeTarget(target));
        }

        private void OnCraftFinished(Recipe recipe, CraftResult result)
        {
            ReportCraft(recipe, result);
        }

        private void OnTargetBroken(MinimalTarget target)
        {
            _stage.ShowTarget(target.Index, false);

            // 壊したときは強い方を求め、HitStop が長い方を残すので、当てたときの短い止めを伸ばす。
            RequestHitStop(Spec.BreakHitStopStrengthId);
            SaveChallenges(Challenges.RecordBreak(DateTime.UtcNow));
            TargetBroken?.Invoke(target);
            ReportCodex(Discovery.BreakTarget(target));
        }

        private void OnPlayerFell()
        {
            PlayerFell?.Invoke();
        }

        private void OnEnded(MinimalOutcome outcome)
        {
            Record = Record.WithPlay(outcome, Game.ElapsedSeconds, Game.CollectedTrophies);
            SaveDiscovery();
            try
            {
                _records.Save(Record);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // 保存できなくても遊びは続けられるので、止めずにログに残す。
                Debug.LogError($"{LogTag} the record could not be saved to slot '{_records.Slot}': {e.Message}");
            }

            Debug.Log($"{LogTag} {outcome} in {Game.ElapsedSeconds:0.00}s; plays {Record.Plays}, wins {Record.Wins}");
            SaveChallenges(Challenges.RecordRound(outcome, DateTime.UtcNow));

            // 場面の名前は要約の見出しとして書くだけで、中身を引くのには使わない。
            Telemetry.RecordRound(Game.ElapsedSeconds, SceneManager.GetActiveScene().name);
        }
    }
}
