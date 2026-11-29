using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    [DisallowMultipleComponent]
    public sealed class AutoPauser : MonoBehaviour
    {
        public const string LogTag = "[AutoPause]";

        [SerializeField, Tooltip("どのきっかけで一時停止を開くかの JSON。空なら Resources/" + AutoPauseJson.ResourcePath + " から読み、それも無ければすべてのきっかけで開く")]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField, Tooltip("Use で PauseState を渡されなかったときに自分で持つ PauseState の時間の扱い")]
        private PauseTimeMode _ownTimeMode = PauseTimeMode.Freeze;

        private AutoPause _rules;
        private PauseState _state;
        private bool _ownsState;
        private bool _listening;

        public event Action<AutoPauseCause> Opened;

        public AutoPauseSpec Spec => Rules.Spec;

        public int? UsedDeviceId => Rules.UsedDeviceId;

        // ゲームが自分の一時停止メニューの PauseState を Use で渡すまでは、自分の PauseState で時間だけを止める。
        public PauseState State
        {
            get
            {
                if (_state == null)
                {
                    _state = new PauseState(_ownTimeMode, Array.Empty<string>());
                    _ownsState = true;
                }

                return _state;
            }
        }

        public bool IsOpen => _state != null && _state.IsOpen;

        private AutoPause Rules => _rules ??= new AutoPause(LoadSpec());

        public static AutoPauseSpec ReadSpec(string text, string sourceName)
        {
            if (text == null)
            {
                return AutoPauseSpec.Default;
            }

            try
            {
                return AutoPauseJson.Parse(text, sourceName);
            }
            catch (TuningJsonException e)
            {
                // 誤りで自動の一時停止を止めず、既定のきっかけで続けて誤りの場所をログに残す。
                Debug.LogError($"{LogTag} {e.Message}; using the built-in defaults");
                return AutoPauseSpec.Default;
            }
        }

        public void Use(AutoPauseSpec spec)
        {
            Rules.Spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        // 自分の PauseState で止めたまま差し替えると、止めた時間を戻す者がいなくなるので、先に閉じる。
        public void Use(PauseState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (_ownsState && _state.IsOpen)
            {
                Close();
            }

            _state = state;
            _ownsState = false;
        }

        public bool OnFocusChanged(bool hasFocus)
        {
            return Rules.OnFocusChanged(hasFocus, State.IsOpen) && Open(AutoPauseCause.FocusLost);
        }

        public bool OnSuspendChanged(bool suspended)
        {
            return Rules.OnSuspendChanged(suspended, State.IsOpen) && Open(AutoPauseCause.AppSuspended);
        }

        public bool OnDeviceLost(int deviceId)
        {
            return Rules.OnDeviceLost(deviceId, State.IsOpen) && Open(AutoPauseCause.ControllerLost);
        }

        public void NoteUsed(InputDevice device)
        {
            if (device != null)
            {
                NoteUsed(device.deviceId);
            }
        }

        public void NoteUsed(int deviceId)
        {
            Rules.NoteUsed(deviceId);
        }

        // 自動では閉じないので、プレイヤーの「再開」から呼ぶ。時間の速さも開く前に戻す。
        public bool Close()
        {
            return Close(out _);
        }

        // 渡された PauseState の止めたアクションは、閉じると取り戻せないので、呼び出し側が有効に戻せるよう返す。
        public bool Close(out IReadOnlyList<string> actionsToEnable)
        {
            actionsToEnable = Array.Empty<string>();
            if (_state == null || !_state.Close(out var timeScale, out actionsToEnable))
            {
                return false;
            }

            if (timeScale.HasValue)
            {
                Time.timeScale = timeScale.Value;
            }

            Debug.Log($"{LogTag} closed time={Time.timeScale}", this);
            return true;
        }

        private bool Open(AutoPauseCause cause)
        {
            if (!State.Open(Time.timeScale, out var timeScale))
            {
                return false;
            }

            if (timeScale.HasValue)
            {
                Time.timeScale = timeScale.Value;
            }

            Debug.Log($"{LogTag} opened cause={cause} time={(State.FreezesTime ? "frozen" : "running")}", this);
            Raise(cause);
            return true;
        }

        private void Raise(AutoPauseCause cause)
        {
            if (Opened == null)
            {
                return;
            }

            // 1 つの購読先が投げても、ほかの購読先 (メニューを映す・音を止める) を止めない。
            foreach (var handler in Opened.GetInvocationList())
            {
                try
                {
                    ((Action<AutoPauseCause>)handler)(cause);
                }
                catch (Exception e)
                {
                    Debug.LogError($"{LogTag} an {nameof(Opened)} handler threw: {e.Message}", this);
                    Debug.LogException(e, this);
                }
            }
        }

        private void OnEnable()
        {
            if (_listening)
            {
                return;
            }

            InputSystem.onDeviceChange += OnDeviceChange;
            InputSystem.onActionChange += OnActionChange;
            _listening = true;
        }

        private void OnDisable()
        {
            if (_listening)
            {
                InputSystem.onDeviceChange -= OnDeviceChange;
                InputSystem.onActionChange -= OnActionChange;
                _listening = false;
            }

            // 自分の PauseState を開いたまま消える (シーンを離れる) と、時間が止まったままになる。
            if (_ownsState)
            {
                Close();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            OnFocusChanged(hasFocus);
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            OnSuspendChanged(pauseStatus);
        }

        // 抜けたまま残る Disconnected と、一覧から消える Removed のどちらでも、その機器ではもう操作できない。
        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device != null && (change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected))
            {
                OnDeviceLost(device.deviceId);
            }
        }

        // 押されたボタンではなく有効なアクションが動いたかで見るので、触れていないスティックのぶれでは使った機器を替えない。
        private void OnActionChange(object target, InputActionChange change)
        {
            if (change == InputActionChange.ActionPerformed && target is InputAction action)
            {
                NoteUsed(action.activeControl?.device);
            }
        }

        private AutoPauseSpec LoadSpec()
        {
            var tuning = _tuning.Resolve(() => Resources.Load<TextAsset>(AutoPauseJson.ResourcePath));
            return ReadSpec(tuning != null ? tuning.text : null, tuning != null ? tuning.name : AutoPauseJson.ResourcePath);
        }
    }
}
