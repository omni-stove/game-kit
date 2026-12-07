using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public static class ReplayJson
    {
        public const string ResourcePath = "Tuning/replay";

        public const string FreeSpeedItem = "freeSpeed";

        public const string MaxReplaysItem = "maxReplays";

        public const string KillCamSpeedItem = "killCamSpeed";

        private const string _kind = "replay JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            FreeSpeedItem,
            MaxReplaysItem,
            KillCamSpeedItem,
        };

        public static ReplaySpec Parse(string text, string sourceName)
        {
            var source = ServerDataJson.SourceOf(sourceName, _kind);
            try
            {
                var fields = new ServerDataJson.Fields(source, _kind, ServerDataJson.ParseDocument(text, source, _kind), string.Empty, ItemNames);
                try
                {
                    return new ReplaySpec(
                        fields.ReadFloat(FreeSpeedItem, ReplaySpec.DefaultFreeSpeed),
                        fields.ReadInt(MaxReplaysItem, ReplaySpec.DefaultMaxReplays),
                        fields.ReadFloat(KillCamSpeedItem, ReplaySpec.DefaultKillCamSpeed));
                }
                catch (ArgumentException e)
                {
                    throw fields.Rejected(ItemOf(e.ParamName), e.Message, e);
                }
            }
            catch (ServerDataJsonException e)
            {
                // KitTuning は TuningJsonException だけを「読めないので既定値で続ける」と扱う。
                var inner = e.InnerException is ArgumentException rejected ? (Exception)rejected : e;
                throw new TuningJsonException(e.SourceName, e.Item, e.Message, inner);
            }
        }

        private static string ItemOf(string paramName)
        {
            foreach (var item in ItemNames)
            {
                if (string.Equals(item, paramName, StringComparison.Ordinal))
                {
                    return item;
                }
            }

            return null;
        }
    }
}
