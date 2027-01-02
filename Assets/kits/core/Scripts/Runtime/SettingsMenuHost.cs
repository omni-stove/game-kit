using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;

namespace GameKit.Runtime
{
    // 画面を作らないのは、見た目はキットごとに違うので、ゲームの UI が Menu の状態とイベントから作り、操作を Move・Adjust・Decide・Back で渡せるようにするため。
    [DisallowMultipleComponent]
    public sealed class SettingsMenuHost : MonoBehaviour, IPauseState
    {
        public const string LogTag = SettingsMenuLog.Tag;

        [SerializeField, Tooltip("ページの項目の並びと増減の幅などの JSON。空なら Resources/" + SettingsMenuJson.ResourcePath + " から読み、それも無ければ既定の並びを使う")]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField, Tooltip("設定の保存先のキーの頭に付けるキットの名前 (Platformer など)。空なら Configure で渡すまで開けない")]
        private string _keyPrefix;

        private readonly List<string> _enabledScratch = new List<string>();
        private readonly List<InputAction> _waitingForRelease = new List<InputAction>();

        private SettingsMenuSpec _spec;
        private SettingsMenuHostOptions _options;
        private VolumeSettingsStore _volumeStore;
        private ControlSettingsStore _controlStore;
        private InputBindingOverridesStore _bindingStore;
        private InputActionAsset _actions;
        private ISettingsMenuBindings _bindings;
        private PlayerBindings _ownBindings;
        private SettingsMenu _menu;
        private PauseState _state;
        private AutoPauser _autoPauser;
        private bool _listening;
        private bool _tearingDown;

        public event Action Opened;

        public event Action Closed;

        public event Action<SettingsMenuPage, SettingsMenuPage> PageChanged;

        public event Action<SettingsMenuItem> ValueChanged;

        public event Action<SettingsMenuItem> CommandChosen;

        public bool IsConfigured => _menu != null;

        // Configure や無効化などの後始末の Close の最中だけ true。ゲームの操作で閉じたときは false。
        public bool IsTearingDown => _tearingDown;

        public bool IsOpen => _state != null && _state.IsOpen;

        public SettingsMenu Menu => _menu;

        public SettingsMenuKeys Keys => _options?.Keys;

        public PauseState State => _state;

        public ISettingsMenuBindings Bindings => _bindings;

        public InputActionAsset Actions => _actions;

        public SettingsMenuSpec Spec => _spec ??= LoadSpec();

        public IReadOnlyList<InputAction> WaitingForRelease => _waitingForRelease;

        public static SettingsMenuSpec ReadSpec(string text, string sourceName)
        {
            // 誤りでメニューを開けなくせず、既定の並びで続けて誤りの場所をログに残す。
            return TuningAssets.ReadOr(text, sourceName, SettingsMenuJson.Parse, SettingsMenuSpec.Default, message => Debug.LogError($"{LogTag} {message}; using the built-in defaults"));
        }

        public static string PathOf(InputAction action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            return action.actionMap != null ? action.actionMap.name + "/" + action.name : action.name;
        }

        // 開いたまま差し替えると、作り直す前の写しで止めた時間を戻せなくなるので、先に閉じる。
        public void Use(SettingsMenuSpec spec)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
            if (_options != null)
            {
                Configure(_options);
            }
        }

        // AutoPauser に自分の PauseState を渡すのは、フォーカスを失うなどゲームの外のきっかけで止まったときも、ゲームの入力を止めてメニューを開くため。
        public void Use(AutoPauser pauser)
        {
            if (ReferenceEquals(_autoPauser, pauser))
            {
                return;
            }

            if (_autoPauser != null)
            {
                _autoPauser.Opened -= OnAutoPaused;
            }

            _autoPauser = pauser;
            if (pauser == null)
            {
                return;
            }

            pauser.Opened += OnAutoPaused;
            if (_state != null)
            {
                pauser.Use(_state);
            }
        }

        public void Configure(SettingsMenuHostOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            CloseForTeardown();
            ReleaseWaiting(true);
            Release();

            var spec = Spec;
            var applied = AppliedControlSettings.Options;
            _options = options;
            _actions = options.Actions != null ? options.Actions : InputSystem.actions;
            _volumeStore = new VolumeSettingsStore(options.Keys.Volume, options.VolumeDefaults ?? VolumeSettings.Default);
            _controlStore = new ControlSettingsStore(options.Keys.Controls, options.Game ?? applied.Game, options.ControlDefaults ?? applied.Defaults);
            _bindingStore = new InputBindingOverridesStore(options.Keys.Bindings);

            var volume = _volumeStore.Load();
            var controls = _controlStore.Load();
            AppliedVolumeSettings.Apply(volume);
            AppliedControlSettings.Apply(controls);
            LoadBindings();
            _bindings = options.Rebinds ?? CreateBindings();

            _state = new PauseState(spec.TimeMode, spec.KeepEnabled);
            _menu = new SettingsMenu(spec, volume, _volumeStore.Defaults, controls, _controlStore.Defaults, _bindings);
            _menu.Opened += OnMenuOpened;
            _menu.Closed += OnMenuClosed;
            _menu.PageChanged += OnPageChanged;
            _menu.ValueChanged += OnValueChanged;
            _menu.SaveRequested += OnSaveRequested;
            if (_autoPauser != null)
            {
                _autoPauser.Use(_state);
            }

            WarnMissingMaps();
            Debug.Log(SettingsMenuLog.Configured(options.Keys), this);
        }

        public bool Open()
        {
            if (!RequireConfigured(nameof(Open)))
            {
                return false;
            }

            if (!_state.Open(Time.timeScale, out var timeScale))
            {
                return false;
            }

            if (timeScale.HasValue)
            {
                Time.timeScale = timeScale.Value;
            }

            AfterOpen();
            return true;
        }

        public bool Close()
        {
            if (_menu != null && _menu.IsOpen)
            {
                return _menu.Close();
            }

            return Restore();
        }

        // 割り当ての入力待ちを終えた直後の Esc / Start は待つのをやめるためのものなので、メニューの開け閉めに使わない。
        public bool Toggle()
        {
            if (PlayerBindings.IsCapturingInput)
            {
                return false;
            }

            return IsOpen ? Close() : Open();
        }

        public bool Move(int step)
        {
            return IsOpen && _menu.Move(step);
        }

        public bool Select(int index)
        {
            return IsOpen && _menu.Select(index);
        }

        public bool Adjust(int direction)
        {
            return IsOpen && _menu.Adjust(direction);
        }

        public bool Back()
        {
            if (!IsOpen || PlayerBindings.IsCapturingInput)
            {
                return false;
            }

            return _menu.Back();
        }

        public bool ResetPage()
        {
            if (!IsOpen || !_menu.ResetPage())
            {
                return false;
            }

            Debug.Log(SettingsMenuLog.Reset(_menu.Page.GetValueOrDefault()), this);
            return true;
        }

        public bool CancelRebind()
        {
            return IsOpen && _menu.CancelRebind();
        }

        public SettingsMenuDecision Decide()
        {
            if (!IsOpen)
            {
                return SettingsMenuDecision.None;
            }

            var page = _menu.Page.GetValueOrDefault();
            SettingsMenuDecision decision;
            try
            {
                decision = _menu.Decide();
            }
            catch (ArgumentException e)
            {
                // ゲームが並べた割り当てがアクションマップに無いなど。メニューは動かし続け、どの項目かをログに残す。
                Debug.LogError($"{LogTag} could not decide '{_menu.FocusedItem?.Id}': {e.Message}", this);
                return SettingsMenuDecision.None;
            }

            switch (decision.Action)
            {
                case SettingsMenuAction.Reset:
                    Debug.Log(SettingsMenuLog.Reset(page), this);
                    break;
                case SettingsMenuAction.Command:
                    Debug.Log(SettingsMenuLog.Command(decision.Item), this);
                    Raise(CommandChosen, nameof(CommandChosen), handler => handler(decision.Item));
                    break;
            }

            return decision;
        }

        private static bool IsButtonHeld(InputAction action)
        {
            if (action.type != InputActionType.Button)
            {
                return false;
            }

            foreach (var control in action.controls)
            {
                if (control is ButtonControl button && button.isPressed)
                {
                    return true;
                }
            }

            return false;
        }

        private void Awake()
        {
            if (_menu == null && !string.IsNullOrEmpty(_keyPrefix))
            {
                Configure(new SettingsMenuHostOptions(_keyPrefix));
            }
        }

        private void OnEnable()
        {
            if (_listening)
            {
                return;
            }

            SceneManager.activeSceneChanged += OnActiveSceneChanged;
            _listening = true;
        }

        // 開いたまま消える (シーンを離れる・部品を外す) と、時間と入力が止まったままになる。
        private void OnDisable()
        {
            if (_listening)
            {
                SceneManager.activeSceneChanged -= OnActiveSceneChanged;
                _listening = false;
            }

            CloseForTeardown();
            ReleaseWaiting(true);
        }

        private void OnDestroy()
        {
            CloseForTeardown();
            ReleaseWaiting(true);
            Use((AutoPauser)null);
            Release();
        }

        private void Update()
        {
            if (_waitingForRelease.Count > 0)
            {
                ReleaseWaiting(false);
            }

            if (IsOpen)
            {
                // 開いている途中で有効にされたアクション (出現し直したプレイヤーの部品など) も止める。
                SuspendGameInput();
                return;
            }

            if (_menu != null && _menu.IsOpen)
            {
                // AutoPauser.Close などでメニューを通さずに閉じられた。止めたアクションはそちらが受け取っているので、メニューだけを閉じる。
                Debug.LogWarning($"{LogTag} the pause state was closed outside the settings menu; closing the menu too", this);
                _menu.Close();
            }
        }

        private void OnActiveSceneChanged(Scene from, Scene to)
        {
            CloseForTeardown();
        }

        // 閉じる理由を画面に伝えるため。後始末の Close と、ゲームが直に呼ぶ Close / Toggle を区別する。
        private void CloseForTeardown()
        {
            _tearingDown = true;
            try
            {
                Close();
            }
            finally
            {
                _tearingDown = false;
            }
        }

        private void OnAutoPaused(AutoPauseCause cause)
        {
            if (_menu == null || _menu.IsOpen || !IsOpen)
            {
                return;
            }

            AfterOpen();
        }

        private void AfterOpen()
        {
            TakeBackWaiting();
            SuspendGameInput();

            // AppliedVolumeSettings.Current から読み直さないのは、後から別のキットが入れた値をこのキットの保存先へ書いて混ぜないため。
            _menu.Open();
        }

        private bool Restore()
        {
            if (_state == null || !_state.Close(out var timeScale, out var actionsToEnable))
            {
                return false;
            }

            if (timeScale.HasValue)
            {
                Time.timeScale = timeScale.Value;
            }

            var resumed = Resume(actionsToEnable);
            Debug.Log(SettingsMenuLog.Closed(Time.timeScale, resumed, _waitingForRelease.Count), this);
            return true;
        }

        // 閉じた押下を持ったまま戻すと、メニューで決定したボタンがそのままゲームの操作 (跳ぶ・撃つ) になるので、離されるまで止めておく。
        private int Resume(IReadOnlyList<string> paths)
        {
            if (_actions == null)
            {
                return 0;
            }

            var resumed = 0;
            foreach (var path in paths)
            {
                var action = _actions.FindAction(path);
                if (action == null)
                {
                    Debug.LogWarning($"{LogTag} could not find '{path}' to enable again after the pause", this);
                    continue;
                }

                if (action.enabled)
                {
                    continue;
                }

                if (IsButtonHeld(action))
                {
                    _waitingForRelease.Add(action);
                    continue;
                }

                action.Enable();
                resumed++;
            }

            return resumed;
        }

        private void ReleaseWaiting(bool force)
        {
            for (var i = _waitingForRelease.Count - 1; i >= 0; i--)
            {
                var action = _waitingForRelease[i];
                if (action.enabled)
                {
                    _waitingForRelease.RemoveAt(i);
                    continue;
                }

                if (force || !IsButtonHeld(action))
                {
                    action.Enable();
                    _waitingForRelease.RemoveAt(i);
                }
            }
        }

        // 離されるのを待っていたアクションは、開き直したら止めたものとして記録し直し、次に閉じたときに戻す。
        private void TakeBackWaiting()
        {
            if (_waitingForRelease.Count == 0)
            {
                return;
            }

            _enabledScratch.Clear();
            foreach (var action in _waitingForRelease)
            {
                if (!action.enabled)
                {
                    _enabledScratch.Add(PathOf(action));
                }
            }

            _waitingForRelease.Clear();
            if (_enabledScratch.Count > 0)
            {
                _state.Suspend(_enabledScratch);
            }
        }

        private void SuspendGameInput()
        {
            if (_actions == null)
            {
                return;
            }

            _enabledScratch.Clear();
            foreach (var map in SuspendedMaps())
            {
                foreach (var action in map.actions)
                {
                    if (action.enabled)
                    {
                        _enabledScratch.Add(PathOf(action));
                    }
                }
            }

            if (_enabledScratch.Count == 0)
            {
                return;
            }

            // Suspend が返すのはまだ記録していない名前だけなので、止めるのは返り値でなく有効なもの全部にする。
            _state.Suspend(_enabledScratch);
            foreach (var map in SuspendedMaps())
            {
                foreach (var action in map.actions)
                {
                    if (action.enabled && !_state.KeepsEnabled(PathOf(action)))
                    {
                        action.Disable();
                    }
                }
            }
        }

        private IEnumerable<InputActionMap> SuspendedMaps()
        {
            var names = Spec.SuspendMaps;
            if (names.Count == 0)
            {
                var map = _actions.FindActionMap(BindingsMapName());
                if (map != null)
                {
                    yield return map;
                }

                yield break;
            }

            foreach (var name in names)
            {
                var map = _actions.FindActionMap(name);
                if (map != null)
                {
                    yield return map;
                }
            }
        }

        private string BindingsMapName()
        {
            return (_options?.Bindings ?? PlayerBindings.Options).MapName;
        }

        private void WarnMissingMaps()
        {
            if (_actions == null)
            {
                Debug.LogWarning($"{LogTag} no Input Actions are set (Project Settings > Input System Package); game input is not stopped while the menu is open", this);
                return;
            }

            var names = Spec.SuspendMaps.Count == 0 ? new[] { BindingsMapName() } : (IReadOnlyList<string>)Spec.SuspendMaps;
            foreach (var name in names)
            {
                if (_actions.FindActionMap(name) == null)
                {
                    Debug.LogWarning($"{LogTag} Input Actions '{_actions.name}' has no '{name}' action map to stop while the menu is open", this);
                }
            }
        }

        private void LoadBindings()
        {
            if (_actions == null)
            {
                return;
            }

            try
            {
                if (_bindingStore.Load(_actions))
                {
                    Debug.Log($"{LogTag} applied saved binding overrides from '{_bindingStore.Key}'", this);
                }
            }
            catch (Exception e)
            {
                // 読めなくても既定の割り当てで遊べるので、メニューの用意は止めない。
                Debug.LogError($"{LogTag} could not apply saved binding overrides from '{_bindingStore.Key}': {e.Message}", this);
                Debug.LogException(e, this);
            }
        }

        private ISettingsMenuBindings CreateBindings()
        {
            if (_actions == null)
            {
                return null;
            }

            try
            {
                _ownBindings = new PlayerBindings(_actions, _options.Bindings ?? PlayerBindings.Options, KeySharing.Spec);
                return _ownBindings;
            }
            catch (ArgumentException e)
            {
                // 割り当てのマップが無くても、音量と操作のページは使えるようにする。
                Debug.LogWarning($"{LogTag} the bindings page has no rows: {e.Message}", this);
                return null;
            }
        }

        private void Release()
        {
            if (_menu != null)
            {
                _menu.Opened -= OnMenuOpened;
                _menu.Closed -= OnMenuClosed;
                _menu.PageChanged -= OnPageChanged;
                _menu.ValueChanged -= OnValueChanged;
                _menu.SaveRequested -= OnSaveRequested;
                _menu = null;
            }

            _ownBindings?.Dispose();
            _ownBindings = null;
            _bindings = null;
        }

        private bool RequireConfigured(string what)
        {
            if (_menu != null)
            {
                return true;
            }

            Debug.LogError(SettingsMenuLog.NotConfigured(what), this);
            return false;
        }

        private void OnMenuOpened()
        {
            Debug.Log(SettingsMenuLog.Opened(_menu.Page.GetValueOrDefault(), _state.FreezesTime, _state.SuspendedActions.Count), this);
            Raise(Opened, nameof(Opened), handler => handler());
        }

        private void OnMenuClosed()
        {
            Restore();
            Raise(Closed, nameof(Closed), handler => handler());
        }

        private void OnPageChanged(SettingsMenuPage from, SettingsMenuPage to)
        {
            Debug.Log(SettingsMenuLog.PageChanged(from, to), this);
            Raise(PageChanged, nameof(PageChanged), handler => handler(from, to));
        }

        private void OnValueChanged(SettingsMenuItem item)
        {
            switch (SettingsMenu.PartOf(item.Kind))
            {
                case SettingsMenuSaveParts.Volume:
                    AppliedVolumeSettings.Apply(_menu.Volume);
                    break;
                case SettingsMenuSaveParts.Controls:
                    AppliedControlSettings.Apply(_menu.Controls);
                    break;
            }

            Debug.Log(SettingsMenuLog.ValueChanged(_menu, item), this);
            Raise(ValueChanged, nameof(ValueChanged), handler => handler(item));
        }

        private void OnSaveRequested(SettingsMenuSaveParts parts)
        {
            if ((parts & SettingsMenuSaveParts.Volume) != 0)
            {
                Save(SettingsMenuSaveParts.Volume, _volumeStore.Key, () => _volumeStore.Save(_menu.Volume));
            }

            if ((parts & SettingsMenuSaveParts.Controls) != 0)
            {
                Save(SettingsMenuSaveParts.Controls, _controlStore.Key, () => _controlStore.Save(_menu.Controls));
            }

            if ((parts & SettingsMenuSaveParts.Bindings) != 0 && _actions != null)
            {
                Save(SettingsMenuSaveParts.Bindings, _bindingStore.Key, () => _bindingStore.Save(_actions));
            }
        }

        // 1 つが書けなくても、ほかの設定の保存とメニューを閉じるのは続ける。
        private void Save(SettingsMenuSaveParts part, string key, Action save)
        {
            try
            {
                save();
                Debug.Log(SettingsMenuLog.Saved(part, key), this);
            }
            catch (Exception e)
            {
                Debug.LogError(SettingsMenuLog.SaveFailed(part, key, e.Message), this);
                Debug.LogException(e, this);
            }
        }

        // 1 つの購読先が投げても、ほかの購読先 (画面を映す・音を止める) を止めない。
        private void Raise<T>(T handlers, string eventName, Action<T> invoke)
            where T : Delegate
        {
            if (handlers == null)
            {
                return;
            }

            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    invoke((T)handler);
                }
                catch (Exception e)
                {
                    Debug.LogError(SettingsMenuLog.HandlerThrew(eventName, e.Message), this);
                    Debug.LogException(e, this);
                }
            }
        }

        private SettingsMenuSpec LoadSpec()
        {
            var source = TuningAssets.Read(_tuning.Asset, SettingsMenuJson.ResourcePath);
            return ReadSpec(source.Text, source.Name);
        }
    }
}
