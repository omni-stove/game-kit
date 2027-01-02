using System.Collections.Generic;

namespace GameKit.Core
{
    public static class MusicDuckJson
    {
        public const string ResourcePath = "Tuning/music-duck";

        public const string DuckedLevelItem = "duckedLevel";
        public const string DuckSecondsItem = "duckSeconds";
        public const string RestoreSecondsItem = "restoreSeconds";
        public const string RestoreDelaySecondsItem = "restoreDelaySeconds";
        public const string SpeechSecondsPerCharacterItem = "speechSecondsPerCharacter";
        public const string SpeechMinSecondsItem = "speechMinSeconds";
        public const string SpeechMaxSecondsItem = "speechMaxSeconds";

        private const string _kind = "music duck JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            DuckedLevelItem,
            DuckSecondsItem,
            RestoreSecondsItem,
            RestoreDelaySecondsItem,
            SpeechSecondsPerCharacterItem,
            SpeechMinSecondsItem,
            SpeechMaxSecondsItem,
        };

        public static MusicDuckSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields => SpecJsonReader.Build(fields, ItemNames, () => new MusicDuckSpec(
                fields.ReadFloat(DuckedLevelItem, MusicDuckSpec.DefaultDuckedLevel),
                fields.ReadFloat(DuckSecondsItem, MusicDuckSpec.DefaultDuckSeconds),
                fields.ReadFloat(RestoreSecondsItem, MusicDuckSpec.DefaultRestoreSeconds),
                fields.ReadFloat(RestoreDelaySecondsItem, MusicDuckSpec.DefaultRestoreDelaySeconds),
                fields.ReadFloat(SpeechSecondsPerCharacterItem, MusicDuckSpec.DefaultSpeechSecondsPerCharacter),
                fields.ReadFloat(SpeechMinSecondsItem, MusicDuckSpec.DefaultSpeechMinSeconds),
                fields.ReadFloat(SpeechMaxSecondsItem, MusicDuckSpec.DefaultSpeechMaxSeconds))));
        }
    }
}
