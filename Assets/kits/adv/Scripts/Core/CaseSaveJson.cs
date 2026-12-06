using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GameKit.Core;

namespace Adv.Core
{
    // StorySaveSlots の data に入れる 1 行の JSON。
    // 進み具合と既読を入れ子のオブジェクトでなくそれぞれの JSON の文字列で包むのは、CaseStateJson と StoryReadLog が
    // 自分の文字列を読む口しか持たず、読み直しのために書き戻す手間と食い違いを生まないため。
    public static class CaseSaveJson
    {
        public const int CurrentVersion = 1;

        public const string VersionKey = "version";
        public const string CaseKey = "case";
        public const string ReadKey = "read";

        private static readonly string[] _keys = { VersionKey, CaseKey, ReadKey };

        public static IReadOnlyList<string> Keys => _keys;

        public static string ToJson(CaseState state, StoryReadLog readLog)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (readLog == null)
            {
                throw new ArgumentNullException(nameof(readLog));
            }

            var builder = new StringBuilder("{");
            SaveJson.AppendString(builder, VersionKey);
            builder.Append(':').Append(CurrentVersion.ToString(CultureInfo.InvariantCulture)).Append(',');
            SaveJson.AppendString(builder, CaseKey);
            SaveJson.AppendString(builder.Append(':'), CaseStateJson.ToJson(state));
            builder.Append(',');
            SaveJson.AppendString(builder, ReadKey);
            SaveJson.AppendString(builder.Append(':'), readLog.ToJson());
            return builder.Append('}').ToString();
        }

        // 壊れたデータは FormatException で断る。中身が今の事件に合うかは CaseProgress.Restore が確かめる。
        public static CaseSave FromJson(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            if (!(SaveJson.Parse(json) is Dictionary<string, object> root))
            {
                throw new FormatException("invalid save data: the root must be an object");
            }

            var version = CampaignSaveFields.ReadInt(root, VersionKey);
            if (version != CurrentVersion)
            {
                throw new FormatException(
                    $"unsupported case save version {version.ToString(CultureInfo.InvariantCulture)} (expected {CurrentVersion.ToString(CultureInfo.InvariantCulture)})");
            }

            CampaignSaveFields.RejectUnknownKeys(root, _keys);
            var state = CaseStateJson.FromJson(CampaignSaveFields.ReadString(root, CaseKey));
            var readLog = StoryReadLog.FromJson(CampaignSaveFields.ReadString(root, ReadKey));
            return new CaseSave(state, readLog);
        }
    }
}
