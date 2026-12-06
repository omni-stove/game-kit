using System.Collections.Generic;

namespace GameKit.Core
{
    public static class VoiceLlmRelayJson
    {
        public const string ResourcePath = "Tuning/voice-llm";

        public const string EnabledItem = "enabled";
        public const string EndpointItem = "endpoint";
        public const string TimeoutSecondsItem = "timeoutSeconds";

        private const string _kind = "voice LLM relay JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { EnabledItem, EndpointItem, TimeoutSecondsItem };

        public static VoiceLlmRelaySpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var enabled = fields.ReadBool(EnabledItem, VoiceLlmRelaySpec.DefaultEnabled);
                var endpoint = fields.ReadString(EndpointItem, VoiceLlmRelaySpec.DefaultEndpoint);
                var timeoutSeconds = fields.ReadFloat(TimeoutSecondsItem, VoiceLlmRelaySpec.DefaultTimeoutSeconds);
                return SpecJsonReader.Build(fields, ItemNames, () => new VoiceLlmRelaySpec(enabled, endpoint, timeoutSeconds));
            });
        }
    }
}
