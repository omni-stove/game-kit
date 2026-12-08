using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GameKit.Core
{
    public static class LobbySearchJson
    {
        public const string ResourcePath = "Tuning/lobby-search";

        public const string FileName = "lobby-search.json";

        public const string QuickMatchIntervalSecondsItem = "quickMatchIntervalSeconds";

        public const string QuickMatchTimeoutSecondsItem = "quickMatchTimeoutSeconds";

        public const string JoinCodeTimeoutSecondsItem = "joinCodeTimeoutSeconds";

        public const string ServerBrowserTimeoutSecondsItem = "serverBrowserTimeoutSeconds";

        public const string MaxSearchResultsItem = "maxSearchResults";

        public const string MaxBrowserResultsItem = "maxBrowserResults";

        public const string ServerPingTimeoutSecondsItem = "serverPingTimeoutSeconds";

        private const string _kind = "lobby search JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            QuickMatchIntervalSecondsItem,
            QuickMatchTimeoutSecondsItem,
            JoinCodeTimeoutSecondsItem,
            ServerBrowserTimeoutSecondsItem,
            MaxSearchResultsItem,
            MaxBrowserResultsItem,
            ServerPingTimeoutSecondsItem,
        };

        public static LobbySearchSpec Parse(string text, string sourceName)
        {
            return Parse(text, sourceName, LobbySearchSpec.Default);
        }

        // 書いていない項目をキットの既定値で埋められるよう、既定値を受け取る口を持つ。
        public static LobbySearchSpec Parse(string text, string sourceName, LobbySearchSpec defaults)
        {
            if (defaults == null)
            {
                throw new ArgumentNullException(nameof(defaults));
            }

            var source = ServerDataJson.SourceOf(sourceName, _kind);
            try
            {
                var fields = new ServerDataJson.Fields(source, _kind, ServerDataJson.ParseDocument(text, source, _kind), string.Empty, ItemNames);
                try
                {
                    return new LobbySearchSpec(
                        fields.ReadFloat(QuickMatchIntervalSecondsItem, defaults.QuickMatchIntervalSeconds),
                        fields.ReadFloat(QuickMatchTimeoutSecondsItem, defaults.QuickMatchTimeoutSeconds),
                        fields.ReadFloat(JoinCodeTimeoutSecondsItem, defaults.JoinCodeTimeoutSeconds),
                        fields.ReadFloat(ServerBrowserTimeoutSecondsItem, defaults.ServerBrowserTimeoutSeconds),
                        fields.ReadInt(MaxSearchResultsItem, defaults.MaxSearchResults),
                        fields.ReadInt(MaxBrowserResultsItem, defaults.MaxBrowserResults),
                        fields.ReadFloat(ServerPingTimeoutSecondsItem, defaults.ServerPingTimeoutSeconds));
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

        public static string Write(LobbySearchSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            var builder = new StringBuilder();
            builder.Append("{\n");
            AppendSeconds(builder, QuickMatchIntervalSecondsItem, spec.QuickMatchIntervalSeconds, true);
            AppendSeconds(builder, QuickMatchTimeoutSecondsItem, spec.QuickMatchTimeoutSeconds, true);
            AppendSeconds(builder, JoinCodeTimeoutSecondsItem, spec.JoinCodeTimeoutSeconds, true);
            AppendSeconds(builder, ServerBrowserTimeoutSecondsItem, spec.ServerBrowserTimeoutSeconds, true);
            AppendCount(builder, MaxSearchResultsItem, spec.MaxSearchResults, true);
            AppendCount(builder, MaxBrowserResultsItem, spec.MaxBrowserResults, true);
            AppendSeconds(builder, ServerPingTimeoutSecondsItem, spec.ServerPingTimeoutSeconds, false);
            builder.Append("}\n");
            return builder.ToString();
        }

        private static void AppendSeconds(StringBuilder builder, string item, float seconds, bool more)
        {
            AppendValue(builder, item, seconds.ToString("R", CultureInfo.InvariantCulture), more);
        }

        private static void AppendCount(StringBuilder builder, string item, int count, bool more)
        {
            AppendValue(builder, item, count.ToString(CultureInfo.InvariantCulture), more);
        }

        private static void AppendValue(StringBuilder builder, string item, string value, bool more)
        {
            builder.Append("  \"").Append(item).Append("\": ").Append(value);
            builder.Append(more ? ",\n" : "\n");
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
