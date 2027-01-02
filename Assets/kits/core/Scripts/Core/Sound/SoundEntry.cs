using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    public sealed class SoundEntry
    {
        public const float DefaultVolume = 1f;

        public const float MaxPitchJitter = 0.5f;

        public const int NoVoiceLimit = 0;

        // 引数名は SoundJson の項目名にそろえ、断った値の項目を ParamName から示せるようにする。
        public SoundEntry(
            string key,
            IReadOnlyList<string> clips = null,
            float volume = DefaultVolume,
            float volumeJitter = 0f,
            float pitchJitter = 0f,
            int maxVoices = NoVoiceLimit,
            float minIntervalSeconds = 0f,
            int priority = 0)
        {
            Key = SpecLists.Id(key, nameof(key));
            Clips = clips == null ? Array.AsReadOnly(new[] { Key }) : SpecLists.UniqueIds(clips, nameof(clips));
            Volume = SpecGuard.Fraction(volume, nameof(volume));
            VolumeJitter = SpecGuard.Fraction(volumeJitter, nameof(volumeJitter));
            if (!(pitchJitter >= 0f && pitchJitter <= MaxPitchJitter))
            {
                throw new ArgumentOutOfRangeException(nameof(pitchJitter), pitchJitter, nameof(pitchJitter) + " must be between 0 and " + MaxPitchJitter.ToString(CultureInfo.InvariantCulture));
            }

            PitchJitter = pitchJitter;
            MaxVoices = SpecGuard.NonNegative(maxVoices, nameof(maxVoices));
            MinIntervalSeconds = SpecGuard.NonNegativeFinite(minIntervalSeconds, nameof(minIntervalSeconds));
            Priority = priority;
        }

        public string Key { get; }

        public IReadOnlyList<string> Clips { get; }

        public float Volume { get; }

        public float VolumeJitter { get; }

        public float PitchJitter { get; }

        public int MaxVoices { get; }

        public float MinIntervalSeconds { get; }

        public int Priority { get; }

        public bool HasVoiceLimit => MaxVoices != NoVoiceLimit;
    }
}
