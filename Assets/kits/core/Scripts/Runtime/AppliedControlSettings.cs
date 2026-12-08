using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    public static class AppliedControlSettings
    {
        public const string LogTag = ControlSettingsLog.Tag;

        // ドメインの再読み込みを切っているので、Play の開始時に ResetOnPlay で戻す。
        // _options は戻さない。ゲームが AfterAssembliesLoaded やエディターの読み込み時に渡した値を、Play のたびに消さないため。
        private static AppliedControlSettingsOptions _options = AppliedControlSettingsOptions.Default;
        private static ControlSettings _current;

        public static event Action<ControlSettings> Changed;

        public static ISettingsSink Sink { get; } = new AppliedSink();

        public static AppliedControlSettingsOptions Options => _options;

        public static ControlSettings Current
        {
            get
            {
                if (_current == null)
                {
                    Apply(new ControlSettingsStore(game: _options.Game, defaults: _options.Defaults).Load());
                }

                return _current;
            }
        }

        // 最初に設定を読む BeforeSceneLoad より前 (AfterAssembliesLoaded まで) に呼ぶ。
        public static void Configure(AppliedControlSettingsOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            // 形式を渡す前に読んだ設定はゲームの値を持たず、そのまま保存するとゲームの値が初期値で上書きされるので、次に読むときに読み直す。
            // 既定値が変わったときも、前の範囲と既定値で読んだ設定を使い続けないよう読み直す。
            if (!ReferenceEquals(options.Game, _options.Game) || !ReferenceEquals(options.Defaults, _options.Defaults))
            {
                _current = null;
            }

            _options = options;
        }

        public static void Apply(ControlSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            var previous = _current;
            _current = settings;
            ApplyGame(settings);
            if (settings.Equals(previous))
            {
                return;
            }

            var handlers = Changed;
            if (handlers == null)
            {
                return;
            }

            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<ControlSettings>)handler)(settings);
                }
                catch (Exception e)
                {
                    Debug.LogError(ControlSettingsLog.HandlerThrew(e.Message));
                    Debug.LogException(e);
                }
            }
        }

        private static void ApplyGame(ControlSettings settings)
        {
            var apply = _options.Apply;
            if (apply == null)
            {
                return;
            }

            try
            {
                apply(settings);
            }
            catch (Exception e)
            {
                // 設定はもう Current に入っているので、ゲームの演出が入らなくても Changed の購読者には知らせる。
                Debug.LogError(ControlSettingsLog.ApplyHookThrew(e.Message));
                Debug.LogException(e);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            _current = null;
            Changed = null;
        }

        // メニューで設定画面を開く前から、保存した設定で動かす。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void LoadOnPlay()
        {
            _ = Current;
        }

        private sealed class AppliedSink : ISettingsSink
        {
            public ControlSettings Current => AppliedControlSettings.Current;

            public void Apply(ControlSettings settings)
            {
                AppliedControlSettings.Apply(settings);
            }
        }
    }
}
