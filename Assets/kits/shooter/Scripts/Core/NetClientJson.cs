using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Shooter.Core
{
    public static class NetClientJson
    {
        public const string ResourcePath = "Tuning/net-client";

        public const string ChatCapacityItem = "chatCapacity";

        public const string NetStatsIntervalSecondsItem = "netStatsIntervalSeconds";

        public const string PredictedEndDistanceItem = "predictedEndDistance";

        private const string _kind = "net client JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            ChatCapacityItem,
            NetStatsIntervalSecondsItem,
            PredictedEndDistanceItem,
        };

        public static NetClientSpec Parse(string text, string sourceName)
        {
            var source = ServerDataJson.SourceOf(sourceName, _kind);
            try
            {
                var fields = new ServerDataJson.Fields(source, _kind, ServerDataJson.ParseDocument(text, source, _kind), string.Empty, ItemNames);
                var chatCapacity = fields.ReadInt(ChatCapacityItem, NetClientSpec.DefaultChatCapacity);
                var netStatsIntervalSeconds = fields.ReadFloat(NetStatsIntervalSecondsItem, NetClientSpec.DefaultNetStatsIntervalSeconds);
                var predictedEndDistance = fields.ReadFloat(PredictedEndDistanceItem, NetClientSpec.DefaultPredictedEndDistance);
                try
                {
                    return new NetClientSpec(chatCapacity, netStatsIntervalSeconds, predictedEndDistance);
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
