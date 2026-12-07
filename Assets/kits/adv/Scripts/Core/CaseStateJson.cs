using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GameKit.Core;

namespace Adv.Core
{
    // core の StorySaveSlots の data にそのまま入れられるよう、ほかのセーブと同じ 1 行の JSON で書く。
    public static class CaseStateJson
    {
        public const int CurrentVersion = 1;

        public const string VersionKey = "version";
        public const string ChapterIdKey = "chapterId";
        public const string StageIdKey = "stageId";
        public const string PositionKey = "position";
        public const string FlagsKey = "flags";
        public const string EvidenceKey = "evidence";

        private static readonly string[] _keys = { VersionKey, ChapterIdKey, StageIdKey, PositionKey, FlagsKey, EvidenceKey };

        public static IReadOnlyList<string> Keys => _keys;

        public static string ToJson(CaseState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            var builder = new StringBuilder("{");
            Key(builder, VersionKey, true).Append(CurrentVersion.ToString(CultureInfo.InvariantCulture));
            SaveJson.AppendString(Key(builder, ChapterIdKey, false), state.ChapterId);
            SaveJson.AppendString(Key(builder, StageIdKey, false), state.StageId);
            Key(builder, PositionKey, false).Append(state.Position.ToString(CultureInfo.InvariantCulture));

            StoryFlagsJson.Append(Key(builder, FlagsKey, false), state.Flags);
            Key(builder, EvidenceKey, false).Append('[');
            for (var i = 0; i < state.EvidenceIds.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                SaveJson.AppendString(builder, state.EvidenceIds[i]);
            }

            builder.Append(']').Append('}');
            return builder.ToString();
        }

        // 壊れたデータは FormatException で断る。中身が今の事件に合うかは CaseProgress.Restore が確かめる。
        public static CaseState FromJson(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            if (!(SaveJson.Parse(json) is Dictionary<string, object> root))
            {
                throw new FormatException("invalid save data: the root must be an object");
            }

            // 形式が変わっても判別できるよう、版は他の項目より先に確かめる。
            var version = CampaignSaveFields.ReadInt(root, VersionKey);
            if (version != CurrentVersion)
            {
                throw new FormatException(
                    $"unsupported case state version {version.ToString(CultureInfo.InvariantCulture)} (expected {CurrentVersion.ToString(CultureInfo.InvariantCulture)})");
            }

            CampaignSaveFields.RejectUnknownKeys(root, _keys);
            var chapterId = CampaignSaveFields.ReadString(root, ChapterIdKey);
            var stageId = CampaignSaveFields.ReadString(root, StageIdKey);
            var position = CampaignSaveFields.ReadInt(root, PositionKey);
            var flags = StoryFlagsJson.FromParsed(CampaignSaveFields.ReadValue(root, FlagsKey));
            var evidence = CampaignSaveFields.ReadStrings(root, EvidenceKey);
            try
            {
                return new CaseState(chapterId, stageId, position, flags, evidence);
            }
            catch (ArgumentException e)
            {
                throw new FormatException("invalid save data: " + e.Message, e);
            }
        }

        private static StringBuilder Key(StringBuilder builder, string key, bool first)
        {
            if (!first)
            {
                builder.Append(',');
            }

            SaveJson.AppendString(builder, key);
            return builder.Append(':');
        }
    }
}
