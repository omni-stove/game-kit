using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GameKit.Core
{
    public static class PartyJson
    {
        public const string ResourcePath = "Tuning/party";

        public const string FileName = "party.json";

        public const string MaxMembersItem = "maxMembers";

        public const string PollIntervalSecondsItem = "pollIntervalSeconds";

        public const string BucketPrefixItem = "bucketPrefix";

        private const string _kind = "party JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            MaxMembersItem,
            PollIntervalSecondsItem,
            BucketPrefixItem,
        };

        public static PartySpec Parse(string text, string sourceName)
        {
            return Parse(text, sourceName, PartySpec.Default);
        }

        // 書いていない項目をキットの既定値で埋められるよう、既定値を受け取る口を持つ。
        public static PartySpec Parse(string text, string sourceName, PartySpec defaults)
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
                    return new PartySpec(
                        fields.ReadInt(MaxMembersItem, defaults.MaxMembers),
                        fields.ReadFloat(PollIntervalSecondsItem, defaults.PollIntervalSeconds),
                        fields.ReadString(BucketPrefixItem, defaults.BucketPrefix));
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

        // 接頭辞は PartySpec が JSON の文字列で書き換えの要らない文字に絞っているので、エスケープせずに書く。
        public static string Write(PartySpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            var builder = new StringBuilder();
            builder.Append("{\n");
            builder.Append("  \"").Append(MaxMembersItem).Append("\": ").Append(spec.MaxMembers.ToString(CultureInfo.InvariantCulture)).Append(",\n");
            builder.Append("  \"").Append(PollIntervalSecondsItem).Append("\": ").Append(spec.PollIntervalSeconds.ToString("R", CultureInfo.InvariantCulture)).Append(",\n");
            builder.Append("  \"").Append(BucketPrefixItem).Append("\": \"").Append(spec.BucketPrefix).Append("\"\n");
            builder.Append("}\n");
            return builder.ToString();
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
