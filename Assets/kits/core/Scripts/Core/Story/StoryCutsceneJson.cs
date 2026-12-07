using System.Collections.Generic;

namespace GameKit.Core
{
    public static class StoryCutsceneJson
    {
        public const string ResourcePath = "Tuning/story-cutscene";

        public const string LocksInputItem = "locksInput";
        public const string TimeScaleReasonItem = "timeScaleReason";
        public const string EventSkippableItem = "eventSkippable";

        private const string _kind = "story cutscene JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { LocksInputItem, TimeScaleReasonItem, EventSkippableItem };

        public static StoryCutsceneSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var locksInput = fields.ReadBool(LocksInputItem, StoryCutsceneSpec.DefaultLocksInput);
                var timeScaleReason = fields.ReadString(TimeScaleReasonItem, StoryCutsceneSpec.DefaultTimeScaleReason);
                var eventSkippable = fields.ReadBool(EventSkippableItem, StoryCutsceneSpec.DefaultEventSkippable);
                return SpecJsonReader.Build(fields, ItemNames, () => new StoryCutsceneSpec(locksInput, timeScaleReason, eventSkippable));
            });
        }
    }
}
