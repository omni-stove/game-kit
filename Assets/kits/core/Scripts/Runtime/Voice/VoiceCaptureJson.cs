using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Runtime
{
    public static class VoiceCaptureJson
    {
        public const string ResourcePath = "Tuning/voice-capture";

        public const string StartLevelItem = "startLevel";
        public const string SilenceSecondsItem = "silenceSeconds";
        public const string MaxSecondsItem = "maxSeconds";
        public const string MinSecondsItem = "minSeconds";
        public const string PreRollSecondsItem = "preRollSeconds";
        public const string MaxQueuedItem = "maxQueued";
        public const string PushToTalkBindingItem = "pushToTalkBinding";

        private const string _kind = "voice capture JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            StartLevelItem, SilenceSecondsItem, MaxSecondsItem, MinSecondsItem, PreRollSecondsItem, MaxQueuedItem, PushToTalkBindingItem,
        };

        public static VoiceCaptureSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var startLevel = fields.ReadFloat(StartLevelItem, VoiceCaptureSpec.DefaultStartLevel);
                var silenceSeconds = fields.ReadFloat(SilenceSecondsItem, VoiceCaptureSpec.DefaultSilenceSeconds);
                var maxSeconds = fields.ReadFloat(MaxSecondsItem, VoiceCaptureSpec.DefaultMaxSeconds);
                var minSeconds = fields.ReadFloat(MinSecondsItem, VoiceCaptureSpec.DefaultMinSeconds);
                var preRollSeconds = fields.ReadFloat(PreRollSecondsItem, VoiceCaptureSpec.DefaultPreRollSeconds);
                var maxQueued = fields.ReadInt(MaxQueuedItem, VoiceCaptureSpec.DefaultMaxQueued);
                var binding = fields.ReadString(PushToTalkBindingItem, VoiceCaptureSpec.DefaultPushToTalkBinding);
                return SpecJsonReader.Build(
                    fields,
                    ItemNames,
                    () => new VoiceCaptureSpec(startLevel, silenceSeconds, maxSeconds, minSeconds, preRollSeconds, maxQueued, binding));
            });
        }
    }
}
