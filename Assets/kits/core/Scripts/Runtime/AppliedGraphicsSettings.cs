using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    public static class AppliedGraphicsSettings
    {
        // ドメインの再読み込みを切っているので、Play の開始時に ResetOnPlay で戻す。
        // _options は戻さない。ゲームが AfterAssembliesLoaded やエディターの読み込み時に渡した値を、Play のたびに消さないため。
        private static AppliedGraphicsOptions _options = AppliedGraphicsOptions.Default;
        private static GraphicsSettings _current;
        private static int? _projectQualityLevel;
        private static bool _resolutionOverridden;
        private static bool _renderScaleUnsupportedLogged;

        public static IGraphicsSettingsSink Sink { get; } = new AppliedSink();

        public static AppliedGraphicsOptions Options => _options;

        public static GraphicsSettings Defaults => _options.Spec.Defaults;

        public static GraphicsSettings Current
        {
            get
            {
                if (_current == null)
                {
                    LoadAndApply();
                }

                return _current;
            }
        }

        public static bool IsHeadless => _options.IsHeadless;

        // ResetOnPlay で戻さない。描画パイプラインのアセンブリ (URP なら GameKit.Runtime.Universal) が SubsystemRegistration で入れるので、その後に消さないため。
        public static IRenderScaleTarget RenderScaleTarget { get; set; }

        // 最初に設定を読む BeforeSceneLoad より前 (AfterAssembliesLoaded まで) に呼ぶ。後から呼ぶと、もう読んだ設定はそのままで、次の Apply から効く。
        public static void Configure(AppliedGraphicsOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        public static void Apply(GraphicsSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            _current = settings;

            if (_options.IsDedicatedServer)
            {
                return;
            }

            var headless = IsHeadless;
            var names = QualitySettings.names;
            var plan = PlanFor(settings, headless, names.Length);

            if (plan.QualityClamped)
            {
                Debug.LogWarning(GraphicsSettingsLog.QualityClamped(settings.QualityLevel, plan.QualityLevel, names.Length));
            }

            // 画質の段階はそれぞれ VSync を持っていて、段階を変えるとそれで上書きされるので、VSync は段階の後に入れる。
            if (plan.QualityLevel != GraphicsPlan.KeepQualityLevel && plan.QualityLevel != QualitySettings.GetQualityLevel())
            {
                QualitySettings.SetQualityLevel(plan.QualityLevel, true);
            }

            // 段階ごとに RP アセットが違い、段階を変えると倍率もそのアセットのものになるので、倍率も段階の後に入れる。
            ApplyRenderScale(plan.RenderScale);

            QualitySettings.vSyncCount = plan.VSyncCount;
            Application.targetFrameRate = plan.TargetFrameRate;

            if (plan.SetsResolution)
            {
                ApplyResolution(plan.Resolution);
            }

            Debug.Log(GraphicsSettingsLog.Applied(settings, plan, headless));
        }

        // 画質や解像度は入れ直さず、fps の上限と VSync だけを今の設定から入れ直す。オンラインに入るときにゲームが呼ぶ。
        public static void ApplyFrameRate()
        {
            var settings = Current;
            if (_options.IsDedicatedServer)
            {
                return;
            }

            var plan = PlanFor(settings, IsHeadless, QualitySettings.names.Length);
            QualitySettings.vSyncCount = plan.VSyncCount;
            Application.targetFrameRate = plan.TargetFrameRate;
        }

        private static void ApplyRenderScale(int percent)
        {
            if (percent == GraphicsPlan.KeepRenderScale)
            {
                return;
            }

            var target = RenderScaleTarget;
            if (target == null)
            {
                if (percent != GraphicsSettings.TierRenderScale && !_renderScaleUnsupportedLogged)
                {
                    _renderScaleUnsupportedLogged = true;
                    Debug.LogWarning(GraphicsSettingsLog.RenderScaleUnsupported(percent));
                }

                return;
            }

            try
            {
                if (percent == GraphicsSettings.TierRenderScale)
                {
                    target.Restore();
                }
                else if (!target.Apply(percent / 100f, _options.Spec.Upscaler))
                {
                    Debug.LogWarning(GraphicsSettingsLog.RenderScaleUnsupported(percent));
                }
            }
            catch (Exception e)
            {
                // 倍率が入らなくても、画質の段階はもう効いていて、この後の fps の上限と解像度も入れたいので止めない。
                Debug.LogError(GraphicsSettingsLog.ApplyFailed("render scale " + percent + "%", e.Message));
                Debug.LogException(e);
            }
        }

        private static void LoadAndApply()
        {
            var defaults = Defaults;
            if (_options.IsDedicatedServer)
            {
                // 専用サーバーの機械に、開発者がプレイヤーとして保存した設定が残っていても読まない。
                _current = defaults;
                Debug.Log(GraphicsSettingsLog.SkippedOnDedicatedServer());
                return;
            }

            Apply(new GraphicsSettingsStore(defaults).Load());
        }

        private static GraphicsPlan PlanFor(GraphicsSettings settings, bool headless, int qualityLevelCount)
        {
            _projectQualityLevel ??= QualitySettings.GetQualityLevel();
            return GraphicsPlan.For(
                settings,
                headless,
                qualityLevelCount,
                _projectQualityLevel.Value,
                _options.Spec.HeadlessFrameRate,
                DisplayResolution(),
                _resolutionOverridden);
        }

        private static void ApplyResolution(ScreenResolution resolution)
        {
            try
            {
                Screen.SetResolution(resolution.Width, resolution.Height, Screen.fullScreenMode);
                _resolutionOverridden = true;
            }
            catch (Exception e)
            {
                // 解像度が入らなくても、画質と fps の上限はもう効いているので止めない。
                Debug.LogError(GraphicsSettingsLog.ApplyFailed("resolution " + resolution, e.Message));
                Debug.LogException(e);
            }
        }

        private static ScreenResolution DisplayResolution()
        {
            var display = Screen.currentResolution;
            return ScreenResolution.IsValid(display.width, display.height)
                ? new ScreenResolution(display.width, display.height)
                : ScreenResolution.Native;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            _current = null;
            _projectQualityLevel = null;
            _resolutionOverridden = false;
            _renderScaleUnsupportedLogged = false;
        }

        // メニューで設定画面を開く前から、保存した画質と fps の上限で動かす。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void LoadOnPlay()
        {
            _ = Current;
        }

        private sealed class AppliedSink : IGraphicsSettingsSink
        {
            public GraphicsSettings Current => AppliedGraphicsSettings.Current;

            public void Apply(GraphicsSettings settings)
            {
                AppliedGraphicsSettings.Apply(settings);
            }
        }
    }
}
