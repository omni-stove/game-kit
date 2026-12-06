using System.Collections.Generic;

namespace GameKit.Core
{
    public static class MessageJson
    {
        public const string ResourcePath = "Tuning/message";

        public const string CharactersPerSecondItem = "charactersPerSecond";
        public const string PunctuationPauseSecondsItem = "punctuationPauseSeconds";
        public const string PunctuationItem = "punctuation";
        public const string BacklogCapacityItem = "backlogCapacity";
        public const string AutoWaitSecondsItem = "autoWaitSeconds";
        public const string SkipIntervalSecondsItem = "skipIntervalSeconds";

        private const string _kind = "message JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            CharactersPerSecondItem, PunctuationPauseSecondsItem, PunctuationItem, BacklogCapacityItem, AutoWaitSecondsItem, SkipIntervalSecondsItem,
        };

        public static MessageSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var charactersPerSecond = fields.ReadFloat(CharactersPerSecondItem, TypewriterSpec.DefaultCharactersPerSecond);
                var pauseSeconds = fields.ReadFloat(PunctuationPauseSecondsItem, TypewriterSpec.DefaultPunctuationPauseSeconds);
                var punctuation = fields.ReadString(PunctuationItem, TypewriterSpec.DefaultPunctuation);
                var backlogCapacity = fields.ReadInt(BacklogCapacityItem, MessageSpec.DefaultBacklogCapacity);
                var autoWaitSeconds = fields.ReadFloat(AutoWaitSecondsItem, MessageSpec.DefaultAutoWaitSeconds);
                var skipIntervalSeconds = fields.ReadFloat(SkipIntervalSecondsItem, MessageSpec.DefaultSkipIntervalSeconds);
                return SpecJsonReader.Build(fields, ItemNames, () => new MessageSpec(
                    new TypewriterSpec(charactersPerSecond, pauseSeconds, punctuation), backlogCapacity, autoWaitSeconds, skipIntervalSeconds));
            });
        }
    }
}
