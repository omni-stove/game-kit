using System;
using System.Collections.Generic;
using System.IO;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameKit.Samples.Minimal
{
    public sealed class MinimalBootstrap : MonoBehaviour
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

        [SerializeField]
        private MinimalLook _look = new MinimalLook();

        [SerializeField]
        private MinimalStage _stage;

        [SerializeField]
        private Camera _camera;

        [SerializeField, Tooltip("音量をかけるコンポーネント。空ならこの物に足す")]
        private VolumeApplier _volume;

        [SerializeField, Tooltip("ILoadingScreen を持つコンポーネント。空ならコードで仮の暗転 (MinimalFade) を作る")]
        private MonoBehaviour _loadingScreen;

        [SerializeField, Tooltip("当てたときの音を鳴らす AudioSource。空ならこの物に足す")]
        private AudioSource _audio;

        private readonly TimeScaleArbitration _arbitration = new TimeScaleArbitration();
        private readonly List<TimeScaleRequest> _expired = new List<TimeScaleRequest>();
        private readonly HashSet<string> _reportedStrengths = new HashSet<string>(StringComparer.Ordinal);
        private MinimalRecordStore _records;
        private VolumeSettingsStore _volumeStore;
        private LastUsedInputDevice _device;
        private SceneTransitionDriver _transitions;
        private MinimalFade _fade;
        private bool[] _friendly;
        private bool _restartedDuringSwitch;
        private bool _reportedScreen;

        public event Action<MinimalTarget> TargetBroken;

        public event Action<MinimalTarget> TargetSpared;

        public event Action PlayerFell;

        public MinimalSpec Spec { get; private set; }

        public FactionTable Factions { get; private set; }

        public HitStop HitStop { get; private set; }

        public SceneTransitionSpec TransitionSpec { get; private set; }

        public MinimalGame Game { get; private set; }

        public MinimalTexts Texts { get; private set; }

        public MinimalControls Controls { get; private set; }

        public MinimalButtonHints Hints { get; private set; }

        public VolumeSettings Volume { get; private set; }

        public VolumeSettingsStore VolumeStore => _volumeStore;

        public MinimalRecord Record { get; private set; } = MinimalRecord.Empty;

        public MinimalStage Stage => _stage;

        public Camera Camera => _camera;

        public VolumeApplier VolumeApplier => _volume;

        public TimeScaleArbitration TimeScale => _arbitration;

        public SceneTransition Transition => _transitions?.Current;

        public bool IsSwitching => _transitions != null && _transitions.IsRunning;

        public bool IsReady => Game != null && Controls != null && Texts != null && Hints != null;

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
                    _fade = GetComponent<MinimalFade>();
                    if (_fade == null)
                    {
                        _fade = gameObject.AddComponent<MinimalFade>();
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

        public void NewGame()
        {
            if (Game != null)
            {
                Game.Ended -= OnEnded;
                Game.TargetHit -= OnTargetHit;
                Game.TargetSpared -= OnTargetSpared;
                Game.TargetBroken -= OnTargetBroken;
                Game.PlayerFell -= OnPlayerFell;
            }

            Game = new MinimalGame(Spec, Factions);
            Game.Ended += OnEnded;
            Game.TargetHit += OnTargetHit;
            Game.TargetSpared += OnTargetSpared;
            Game.TargetBroken += OnTargetBroken;
            Game.PlayerFell += OnPlayerFell;
            _stage.Place(Spec);
            Game.Start();
        }

        // 同じシーンのやり直しは、読み込まずにゲームを作り直す。エディターでは Build Settings に無いシーンを SceneManager で読めず、
        // サンプルのシーンはどこに取り込まれるかで置き場所が変わるため。
        public bool Restart()
        {
            if (!IsReady || IsSwitching)
            {
                return false;
            }

            _restartedDuringSwitch = false;
            var transition = _transitions.Begin(TransitionSpec, Spec.RestartSceneId, LoadingScreen);
            if (!transition.IsOver)
            {
                Debug.Log(SceneTransitionLog.Started(transition), this);
            }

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

            _records = new MinimalRecordStore(
                new FileSaveStorage(Path.Combine(Application.persistentDataPath, SaveFolderName)),
                MinimalRecordStore.DefaultSlot,
                message => Debug.LogWarning($"{LogTag} {message}"));
            Record = _records.Load();

            EnsureStage();
            EnsureCamera();
            NewGame();
        }

        private void OnEnable()
        {
            Controls?.Enable();
        }

        private void OnDisable()
        {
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
            if (IsSwitching)
            {
                _transitions.Step(Time.unscaledDeltaTime);
                return;
            }

            if (Controls.IsRebinding)
            {
                return;
            }

            if (Controls.Language.WasPressedThisFrame())
            {
                var language = Texts.SelectNext();
                Debug.Log($"{LogTag} language is now {GameLanguages.Code(language)}; saved to '{Texts.Store.Key}'");
            }

            if (Controls.Mute.WasPressedThisFrame())
            {
                ToggleMute();
            }

            if (Controls.Rebind.WasPressedThisFrame())
            {
                Controls.StartRebind();
                return;
            }

            if (Controls.ResetBindings.WasPressedThisFrame())
            {
                Controls.ResetBindings();
                Debug.Log($"{LogTag} bindings are back to the defaults");
            }

            if (Game.State == GameModeState.Ended && Controls.Restart.WasPressedThisFrame())
            {
                Restart();
                return;
            }

            Game.Step(Controls.Read(), Mathf.Min(Time.deltaTime, MaxStepSeconds));
            _stage.PlacePlayer(Game.PlayerPosition, Game.Facing);
        }

        private void LateUpdate()
        {
            if (!IsReady || _camera == null)
            {
                return;
            }

            var player = MinimalStage.ToUnity(Game.PlayerPosition);
            var focus = player + (Vector3.up * (Spec.PlayerHeight * 0.5f));
            _camera.transform.position = player + MinimalStage.ToUnity(Spec.CameraOffset);
            _camera.transform.LookAt(focus, Vector3.up);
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
            if (_arbitration.Step(
                Mathf.Max(0f, realDeltaSeconds), false, Time.timeScale, Time.fixedDeltaTime, _expired, out var timeScale, out var fixedDeltaTime))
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
        }

        private void OnTargetSpared(MinimalTarget target)
        {
            TargetSpared?.Invoke(target);
        }

        private void OnTargetBroken(MinimalTarget target)
        {
            _stage.ShowTarget(target.Index, false);

            // 壊したときは強い方を求め、HitStop が長い方を残すので、当てたときの短い止めを伸ばす。
            RequestHitStop(Spec.BreakHitStopStrengthId);
            TargetBroken?.Invoke(target);
        }

        private void OnPlayerFell()
        {
            PlayerFell?.Invoke();
        }

        private void OnEnded(MinimalOutcome outcome)
        {
            Record = Record.WithPlay(outcome, Game.ElapsedSeconds, Game.TrophyCount);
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
        }
    }
}
