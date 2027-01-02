using System.Collections.Generic;

namespace GameKit.Core
{
    public static class SoundJson
    {
        public const string ResourcePath = "Tuning/sounds";

        public const string MaxVoicesItem = "maxVoices";
        public const string SoundsItem = "sounds";

        public const string KeyItem = "key";
        public const string ClipsItem = "clips";
        public const string VolumeItem = "volume";
        public const string VolumeJitterItem = "volumeJitter";
        public const string PitchJitterItem = "pitchJitter";
        public const string MinIntervalSecondsItem = "minIntervalSeconds";
        public const string PriorityItem = "priority";

        private const string _kind = "sound JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { MaxVoicesItem, SoundsItem };

        public static IReadOnlyList<string> SoundItemNames { get; } = new[]
        {
            KeyItem, ClipsItem, VolumeItem, VolumeJitterItem, PitchJitterItem, MaxVoicesItem, MinIntervalSecondsItem, PriorityItem,
        };

        public static SoundSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var maxVoices = fields.ReadInt(MaxVoicesItem, SoundSpec.DefaultMaxVoices);
                var sounds = SpecJsonReader.ReadUniqueList(
                    fields, SoundsItem, KeyItem, SoundItemNames, ReadSound, e => e.Key, "sound", MissingList.Empty);
                return SpecJsonReader.Build(fields, ItemNames, () => new SoundSpec(maxVoices, sounds));
            });
        }

        private static SoundEntry ReadSound(ServerDataJson.Fields entry)
        {
            var key = SpecJsonReader.RequireText(entry, KeyItem);
            var clips = SpecJsonReader.ReadStrings(entry, ClipsItem);
            var volume = entry.ReadFloat(VolumeItem, SoundEntry.DefaultVolume);
            var volumeJitter = entry.ReadFloat(VolumeJitterItem, 0f);
            var pitchJitter = entry.ReadFloat(PitchJitterItem, 0f);
            var maxVoices = entry.ReadInt(MaxVoicesItem, SoundEntry.NoVoiceLimit);
            var minIntervalSeconds = entry.ReadFloat(MinIntervalSecondsItem, 0f);
            var priority = entry.ReadInt(PriorityItem, 0);
            return new SoundEntry(key, clips, volume, volumeJitter, pitchJitter, maxVoices, minIntervalSeconds, priority);
        }
    }
}
