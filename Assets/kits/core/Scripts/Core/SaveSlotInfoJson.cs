using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GameKit.Core
{
    public static class SaveSlotInfoJson
    {
        public const int CurrentVersion = 1;

        public const string VersionKey = "version";
        public const string SavedAtUtcKey = "savedAtUtc";
        public const string PlayTimeSecondsKey = "playTimeSeconds";
        public const string LocationKeyKey = "locationKey";
        public const string ThumbnailPngKey = "thumbnailPng";

        // 日時を数ではなく文字列で書くのは、SaveJson が long までしか読めず、目で見ても分かる形にするため。7 桁の小数で Ticks まで戻せる。
        public const string SavedAtFormat = "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'";

        private static readonly string[] _keys = { VersionKey, SavedAtUtcKey, PlayTimeSecondsKey, LocationKeyKey, ThumbnailPngKey };

        public static IReadOnlyList<string> Keys => _keys;

        public static string ToJson(SaveSlotInfo info)
        {
            if (info == null)
            {
                throw new ArgumentNullException(nameof(info));
            }

            var builder = new StringBuilder();
            var writer = new CampaignSaveWriter(builder);
            writer.Int(VersionKey, CurrentVersion);
            writer.String(SavedAtUtcKey, info.SavedAtUtc.ToString(SavedAtFormat, CultureInfo.InvariantCulture));
            writer.Int(PlayTimeSecondsKey, info.PlayTimeSeconds);
            writer.String(LocationKeyKey, info.LocationKey);
            writer.String(ThumbnailPngKey, Convert.ToBase64String(info.CopyThumbnailPng()));
            writer.Finish();
            return builder.ToString();
        }

        public static SaveSlotInfo FromJson(string json)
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
                    $"unsupported save slot info version {version.ToString(CultureInfo.InvariantCulture)} "
                    + $"(expected {CurrentVersion.ToString(CultureInfo.InvariantCulture)})");
            }

            CampaignSaveFields.RejectUnknownKeys(root, _keys);
            var savedAtUtc = ParseSavedAt(CampaignSaveFields.ReadString(root, SavedAtUtcKey));
            var playTimeSeconds = CampaignSaveFields.ReadInt(root, PlayTimeSecondsKey);
            var locationKey = CampaignSaveFields.ReadString(root, LocationKeyKey);
            var thumbnailPng = ParseThumbnail(CampaignSaveFields.ReadString(root, ThumbnailPngKey));

            try
            {
                return new SaveSlotInfo(savedAtUtc, playTimeSeconds, locationKey, thumbnailPng);
            }
            catch (ArgumentException e)
            {
                // 値が範囲外などで組み立てられないのも、壊れたデータとして扱う。
                throw new FormatException("invalid save data: " + e.Message, e);
            }
        }

        private static DateTime ParseSavedAt(string text)
        {
            if (!DateTime.TryParseExact(
                    text,
                    SavedAtFormat,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out var value))
            {
                throw new FormatException($"invalid save data: '{SavedAtUtcKey}' must be a UTC time like 2026-01-02T03:04:05.0000000Z");
            }

            return value;
        }

        private static byte[] ParseThumbnail(string text)
        {
            try
            {
                return Convert.FromBase64String(text);
            }
            catch (FormatException e)
            {
                throw new FormatException($"invalid save data: '{ThumbnailPngKey}' must be Base64", e);
            }
        }
    }
}
