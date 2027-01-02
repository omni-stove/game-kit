using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    [DisallowMultipleComponent]
    public sealed class FeedbackPlayer : MonoBehaviour
    {
        public const string LogTag = "[Feedback]";

        public const string RumbleSource = "feedback";

        public const string KeyLogItem = "key";

        [SerializeField, Tooltip("出来事のキーごとのヒットストップ・振動・画面効果の JSON。空なら Resources/" + FeedbackJson.ResourcePath + " から読み、それも無ければ何も出さない")]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField, Tooltip("ヒットストップの強さの JSON。空なら Resources/" + HitStopJson.ResourcePath + " から読み、それも無ければキットの既定値を使う")]
        private AssetOverride<TextAsset> _hitStopTuning;

        [SerializeField, Tooltip("画面効果を出す先。空なら画面効果だけを出さない")]
        private ScreenEffects _screenEffects;

        [SerializeField, Tooltip("効果音を鳴らす先。空なら効果音だけを出さない")]
        private SoundPlayer _sounds;

        private readonly RumbleModel _rumble = new RumbleModel();
        private readonly HashSet<string> _warnedKeys = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _warnedHitStops = new HashSet<string>(StringComparer.Ordinal);
        private FeedbackSpec _spec;
        private HitStopSpec _hitStopSpec;
        private GamepadMotors _motors;
        private bool _subscribed;
        private bool _warnedNoScreenEffects;
        private bool _warnedNoSounds;

        public FeedbackSpec Spec => _spec ??= LoadSpec();

        public HitStopSpec HitStopSpec => _hitStopSpec ??= LoadHitStopSpec();

        public ScreenEffects ScreenEffects
        {
            get => _screenEffects;
            set => _screenEffects = value;
        }

        public SoundPlayer Sounds
        {
            get => _sounds;
            set => _sounds = value;
        }

        // 設定の保存はゲームが持つので、渡されなければ AppliedControlSettings の今の設定を使う。
        public Func<ControlSettings> SettingsSource { get; set; }

        public InputDeviceKind ActiveDevice { get; internal set; } = InputDeviceKind.KeyboardMouse;

        public RumbleMotors LastOutput => _motors != null ? _motors.Applied : RumbleMotors.Zero;

        public int ActivePulses => _rumble.ActiveCount;

        public float HitStopRemainingSeconds
        {
            get
            {
                var reason = HitStopSpec.Reason;
                foreach (var request in TimeScaleArbiter.Requests)
                {
                    if (string.Equals(request.Reason, reason, StringComparison.Ordinal))
                    {
                        return request.RemainingSeconds;
                    }
                }

                return 0f;
            }
        }

        // MonoBehaviour のフィールド初期化子では this を渡せないので、初めて使うときに作る。
        private GamepadMotors Motors => _motors ??= new GamepadMotors(this);

        private ControlSettings Settings
        {
            get
            {
                var source = SettingsSource;
                return (source != null ? source() : null) ?? AppliedControlSettings.Current;
            }
        }

        public static FeedbackSpec ReadSpec(string text, string sourceName)
        {
            // 誤りでゲームを止めず、何も出さないまま続けて誤りの場所をログに残す。
            return TuningAssets.ReadOr(
                text, sourceName, FeedbackJson.Parse, FeedbackSpec.Default, message => Debug.LogError($"{LogTag} {message}; no feedback is played"));
        }

        public static HitStopSpec ReadHitStopSpec(string text, string sourceName)
        {
            return TuningAssets.ReadOr(
                text, sourceName, HitStopJson.Parse, HitStopSpec.Default, message => Debug.LogError($"{LogTag} {message}; using the built-in hit stop defaults"));
        }

        // 新しいデータには前に知らなかったキーが入っているかもしれないので、警告したキーを忘れる。
        public void Use(FeedbackSpec spec)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _warnedKeys.Clear();
        }

        public void Use(HitStopSpec spec)
        {
            _hitStopSpec = spec ?? throw new ArgumentNullException(nameof(spec));
            _warnedHitStops.Clear();
        }

        public bool Play(string key)
        {
            var entry = Spec.Find(SpecGuard.ReferenceId(key));
            if (entry == null)
            {
                var token = key ?? string.Empty;
                if (_warnedKeys.Add(token))
                {
                    Debug.LogWarning($"{LogTag} unknown key '{token}'; add it to the {FeedbackJson.FeedbacksItem} of the feedback data", this);
                }

                return false;
            }

            if (entry.HasHitStop)
            {
                PlayHitStop(entry.HitStop);
            }

            if (entry.HasRumble)
            {
                PlayRumble(entry.Key, entry.Rumble.Value);
            }

            if (entry.HasScreenEffect)
            {
                PlayScreenEffect(entry.ScreenEffect);
            }

            if (entry.HasSound)
            {
                PlaySound(entry.Sound);
            }

            return true;
        }

        // 時間を進める前に今の強さをモーターに入れるのは、1 フレームより短い振動も 1 フレームは揺らすため。
        public void Tick(float deltaSeconds, bool paused)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be a non-negative finite number");
            }

            var settings = Settings;
            if (_screenEffects != null)
            {
                _screenEffects.Accessibility = settings.Accessibility;
            }

            var refusal = RumbleRefusal(settings, paused);
            if (refusal != null)
            {
                StopRumble(refusal);
                return;
            }

            Motors.Output(_rumble.Sample(settings.RumbleEnabled, settings.RumbleStrength), GamepadMotors.StopExpired);
            _rumble.Tick(deltaSeconds);
        }

        public void StopRumble(string reason)
        {
            _rumble.Reset();
            Motors.Stop(reason);
        }

        internal void Subscribe()
        {
            if (_subscribed)
            {
                return;
            }

            _subscribed = true;
            InputSystem.onActionChange += HandleActionChange;
        }

        internal void Unsubscribe()
        {
            if (!_subscribed)
            {
                return;
            }

            _subscribed = false;
            InputSystem.onActionChange -= HandleActionChange;
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
            StopRumble(GamepadMotors.StopDisabled);
        }

        private void OnDestroy()
        {
            Unsubscribe();
            StopRumble(GamepadMotors.StopDisabled);
        }

        // ヒットストップで時間を遅くしている間も振動を時間どおりに終わらせるので、止まらない時間で進める。
        private void Update()
        {
            Tick(Time.unscaledDeltaTime, TimeScaleArbiter.IsPaused);
        }

        private void HandleActionChange(object target, InputActionChange change)
        {
            if (change != InputActionChange.ActionPerformed || !(target is InputAction action))
            {
                return;
            }

            ActiveDevice = InputDeviceKinds.Of(action, ActiveDevice);
        }

        // TimeScaleArbitration は同じ理由の要求を上書きするので、続けて当たると短い方で切れてしまう。残りの長い方を残す。
        private void PlayHitStop(string strengthId)
        {
            var spec = HitStopSpec;
            var strength = spec.Find(strengthId);
            if (strength == null)
            {
                if (_warnedHitStops.Add(strengthId))
                {
                    var unknown = new HitStopResult(HitStopOutcome.UnknownStrength, strengthId, 0f, 0f, TimeScaleRefusal.None);
                    Debug.LogWarning($"{HitStop.Format(unknown)}; add it to the strengths of the hit stop data", this);
                }

                return;
            }

            if (HitStopRemainingSeconds >= strength.Seconds)
            {
                var kept = new HitStopResult(HitStopOutcome.KeptLonger, strength.Id, strength.Scale, strength.Seconds, TimeScaleRefusal.None);
                Debug.Log(HitStop.Format(kept), this);
                return;
            }

            // 断られたときは TimeScaleArbiter が理由をログに出す。
            TimeScaleArbiter.Request(spec.Reason, strength.Scale, strength.Seconds);
        }

        // 揺らせない間に受けた振動を溜めると、ゲームパッドに持ち替えた・設定を入れた瞬間にまとめて揺れるので、受けた時点で捨てる。
        private void PlayRumble(string key, RumblePulse pulse)
        {
            if (RumbleRefusal(Settings, TimeScaleArbiter.IsPaused) != null)
            {
                return;
            }

            if (_rumble.Add(pulse))
            {
                Debug.Log(RumbleLog.Pulse(RumbleSource, pulse, RumbleLog.Item(KeyLogItem, key)), this);
            }
        }

        private void PlayScreenEffect(string pulseId)
        {
            var effects = _screenEffects;
            if (effects == null)
            {
                if (!_warnedNoScreenEffects)
                {
                    _warnedNoScreenEffects = true;
                    Debug.LogWarning($"{LogTag} '{name}' has no {nameof(ScreenEffects)}; screen effects are not played", this);
                }

                return;
            }

            effects.Accessibility = Settings.Accessibility;
            effects.Pulse(pulseId);
        }

        // 鳴らさなかった理由 (間隔・上限・クリップが無い) は SoundPlayer が決めるので、ここでは結果を見ない。
        private void PlaySound(string soundKey)
        {
            var sounds = _sounds;
            if (sounds == null)
            {
                if (!_warnedNoSounds)
                {
                    _warnedNoSounds = true;
                    Debug.LogWarning($"{LogTag} '{name}' has no {nameof(SoundPlayer)}; sounds are not played", this);
                }

                return;
            }

            sounds.Play(soundKey);
        }

        private string RumbleRefusal(ControlSettings settings, bool paused)
        {
            if (paused)
            {
                return GamepadMotors.StopPaused;
            }

            if (!settings.RumbleEnabled || settings.RumbleStrength <= 0f)
            {
                return GamepadMotors.StopSettingsOff;
            }

            return ActiveDevice != InputDeviceKind.Gamepad ? GamepadMotors.StopKeyboardMouse : null;
        }

        private FeedbackSpec LoadSpec()
        {
            var source = TuningAssets.Read(_tuning.Asset, FeedbackJson.ResourcePath);
            return ReadSpec(source.Text, source.Name);
        }

        private HitStopSpec LoadHitStopSpec()
        {
            var source = TuningAssets.Read(_hitStopTuning.Asset, HitStopJson.ResourcePath);
            return ReadHitStopSpec(source.Text, source.Name);
        }
    }
}
