using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    // キットの Bootstrap が毎回つないでいた手触り・音・ポーズ・タッチ操作を、まとめて用意してつなぐ。Bootstrap と同じ GameObject に付ける。
    // 置いてある部品はそのまま使い、無い部品だけをこの GameObject に足す。置いてある部品の欄は作り手が決めたものなので、差し替えの JSON とカタログは足した部品にだけ入れる。
    // Bootstrap が Awake で Prepare を呼べるよう、欄から用意するのは Start まで待つ。
    [DisallowMultipleComponent]
    [AddComponentMenu("GameKit/Kit Host")]
    public sealed class KitHost : MonoBehaviour
    {
        public const string LogTag = "[KitHost]";

        public const string TouchControlsObjectName = "Touch Controls";

        public const string SceneTransitionObjectName = "SceneTransitionRunner";

        public const string RumbleStopNewGame = "newGame";

        [SerializeField, Tooltip("設定の保存先のキーの頭 (キットの名前など)。空ならゲームが Prepare で渡すまで何も用意しない")]
        private string _keyPrefix;

        [SerializeField, Tooltip("設定の画面で割り当てを替える Input Actions。空ならプロジェクト全体の Input Actions (InputSystem.actions)")]
        private InputActionAsset _actions;

        [SerializeField, Tooltip("設定の画面で割り当てを替え、ポーズの間に止めるアクションマップの名前")]
        private string _mapName = PlayerBindingsOptions.DefaultMapName;

        [SerializeField, Tooltip("設定の画面を開け閉めするアクション。空ならマップの " + KitHostOptions.DefaultPauseActionName + " を引く")]
        private InputActionReference _pause;

        [SerializeField, Tooltip("用意してつなぐ部品。外した部品は作らず、置いてあってもつながない")]
        private KitHostParts _parts = KitHostParts.All;

        [SerializeField, Tooltip("足した FeedbackPlayer に入れる出来事の JSON。空なら FeedbackPlayer が Resources から読む")]
        private AssetOverride<TextAsset> _feedback;

        [SerializeField, Tooltip("足した SoundPlayer に入れる効果音の JSON。空なら SoundPlayer が Resources から読む")]
        private AssetOverride<TextAsset> _sounds;

        [SerializeField, Tooltip("足した SoundPlayer に入れる効果音のカタログ。空なら SoundPlayer が Resources から読む")]
        private SoundCatalog _soundCatalog;

        [SerializeField, Tooltip("足した MusicPlayback に入れる曲のカタログ。空なら MusicPlayback が Resources から読む")]
        private MusicCatalog _musicCatalog;

        [SerializeField, Tooltip("タッチ操作の並べ方の JSON (キットのフォルダの touch-controls.json など)。空なら Resources/" + TouchControlsJson.ResourcePath + "、それも無ければ既定の並べ方")]
        private AssetOverride<TextAsset> _touchControls;

        [SerializeField, Tooltip("ボタンの絵柄の JSON。空なら Resources/" + ButtonGlyphJson.ResourcePath + " から読む")]
        private AssetOverride<TextAsset> _buttonGlyphs;

        [SerializeField, Tooltip("ボタンの絵柄の Id と絵の組。空なら Resources のカタログを使う")]
        private ButtonGlyphCatalog _glyphCatalog;

        [SerializeField, Tooltip("シーンの Id の表の JSON。空なら Resources/" + SceneTransitionJson.ResourcePath + " から読み、それも無ければシーンの切り替えを用意しない")]
        private AssetOverride<TextAsset> _sceneTransitions;

        private KitHostOptions _options;
        private InputActionAsset _resolvedActions;
        private InputAction _pauseAction;
        private SoundPlayer _soundPlayer;
        private FeedbackPlayer _feedbackPlayer;
        private ScreenEffects _screenEffects;
        private MusicPlayback _music;
        private MusicSpeechDucker _ducker;
        private SettingsMenuHost _pauseMenu;
        private AutoPauser _autoPauser;
        private SettingsMenuScreen _pauseScreen;
        private GameObject _touchRoot;
        private ButtonGlyphResolver _glyphs;
        private ButtonGlyphCatalog _resolvedGlyphCatalog;
        private bool _glyphCatalogResolved;
        private LastUsedInputDevice _lastDevice;
        private SceneTransitionRunner _sceneRunner;
        private CrashCapture _crashCapture;
        private bool _listeningSettings;
        private bool _released;
        private Func<bool> _hasTouchscreen = () => Touchscreen.current != null;
        private Func<string, TextAsset> _resourceReader;

        // 見やすさの設定を入れ直したときに知らせる。字幕の見た目はゲームが持つので、ここから大きさ・背景の濃さ・出すかどうかを読む。
        public event Action<ControlSettings> AccessibilityApplied;

        public event Action<InputDeviceKind> DeviceChanged;

        public bool IsPrepared => _options != null;

        public KitHostOptions Options => _options;

        public InputActionAsset Actions => _resolvedActions;

        public InputAction PauseAction => _pauseAction;

        // 用意しなかった部品は null。ゲームは自分の UI や値をここから差し替える。
        public SoundPlayer Sounds => _soundPlayer;

        public FeedbackPlayer Feedback => _feedbackPlayer;

        public ScreenEffects ScreenEffects => _screenEffects;

        public MusicPlayback Music => _music;

        public MusicSpeechDucker SpeechDucker => _ducker;

        public SettingsMenuHost PauseMenu => _pauseMenu;

        public AutoPauser AutoPauser => _autoPauser;

        public SettingsMenuScreen PauseScreen => _pauseScreen;

        // 足したタッチ操作の親。Touchscreen が無い機器や、置いてあるタッチ操作を使うときは null。
        public GameObject TouchControls => _touchRoot;

        public ButtonGlyphResolver ButtonGlyphs => _glyphs;

        public SceneTransitionRunner SceneTransitions => _sceneRunner;

        // ゲームが TelemetryRecorder を渡したときだけ作る。
        public CrashCapture CrashCapture => _crashCapture;

        public bool IsPaused => _pauseMenu != null && _pauseMenu.IsOpen;

        public InputDeviceKind Device => _lastDevice != null ? _lastDevice.Current : InputDeviceKind.KeyboardMouse;

        public AccessibilitySettings Accessibility => AppliedControlSettings.Current.Accessibility;

        public bool ShowSubtitles => AppliedControlSettings.Current.ShowSubtitles;

        // 差し替えられるのは、テストで機器を差さずにタッチ操作を出すかを決めるため。Prepare より前に入れる。
        public Func<bool> HasTouchscreen
        {
            get => _hasTouchscreen;
            set => _hasTouchscreen = value ?? throw new ArgumentNullException(nameof(value));
        }

        // 差し替えられるのは、テストでプロジェクトの Resources に置かれた物を読まずに確かめるため。null なら Resources を読む。Prepare より前に入れる。
        public Func<string, TextAsset> ResourceReader
        {
            get => _resourceReader;
            set => _resourceReader = value;
        }

        public ButtonGlyphCatalog GlyphCatalog
        {
            get
            {
                if (!_glyphCatalogResolved)
                {
                    _glyphCatalogResolved = true;
                    _resolvedGlyphCatalog = ButtonGlyphCatalog.Load(() => _glyphCatalog);
                }

                return _resolvedGlyphCatalog;
            }

            set
            {
                _glyphCatalog = value;
                _resolvedGlyphCatalog = value;
                _glyphCatalogResolved = value != null;
            }
        }

        // 1 度だけ呼ぶ。もう一度呼ぶと、同じ部品に別の保存先をつなぎ直して設定が混ざるので断る。
        public void Prepare(KitHostOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (_options != null)
            {
                throw new InvalidOperationException("the kit host is already prepared");
            }

            if (_released)
            {
                throw new InvalidOperationException("the kit host was released; add a new one to prepare again");
            }

            // 保存先の頭の長さや文字の誤りを、部品を足す前に断る。
            var keys = new SettingsMenuKeys(options.KeyPrefix);
            _options = options;
            _resolvedActions = options.Actions != null ? options.Actions : InputSystem.actions;
            _pauseAction = options.Pause ?? FindPause(_resolvedActions, options.MapName);

            if (options.Uses(KitHostParts.Sounds))
            {
                PrepareSounds();
            }

            if (options.Uses(KitHostParts.ScreenEffects))
            {
                _screenEffects = Ensure<ScreenEffects>(out _);
            }

            if (options.Uses(KitHostParts.Feedback))
            {
                PrepareFeedback();
            }

            // TimeScaleArbiter は決まりが On でなければヒットストップを断る。ほかの部品が先に決めていれば、その持ち主を奪わない。
            if (options.Uses(KitHostParts.HitStop) && TimeScaleArbiter.Rule != SlowMotion.On)
            {
                TimeScaleArbiter.ApplyRules(SlowMotion.On, this);
            }

            if (options.Uses(KitHostParts.Music))
            {
                PrepareMusic();
            }

            if (options.Uses(KitHostParts.PauseMenu))
            {
                PreparePauseMenu(options);
            }
            else if (options.Uses(KitHostParts.Accessibility))
            {
                // 設定の画面が読まないときも、保存した見やすさの設定を渡せるよう、ここで読んで入れる。
                var applied = AppliedControlSettings.Options;
                AppliedControlSettings.Apply(new ControlSettingsStore(keys.Controls, applied.Game, applied.Defaults).Load());
            }

            if (options.Uses(KitHostParts.AutoPause))
            {
                PrepareAutoPause();
            }

            if (options.Uses(KitHostParts.PauseScreen) && _pauseMenu != null)
            {
                PreparePauseScreen();
            }

            if (options.Uses(KitHostParts.TouchControls))
            {
                PrepareTouchControls();
            }

            if (options.Uses(KitHostParts.ButtonGlyphs))
            {
                PrepareButtonGlyphs();
            }

            if (options.Uses(KitHostParts.Accessibility))
            {
                AppliedControlSettings.Changed += OnControlSettingsChanged;
                _listeningSettings = true;
                ApplyAccessibility(AppliedControlSettings.Current);
            }

            if (options.Uses(KitHostParts.SceneTransitions))
            {
                PrepareSceneTransitions();
            }

            // 同意を得る前に記録を始めないよう、記録係はゲームが作って渡したときだけつなぐ。
            if (options.Telemetry != null)
            {
                _crashCapture = new CrashCapture(options.Telemetry);
                _crashCapture.Attach();
            }

            Debug.Log($"{LogTag} prepared keyPrefix={options.KeyPrefix} parts={options.Parts} crashCapture={(_crashCapture != null ? "on" : "off")}", this);
        }

        // 新しい遊びを始める前に呼ぶ。前の遊びのポーズで止めた時間・ヒットストップ・振動・下げた BGM を持ち越さない。
        public void Settle()
        {
            Settle(RumbleStopNewGame);
        }

        // UI が無くても Pause の操作で開いて閉じられるよう、Update から呼ぶ。ゲームの UI のボタンからも呼べる。
        public bool TogglePause()
        {
            return _pauseMenu != null && _pauseMenu.Toggle();
        }

        // 最後に使った機器で押すボタンの絵柄。絵柄を用意しなかったときと、表に無いときは見つからない結果を返す。
        public ButtonGlyphResult GlyphOf(string actionId)
        {
            if (_glyphs == null || _resolvedActions == null)
            {
                return ButtonGlyphResult.NotFound;
            }

            return _glyphs.Resolve(_resolvedActions, actionId, Device);
        }

        public Sprite GlyphSpriteOf(string actionId)
        {
            var result = GlyphOf(actionId);
            var catalog = result.IsFound ? GlyphCatalog : null;
            return catalog != null ? catalog.Find(result) : null;
        }

        // 台詞の窓や演出を後から作ったときに呼ぶ。今の見やすさの設定を渡し直す。
        public void RefreshAccessibility()
        {
            if (_listeningSettings)
            {
                ApplyAccessibility(AppliedControlSettings.Current);
            }
        }

        // OnDestroy から呼ぶ。Edit Mode では OnDestroy が走らないので、テストは直に呼ぶ。
        internal void Release()
        {
            if (_released)
            {
                return;
            }

            _released = true;
            if (_listeningSettings)
            {
                AppliedControlSettings.Changed -= OnControlSettingsChanged;
                _listeningSettings = false;
            }

            Settle(GamepadMotors.StopDisabled);
            if (_pauseMenu != null && _autoPauser != null)
            {
                _pauseMenu.Use((AutoPauser)null);
            }

            if (_pauseMenu is object && ReferenceEquals(TimeScaleArbiter.Pause, _pauseMenu))
            {
                TimeScaleArbiter.Pause = null;
            }

            if (_lastDevice != null)
            {
                _lastDevice.Changed -= OnDeviceChanged;
                _lastDevice.Dispose();
                _lastDevice = null;
            }

            _crashCapture?.Detach();
        }

        private void Start()
        {
            if (_options != null || string.IsNullOrWhiteSpace(_keyPrefix))
            {
                return;
            }

            var pause = _pause != null ? _pause.action : null;
            Prepare(new KitHostOptions(_keyPrefix, _actions, string.IsNullOrWhiteSpace(_mapName) ? PlayerBindingsOptions.DefaultMapName : _mapName, pause, _parts));
        }

        private void OnDestroy()
        {
            Release();
        }

        private void Update()
        {
            if (_pauseAction != null && _pauseAction.enabled && _pauseAction.WasPressedThisFrame())
            {
                TogglePause();
            }
        }

        private static InputAction FindPause(InputActionAsset actions, string mapName)
        {
            if (actions == null)
            {
                return null;
            }

            var map = actions.FindActionMap(mapName);
            return map != null ? map.FindAction(KitHostOptions.DefaultPauseActionName) : null;
        }

        private static bool Contains(IReadOnlyList<string> names, string name)
        {
            foreach (var item in names)
            {
                if (string.Equals(item, name, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        // 同じ GameObject を先に、無ければシーンから探し、どちらにも無ければこの GameObject に足す。
        private T Ensure<T>(out bool created)
            where T : Component
        {
            var found = GetComponent<T>();
            if (found == null)
            {
                found = FindAnyObjectByType<T>();
            }

            created = found == null;
            return created ? gameObject.AddComponent<T>() : found;
        }

        private void PrepareSounds()
        {
            _soundPlayer = Ensure<SoundPlayer>(out var created);
            if (!created)
            {
                return;
            }

            if (_sounds.IsSet)
            {
                _soundPlayer.Use(SoundPlayer.ReadSpec(_sounds.Asset.text, _sounds.Asset.name));
            }

            if (_soundCatalog != null)
            {
                _soundPlayer.Catalog = _soundCatalog;
            }
        }

        private void PrepareFeedback()
        {
            _feedbackPlayer = Ensure<FeedbackPlayer>(out var created);
            if (created && _feedback.IsSet)
            {
                _feedbackPlayer.Use(FeedbackPlayer.ReadSpec(_feedback.Asset.text, _feedback.Asset.name));
            }

            if (_feedbackPlayer.Sounds == null && _soundPlayer != null)
            {
                _feedbackPlayer.Sounds = _soundPlayer;
            }

            if (_feedbackPlayer.ScreenEffects == null && _screenEffects != null)
            {
                _feedbackPlayer.ScreenEffects = _screenEffects;
            }
        }

        private void PrepareMusic()
        {
            _music = Ensure<MusicPlayback>(out var created);
            if (created && _musicCatalog != null)
            {
                _music.Catalog = _musicCatalog;
            }

            if (!_options.Uses(KitHostParts.SpeechDucking))
            {
                return;
            }

            _ducker = Ensure<MusicSpeechDucker>(out _);
            if (_ducker.Playback == null)
            {
                _ducker.Playback = _music;
            }
        }

        private void PreparePauseMenu(KitHostOptions options)
        {
            _pauseMenu = Ensure<SettingsMenuHost>(out _);

            // ゲームの止めるマップに Pause もあるので、データに書き忘れても開いたまま閉じられなくならないよう足しておく。
            var spec = _pauseMenu.Spec;
            if (_pauseAction != null && _pauseAction.actionMap != null)
            {
                var path = SettingsMenuHost.PathOf(_pauseAction);
                if (!Contains(spec.KeepEnabled, path))
                {
                    var keep = new List<string>(spec.KeepEnabled) { path };
                    _pauseMenu.Use(new SettingsMenuSpec(spec.Pages, spec.TimeMode, spec.SuspendMaps, keep));
                }
            }

            _pauseMenu.Configure(new SettingsMenuHostOptions(options.KeyPrefix, _resolvedActions, new PlayerBindingsOptions(options.MapName)));

            // 開いている間はヒットストップの秒数と振動を止めるので、開いているかを TimeScaleArbiter に渡す。
            TimeScaleArbiter.Pause = _pauseMenu;
        }

        private void PrepareAutoPause()
        {
            _autoPauser = Ensure<AutoPauser>(out _);
            if (_pauseMenu != null)
            {
                _pauseMenu.Use(_autoPauser);
            }
        }

        // SettingsMenuScreen は Awake で同じ GameObject の SettingsMenuHost を映すので、ポーズの部品の側に足す。
        private void PreparePauseScreen()
        {
            _pauseScreen = _pauseMenu.GetComponent<SettingsMenuScreen>();
            if (_pauseScreen == null)
            {
                _pauseScreen = FindAnyObjectByType<SettingsMenuScreen>();
            }

            if (_pauseScreen == null)
            {
                _pauseScreen = _pauseMenu.gameObject.AddComponent<SettingsMenuScreen>();
            }
        }

        private void PrepareTouchControls()
        {
            // 止めて置いてあるタッチ操作も、ゲームが後で出すものとして数える。
            if (FindAnyObjectByType<OnScreenTouchControl>(FindObjectsInactive.Include) != null || !_hasTouchscreen())
            {
                return;
            }

            var source = ReadTuning(_touchControls.Asset, TouchControlsJson.ResourcePath);
            var spec = TouchControlsLoader.ReadSpec(source.Text, source.Name);

            // 並べ終える前に有効にすると、既定の Id と既定の並べ方でつないでしまうので、止めたまま足して最後に有効にする。
            var root = new GameObject(TouchControlsObjectName);
            root.SetActive(false);
            root.transform.SetParent(transform, false);
            foreach (var stick in spec.Sticks)
            {
                AddTouchControl<TouchStick>(root.transform, stick.Id, spec);
            }

            foreach (var button in spec.Buttons)
            {
                AddTouchControl<TouchButton>(root.transform, button.Id, spec);
            }

            root.SetActive(true);
            _touchRoot = root;
        }

        private void AddTouchControl<T>(Transform parent, string id, TouchControlsSpec spec)
            where T : OnScreenTouchControl
        {
            var host = new GameObject(typeof(T).Name + " " + id);
            host.transform.SetParent(parent, false);
            var control = host.AddComponent<T>();
            control.Actions = _resolvedActions;
            control.ControlId = id;
            control.Use(spec);
        }

        private void PrepareButtonGlyphs()
        {
            var spec = _resourceReader != null
                ? ButtonGlyphResolver.LoadSpec(_buttonGlyphs.Asset, _resourceReader)
                : ButtonGlyphResolver.LoadSpec(_buttonGlyphs.Asset);
            _glyphs = new ButtonGlyphResolver(spec);
            _lastDevice = new LastUsedInputDevice(InitialDevice());
            _lastDevice.Changed += OnDeviceChanged;
            _lastDevice.Listen();
        }

        // 何も押されていないうちは、繋がっている機器から押しそうな方を選ぶ。キーボードがあればキーボードを先にする。
        private InputDeviceKind InitialDevice()
        {
            if (Keyboard.current != null)
            {
                return InputDeviceKind.KeyboardMouse;
            }

            if (Gamepad.current != null)
            {
                return InputDeviceKind.Gamepad;
            }

            return _hasTouchscreen() ? InputDeviceKind.Touch : InputDeviceKind.KeyboardMouse;
        }

        // 表が無いゲームに部品を足すと、切り替えるたびに表が無いとエラーを出すので、表があるときだけ作る。
        private void PrepareSceneTransitions()
        {
            var running = SceneTransitionRunner.Active != null ? SceneTransitionRunner.Active : FindAnyObjectByType<SceneTransitionRunner>();
            if (running != null)
            {
                _sceneRunner = running;
                return;
            }

            var source = ReadTuning(_sceneTransitions.Asset, SceneTransitionJson.ResourcePath);
            if (!source.Found)
            {
                return;
            }

            var spec = SceneTransitionRunner.ReadSpec(source.Text, source.Name);

            // シーンを替えても残るよう、根の GameObject に置く。SceneTransitionRunner が Awake で DontDestroyOnLoad にする。
            var root = new GameObject(SceneTransitionObjectName);
            _sceneRunner = root.AddComponent<SceneTransitionRunner>();
            _sceneRunner.Use(spec);
        }

        private ContentSource ReadTuning(TextAsset fromContent, string resourcePath)
        {
            return _resourceReader != null
                ? TuningAssets.Read(fromContent, resourcePath, _resourceReader)
                : TuningAssets.Read(fromContent, resourcePath);
        }

        // ポーズを先に閉じるのは、閉じると開く前の速さに戻すので、後からヒットストップを消して戻す方を上書きしないため。
        private void Settle(string rumbleStopReason)
        {
            if (_pauseMenu != null)
            {
                _pauseMenu.Close();
            }

            if (_autoPauser != null)
            {
                _autoPauser.Close();
            }

            if (_feedbackPlayer != null)
            {
                var cancelled = TimeScaleArbiter.Cancel(_feedbackPlayer.HitStopSpec.Reason);
                _feedbackPlayer.StopRumble(rumbleStopReason);

                // 消した後に Update が来ないまま Play を止めると遅い速さが残るので、残りの要求が無ければすぐ戻させる。
                if (cancelled && TimeScaleArbiter.Requests.Count == 0)
                {
                    TimeScaleArbiter.Tick(0f, TimeScaleArbiter.IsPaused);
                }
            }

            if (_ducker != null)
            {
                var attached = _ducker.IsAttached;
                _ducker.Detach();
                if (attached)
                {
                    _ducker.Attach();
                }
            }

            if (_music != null)
            {
                // 置き換えると頼まれている理由をすべて捨てるので、ゲームが下げたまま忘れた分も戻る。
                _music.DuckSpec = _music.DuckSpec;
            }
        }

        private void OnControlSettingsChanged(ControlSettings settings)
        {
            ApplyAccessibility(settings);
        }

        private void ApplyAccessibility(ControlSettings settings)
        {
            var accessibility = settings.Accessibility;
            if (_screenEffects != null)
            {
                _screenEffects.Accessibility = accessibility;
            }

            foreach (var window in FindObjectsByType<MessageWindow>(FindObjectsSortMode.None))
            {
                window.Accessibility = accessibility;
            }

            foreach (var cutscene in FindObjectsByType<CutscenePlayer>(FindObjectsSortMode.None))
            {
                cutscene.Accessibility = accessibility;
            }

            var handlers = AccessibilityApplied;
            if (handlers == null)
            {
                return;
            }

            // 1 つの購読先が投げても、ほかの購読先 (字幕・HUD) に設定を渡し続ける。
            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<ControlSettings>)handler)(settings);
                }
                catch (Exception e)
                {
                    Debug.LogError($"{LogTag} an {nameof(AccessibilityApplied)} handler threw: {e.Message}", this);
                    Debug.LogException(e, this);
                }
            }
        }

        private void OnDeviceChanged(InputDeviceKind device)
        {
            DeviceChanged?.Invoke(device);
        }
    }
}
