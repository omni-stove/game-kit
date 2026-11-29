using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace GameKit.Core
{
    // 音量は 0〜1 の小数でなく 0〜100 の整数 (%) で保存する。ControlSettings と同じ読み方 (ControlSettingsJson.ReadAmount) で、範囲外を近い端に直すため。
    // 全体の音量を分類ごとの音量に掛けないのは、AudioMixer では分類のグループが全体のグループの下にあり、掛けると二重に下がるため。
    public sealed class VolumeSettings : IEquatable<VolumeSettings>
    {
        public const int CurrentVersion = 1;

        public const int OldestReadableVersion = 1;

        public const int DefaultVolumePercent = 100;

        // AudioMixer の音量のパラメーターが取れる幅。-80 dB で聞こえなくなる。
        public const float MinDecibels = -80f;

        public const float MaxDecibels = 20f;

        private const string _versionKey = "version";

        // Default より前に置くのは、静的な初期化が書いた順に走り、後ろに置くと Default が空の表で作られるため。
        private static readonly VolumeChannel[] _channels =
        {
            VolumeChannel.Master,
            VolumeChannel.Effects,
            VolumeChannel.Music,
            VolumeChannel.Voice,
        };

        private static readonly string[] _volumeKeys = { "masterVolume", "effectsVolume", "musicVolume", "voiceVolume" };

        private static readonly string[] _mutedKeys = { "masterMuted", "effectsMuted", "musicMuted", "voiceMuted" };

        public static ControlValueRange VolumeRange { get; } = new ControlValueRange(0, 100, DefaultVolumePercent);

        public static VolumeSettings Default { get; } = new VolumeSettings(DefaultVolumes(), new bool[_channels.Length]);

        private readonly int[] _volumes;

        private readonly bool[] _muted;

        private VolumeSettings(int[] volumes, bool[] muted)
        {
            _volumes = volumes;
            _muted = muted;
        }

        public static IReadOnlyList<VolumeChannel> Channels { get; } = new ReadOnlyCollection<VolumeChannel>(_channels);

        public float MasterVolume => Volume(VolumeChannel.Master);

        public float EffectsVolume => Volume(VolumeChannel.Effects);

        public float MusicVolume => Volume(VolumeChannel.Music);

        public float VoiceVolume => Volume(VolumeChannel.Voice);

        // 0 は -80 dB より小さい音にならないので MinDecibels にする。0〜1 を超える値も AudioMixer の幅に収める。
        public static float ToDecibels(float volume)
        {
            if (float.IsNaN(volume) || volume <= 0f)
            {
                return MinDecibels;
            }

            var decibels = 20.0 * Math.Log10(volume);
            return (float)Math.Max(MinDecibels, Math.Min(MaxDecibels, decibels));
        }

        public int VolumePercent(VolumeChannel channel)
        {
            return _volumes[IndexOf(channel)];
        }

        public float Volume(VolumeChannel channel)
        {
            return VolumePercent(channel) / 100f;
        }

        public bool IsMuted(VolumeChannel channel)
        {
            return _muted[IndexOf(channel)];
        }

        // Volume を書き換えずにミュートを別に持つのは、ミュートを外したときにプレイヤーが選んだ音量へ戻せるようにするため。
        public float Level(VolumeChannel channel)
        {
            var index = IndexOf(channel);
            return _muted[index] ? 0f : _volumes[index] / 100f;
        }

        public float Decibels(VolumeChannel channel)
        {
            return ToDecibels(Level(channel));
        }

        public VolumeSettings WithVolume(VolumeChannel channel, int percent)
        {
            var index = IndexOf(channel);
            if (!VolumeRange.Contains(percent))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(percent),
                    percent,
                    $"{_volumeKeys[index]} must be between {Format(VolumeRange.Min)} and {Format(VolumeRange.Max)}");
            }

            if (_volumes[index] == percent)
            {
                return this;
            }

            var volumes = (int[])_volumes.Clone();
            volumes[index] = percent;
            return new VolumeSettings(volumes, _muted);
        }

        public VolumeSettings WithMuted(VolumeChannel channel, bool muted)
        {
            var index = IndexOf(channel);
            if (_muted[index] == muted)
            {
                return this;
            }

            var flags = (bool[])_muted.Clone();
            flags[index] = muted;
            return new VolumeSettings(_volumes, flags);
        }

        public string ToJson()
        {
            var builder = new StringBuilder();
            builder.Append('{');
            ControlSettingsJson.AppendAmount(builder, _versionKey, CurrentVersion);
            for (var i = 0; i < _channels.Length; i++)
            {
                builder.Append(',');
                ControlSettingsJson.AppendAmount(builder, _volumeKeys[i], _volumes[i]);
                builder.Append(',');
                ControlSettingsJson.AppendFlag(builder, _mutedKeys[i], _muted[i]);
            }

            builder.Append('}');
            return builder.ToString();
        }

        public static VolumeSettings FromJson(string json, out IReadOnlyList<string> problems)
        {
            return FromJson(json, Default, out problems);
        }

        // 欠けた値や読めない値は、保存した後でゲームが変えた既定値で埋めるよう、呼ぶ側の既定値 (データから読んだもの) で埋める。
        public static VolumeSettings FromJson(string json, VolumeSettings defaults, out IReadOnlyList<string> problems)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            if (defaults == null)
            {
                throw new ArgumentNullException(nameof(defaults));
            }

            var found = new List<string>();
            problems = new ReadOnlyCollection<string>(found);

            object parsed;
            try
            {
                parsed = SaveJson.Parse(json);
            }
            catch (FormatException e)
            {
                found.Add("not valid JSON: " + e.Message);
                return defaults;
            }

            if (!(parsed is Dictionary<string, object> root))
            {
                found.Add("the root must be an object");
                return defaults;
            }

            // 形式が変わったときに古い解釈で読み違えないよう、読めるバージョンでなければ中身は見ない。
            if (!root.TryGetValue(_versionKey, out var versionValue))
            {
                found.Add($"missing '{_versionKey}'");
                return defaults;
            }

            if (!(versionValue is long version) || version < OldestReadableVersion || version > CurrentVersion)
            {
                found.Add(
                    $"unsupported version {ControlSettingsJson.Describe(versionValue)} (expected {Format(OldestReadableVersion)} to {Format(CurrentVersion)})");
                return defaults;
            }

            ControlSettingsJson.ReportUnknownKeys(root, IsKnownKey, string.Empty, found);

            var volumes = new int[_channels.Length];
            var muted = new bool[_channels.Length];
            for (var i = 0; i < _channels.Length; i++)
            {
                volumes[i] = ControlSettingsJson.ReadAmount(root, _volumeKeys[i], string.Empty, VolumeRange, defaults._volumes[i], found);
                muted[i] = ControlSettingsJson.ReadFlag(root, _mutedKeys[i], string.Empty, defaults._muted[i], found);
            }

            return new VolumeSettings(volumes, muted);
        }

        public bool Equals(VolumeSettings other)
        {
            if (other is null)
            {
                return false;
            }

            for (var i = 0; i < _channels.Length; i++)
            {
                if (_volumes[i] != other._volumes[i] || _muted[i] != other._muted[i])
                {
                    return false;
                }
            }

            return true;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as VolumeSettings);
        }

        public override int GetHashCode()
        {
            var hash = 0;
            for (var i = 0; i < _channels.Length; i++)
            {
                hash = unchecked((hash * 31) + _volumes[i]);
                hash = unchecked((hash * 31) + (_muted[i] ? 1 : 0));
            }

            return hash;
        }

        public override string ToString()
        {
            return ToJson();
        }

        private static bool IsKnownKey(string key)
        {
            return key == _versionKey || Array.IndexOf(_volumeKeys, key) >= 0 || Array.IndexOf(_mutedKeys, key) >= 0;
        }

        private static int[] DefaultVolumes()
        {
            var volumes = new int[_channels.Length];
            for (var i = 0; i < volumes.Length; i++)
            {
                volumes[i] = DefaultVolumePercent;
            }

            return volumes;
        }

        private static int IndexOf(VolumeChannel channel)
        {
            var index = Array.IndexOf(_channels, channel);
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(channel), channel, "unknown volume channel");
            }

            return index;
        }

        private static string Format(long number)
        {
            return ControlSettingsJson.Format(number);
        }
    }
}
