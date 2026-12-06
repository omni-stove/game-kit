using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GameKit.Core
{
    public static class StorySaveSlotJson
    {
        public const string ResourcePath = "Tuning/story-save-slots";

        public const string SlotCountItem = "slotCount";
        public const string SlotPrefixItem = "slotPrefix";

        public const int CurrentVersion = 1;

        public const string VersionKey = "version";
        public const string SavedAtUtcKey = "savedAtUtc";
        public const string ChapterIdKey = "chapterId";
        public const string DataKey = "data";

        // ゲームのデータの形はキットが知らないので、JsonParser の既定より深い入れ子まで受け付ける。
        public const int MaxDataDepth = 64;

        private const string _kind = "story save slot JSON";

        private static readonly string[] _keys = { VersionKey, SavedAtUtcKey, ChapterIdKey, DataKey };

        public static IReadOnlyList<string> ItemNames { get; } = new[] { SlotCountItem, SlotPrefixItem };

        public static IReadOnlyList<string> Keys => _keys;

        public static StorySaveSlotSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var slotCount = fields.ReadInt(SlotCountItem, StorySaveSlotSpec.DefaultSlotCount);
                var slotPrefix = fields.ReadString(SlotPrefixItem, StorySaveSlotSpec.DefaultSlotPrefix);
                return SpecJsonReader.Build(fields, ItemNames, () => new StorySaveSlotSpec(slotCount, slotPrefix));
            });
        }

        // ゲームの JSON を入れ子のオブジェクトでなく文字列で包むのは、SaveJson が整数しか読めず、小数を持つゲームのデータで見出しまで読めなくなるのを避けるため。
        public static string ToJson(StorySaveSlotHeader header, string data)
        {
            if (header == null)
            {
                throw new ArgumentNullException(nameof(header));
            }

            CheckData(data, nameof(data));
            var builder = new StringBuilder();
            var writer = new CampaignSaveWriter(builder);
            writer.Int(VersionKey, CurrentVersion);
            writer.String(SavedAtUtcKey, header.SavedAtUtc.ToString(SaveSlotInfoJson.SavedAtFormat, CultureInfo.InvariantCulture));
            writer.String(ChapterIdKey, header.ChapterId);
            writer.String(DataKey, data);
            writer.Finish();
            return builder.ToString();
        }

        // 壊れたデータは FormatException で断る。
        public static StorySaveSlotHeader FromJson(string json, out string data)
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
                    $"unsupported story save version {version.ToString(CultureInfo.InvariantCulture)} (expected {CurrentVersion.ToString(CultureInfo.InvariantCulture)})");
            }

            CampaignSaveFields.RejectUnknownKeys(root, _keys);
            var savedAtText = CampaignSaveFields.ReadString(root, SavedAtUtcKey);
            if (!DateTime.TryParseExact(
                    savedAtText,
                    SaveSlotInfoJson.SavedAtFormat,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out var savedAtUtc))
            {
                throw new FormatException($"invalid save data: '{SavedAtUtcKey}' must be a UTC time like 2026-01-02T03:04:05.0000000Z");
            }

            var chapterId = CampaignSaveFields.ReadString(root, ChapterIdKey);
            var text = CampaignSaveFields.ReadString(root, DataKey);
            try
            {
                CheckData(text, DataKey);
                data = text;
                return new StorySaveSlotHeader(savedAtUtc, chapterId);
            }
            catch (ArgumentException e)
            {
                throw new FormatException("invalid save data: " + e.Message, e);
            }
        }

        private static void CheckData(string data, string paramName)
        {
            if (data == null)
            {
                throw new ArgumentNullException(paramName);
            }

            try
            {
                _ = new JsonParser(data, MaxDataDepth).ParseDocument();
            }
            catch (FormatException e)
            {
                throw new ArgumentException("the game data must be JSON: " + e.Message, paramName, e);
            }
        }
    }
}
