using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // AudioListener や AudioMixer には書かない。書くのは VolumeApplier だけにし、二か所が同じ出力を上書きし合わないようにする。
    public static class AppliedVolumeSettings
    {
        // ドメインの再読み込みを切っているので、Play の開始時に ResetOnPlay で戻す。
        private static VolumeSettings _current;

        public static event Action<VolumeSettings> Changed;

        public static IVolumeSettingsSink Sink { get; } = new AppliedSink();

        public static VolumeSettings Current
        {
            get
            {
                if (_current == null)
                {
                    Apply(new VolumeSettingsStore().Load());
                }

                return _current;
            }
        }

        public static void Apply(VolumeSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            var previous = _current;
            _current = settings;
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
                    ((Action<VolumeSettings>)handler)(settings);
                }
                catch (Exception e)
                {
                    Debug.LogError(VolumeSettingsLog.HandlerThrew(e.Message));
                    Debug.LogException(e);
                }
            }
        }

        // AudioMixer のグループへ出す音には VolumeApplier がグループの音量をかけるので、1 を返して二重に下げない。
        // 全体の音量は VolumeApplier が AudioListener か AudioMixer にかけるので、音源ごとには掛けさせない。
        public static float LevelFor(AudioSource source, VolumeChannel channel)
        {
            if (channel == VolumeChannel.Master)
            {
                throw new ArgumentOutOfRangeException(nameof(channel), channel, "the master volume is applied by VolumeApplier");
            }

            if (source != null && source.outputAudioMixerGroup != null)
            {
                return 1f;
            }

            return Current.Level(channel);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            _current = null;
            Changed = null;
        }

        private sealed class AppliedSink : IVolumeSettingsSink
        {
            public VolumeSettings Current => AppliedVolumeSettings.Current;

            public void Apply(VolumeSettings settings)
            {
                AppliedVolumeSettings.Apply(settings);
            }
        }
    }
}
