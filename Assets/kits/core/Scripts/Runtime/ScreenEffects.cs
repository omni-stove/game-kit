using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    [DisallowMultipleComponent]
    public sealed class ScreenEffects : MonoBehaviour
    {
        public const string LogTag = "[ScreenEffects]";

        // コンソールの文言は言語ごとにゲームが引くので、キーだけを返す。
        public const string UnknownPulseMessageKey = "console.screenEffects.unknownPulse";

        [SerializeField, Tooltip("pulse ごとの強さと戻る速さの JSON。空なら Resources/" + ScreenEffectJson.ResourcePath + " から読み、それも無ければキットの既定値を使う")]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField, Tooltip("Inspector の Context Menu の Pulse で送る pulse の Id")]
        private string _menuPulseId = ScreenEffectSpec.HitId;

        private ScreenEffectModel _model;
        private AccessibilitySettings _accessibility = AccessibilitySettings.Default;
        private float _flashScale = 1f;
        private bool _appliedZero = true;
        private bool _warnedNoSink;
        private bool _sinkFailureLogged;

        // ResetOnPlay で戻さない。描画パイプラインのアセンブリ (URP なら GameKit.Runtime.Universal) が SubsystemRegistration で入れるので、その後に消さないため。
        public static IScreenEffectSink Sink { get; set; }

        public ScreenEffectModel Model => _model ??= new ScreenEffectModel(LoadSpec());

        public ScreenEffectSpec Spec => Model.Spec;

        public ScreenEffectWeights Current { get; private set; }

        // 欄に入れた JSON。ゲームが自分の data を Use で入れるときに、シーンで欄に入れた方を上書きしないよう見る。
        public TextAsset Tuning => _tuning.Asset;

        // 設定の保存はゲームが持つので、今の設定はゲームが渡す。次のフレームから効く。
        public AccessibilitySettings Accessibility
        {
            get => _accessibility;
            set => _accessibility = value ?? throw new ArgumentNullException(nameof(value));
        }

        // 点滅を抑える設定はゲームごとに持ち方が違うので、倍率だけを受ける。
        public float FlashScale
        {
            get => _flashScale;
            set => _flashScale = SpecGuard.Fraction(value, nameof(value));
        }

        public static ScreenEffectSpec ReadSpec(string text, string sourceName)
        {
            if (text == null)
            {
                return ScreenEffectSpec.Default;
            }

            try
            {
                return ScreenEffectJson.Parse(text, sourceName);
            }
            catch (TuningJsonException e)
            {
                // 誤りで画面効果を止めず、既定値で続けて誤りの場所をログに残す。
                Debug.LogError($"{LogTag} {e.Message}; using the built-in defaults");
                return ScreenEffectSpec.Default;
            }
        }

        // 差し替えても、ゲームが SetLevel で入れた続く効果は残す。pulse は前の Spec の強さなので捨てる。
        public void Use(ScreenEffectSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            var previous = _model;
            _model = new ScreenEffectModel(spec);
            if (previous == null)
            {
                return;
            }

            for (var i = 0; i < ScreenEffectWeights.KindCount; i++)
            {
                var kind = (ScreenEffectKind)i;
                _model.SetLevel(kind, previous.LevelOf(kind));
            }
        }

        public bool Pulse(string pulseId)
        {
            if (!Model.Pulse(pulseId))
            {
                Debug.LogWarning($"{LogTag} unknown pulse id '{pulseId}'; no screen effect for it", this);
                return false;
            }

            Debug.Log($"{LogTag} pulse id={pulseId}", this);
            return true;
        }

        // CommandConsoleHost.Register に渡す処理。コマンドの名前とチートかどうかはゲームのコンソールのデータが決めるので、ここで登録はしない。
        public ConsoleResult PulseCommand(ConsoleInvocation invocation)
        {
            if (invocation == null)
            {
                throw new ArgumentNullException(nameof(invocation));
            }

            // 引数を省いたときは、Context Menu の Pulse と同じ Id を送る。
            var pulseId = invocation.Text(0, _menuPulseId);
            return Pulse(pulseId) ? ConsoleResult.Ok() : ConsoleResult.Fail(UnknownPulseMessageKey, pulseId ?? string.Empty);
        }

        public void SetLevel(ScreenEffectKind kind, float level)
        {
            Model.SetLevel(kind, level);
        }

        // Edit Mode では Update が走らないので、テストはこれを直に呼ぶ。
        internal void Step(float deltaSeconds)
        {
            var weights = Model.Tick(deltaSeconds, _accessibility.MotionScale, _flashScale);
            Current = weights;
            Send(weights);
        }

        // 時間を止めた一時停止やヒットストップの間も戻らないと、フラッシュが画面に残り続けるので、止まらない時間で進める。
        private void Update()
        {
            Step(Time.unscaledDeltaTime);
        }

        // 無効にしたまま最後の強さを残すと、効果が画面に張り付いたままになる。
        private void OnDisable()
        {
            Current = ScreenEffectWeights.Zero;
            if (!_appliedZero)
            {
                Send(ScreenEffectWeights.Zero);
            }
        }

        private void Send(ScreenEffectWeights weights)
        {
            var zero = weights.IsZero;
            if (zero && _appliedZero)
            {
                return;
            }

            var sink = Sink;
            if (sink == null)
            {
                if (!_warnedNoSink)
                {
                    _warnedNoSink = true;
                    Debug.LogWarning($"{LogTag} no {nameof(IScreenEffectSink)} is installed in {nameof(ScreenEffects)}.{nameof(Sink)}; screen effects are not shown", this);
                }

                return;
            }

            try
            {
                sink.Apply(weights);
                _appliedZero = zero;
            }
            catch (Exception e)
            {
                // 入れ先が投げてもゲームは止めない。毎フレーム投げ続けるので、ログは最初の 1 回だけにする。
                if (!_sinkFailureLogged)
                {
                    _sinkFailureLogged = true;
                    Debug.LogError($"{LogTag} the screen effect sink threw: {e.Message}", this);
                    Debug.LogException(e, this);
                }
            }
        }

        [ContextMenu("Pulse")]
        private void PulseFromMenu()
        {
            Pulse(_menuPulseId);
        }

        private ScreenEffectSpec LoadSpec()
        {
            var tuning = _tuning.Resolve(() => Resources.Load<TextAsset>(ScreenEffectJson.ResourcePath));
            return ReadSpec(tuning != null ? tuning.text : null, tuning != null ? tuning.name : ScreenEffectJson.ResourcePath);
        }
    }
}
