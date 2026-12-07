using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace GameKit.Runtime
{
    // 分類ごとのグループと公開パラメーターの名前はゲームの AudioMixer が決めるので、キットは名前を欄で受け取り、決め打ちしない。
    [DisallowMultipleComponent]
    public sealed class VolumeApplier : MonoBehaviour
    {
        public const string DefaultMasterParameter = "MasterVolume";

        public const string DefaultEffectsParameter = "EffectsVolume";

        public const string DefaultMusicParameter = "MusicVolume";

        public const string DefaultVoiceParameter = "VoiceVolume";

        [SerializeField, Tooltip("音量をかける AudioMixer。空なら全体の音量だけを AudioListener.volume にかける")]
        private AudioMixer _mixer;

        [SerializeField, Tooltip("全体の音量を dB で受ける公開パラメーターの名前。空ならかけない")]
        private string _masterParameter = DefaultMasterParameter;

        [SerializeField, Tooltip("効果音の音量を dB で受ける公開パラメーターの名前。空ならかけない")]
        private string _effectsParameter = DefaultEffectsParameter;

        [SerializeField, Tooltip("BGM の音量を dB で受ける公開パラメーターの名前。空ならかけない")]
        private string _musicParameter = DefaultMusicParameter;

        [SerializeField, Tooltip("ボイスの音量を dB で受ける公開パラメーターの名前。空ならかけない")]
        private string _voiceParameter = DefaultVoiceParameter;

        // 設定を変えるたびに同じ警告を出し続けないよう、知らせたパラメーターを覚えておく。
        private readonly HashSet<string> _reported = new HashSet<string>(StringComparer.Ordinal);

        // 破棄された AudioMixer も空とみなすため、Unity の == null で比べて null にそろえる。
        public AudioMixer Mixer
        {
            get => _mixer != null ? _mixer : null;
            set
            {
                _mixer = value;
                _reported.Clear();
            }
        }

        public bool HasMixer => _mixer != null;

        public VolumeSettings Current { get; private set; }

        public string ParameterOf(VolumeChannel channel)
        {
            switch (channel)
            {
                case VolumeChannel.Master:
                    return _masterParameter ?? string.Empty;
                case VolumeChannel.Effects:
                    return _effectsParameter ?? string.Empty;
                case VolumeChannel.Music:
                    return _musicParameter ?? string.Empty;
                case VolumeChannel.Voice:
                    return _voiceParameter ?? string.Empty;
                default:
                    throw new ArgumentOutOfRangeException(nameof(channel), channel, "unknown volume channel");
            }
        }

        public void SetParameter(VolumeChannel channel, string parameter)
        {
            var name = parameter ?? string.Empty;
            switch (channel)
            {
                case VolumeChannel.Master:
                    _masterParameter = name;
                    break;
                case VolumeChannel.Effects:
                    _effectsParameter = name;
                    break;
                case VolumeChannel.Music:
                    _musicParameter = name;
                    break;
                case VolumeChannel.Voice:
                    _voiceParameter = name;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(channel), channel, "unknown volume channel");
            }

            _reported.Remove(name);
        }

        public void Apply(VolumeSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            Push(settings);

            // 音源ごとに分類の音量を掛ける側 (AppliedVolumeSettings.LevelFor) も、ここで入れた値で鳴らす。
            AppliedVolumeSettings.Apply(settings);
        }

        public VolumeSettings ApplySaved(VolumeSettingsStore store)
        {
            if (store == null)
            {
                throw new ArgumentNullException(nameof(store));
            }

            var settings = store.Load();
            Apply(settings);
            return settings;
        }

        private void OnEnable()
        {
            AppliedVolumeSettings.Changed += Push;
            Push(AppliedVolumeSettings.Current);
        }

        private void OnDisable()
        {
            AppliedVolumeSettings.Changed -= Push;
        }

        private void Push(VolumeSettings settings)
        {
            Current = settings;
            var mixer = Mixer;
            if (mixer == null)
            {
                // AudioMixer が無いと分類ごとに音を分けられないので、全体の音量だけを聞く側にかける。
                AudioListener.volume = settings.Level(VolumeChannel.Master);
                return;
            }

            // AudioMixer が全体の音量を受けるので、前に AudioMixer 無しで書いた聞く側の音量を戻し、二重に下げない。
            AudioListener.volume = 1f;

            foreach (var channel in VolumeSettings.Channels)
            {
                var parameter = ParameterOf(channel);
                if (parameter.Length == 0)
                {
                    continue;
                }

                // 1 つの分類が入らなくても、ほかの分類の音量は入れたいので止めない。
                if (!mixer.SetFloat(parameter, settings.Decibels(channel)) && _reported.Add(parameter))
                {
                    Debug.LogWarning(VolumeSettingsLog.ParameterNotExposed(mixer.name, parameter, channel), this);
                }
            }
        }
    }
}
