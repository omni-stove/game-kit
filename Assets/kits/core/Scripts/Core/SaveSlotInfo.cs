using System;

namespace GameKit.Core
{
    public sealed class SaveSlotInfo
    {
        private static readonly byte[] _pngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

        private readonly byte[] _thumbnailPng;

        public SaveSlotInfo(DateTime savedAtUtc, int playTimeSeconds, string locationKey, byte[] thumbnailPng = null)
        {
            // 端末の時差で並び順が変わらないよう、Local や Unspecified は受け取らずに呼び出し側で UTC にさせる。
            if (savedAtUtc.Kind != DateTimeKind.Utc)
            {
                throw new ArgumentException("savedAtUtc must be a UTC time", nameof(savedAtUtc));
            }

            if (playTimeSeconds < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(playTimeSeconds), playTimeSeconds, "playTimeSeconds must not be negative");
            }

            if (locationKey == null)
            {
                throw new ArgumentNullException(nameof(locationKey));
            }

            var thumbnail = thumbnailPng ?? Array.Empty<byte>();
            if (thumbnail.Length > 0 && !IsPng(thumbnail))
            {
                throw new ArgumentException("thumbnailPng must be PNG data", nameof(thumbnailPng));
            }

            SavedAtUtc = savedAtUtc;
            PlayTimeSeconds = playTimeSeconds;
            LocationKey = locationKey;

            // 呼び出し側が後で配列を書き換えても、保存する中身が変わらないように写す。
            _thumbnailPng = (byte[])thumbnail.Clone();
        }

        public DateTime SavedAtUtc { get; }

        public int PlayTimeSeconds { get; }

        public string LocationKey { get; }

        public bool HasThumbnail => _thumbnailPng.Length > 0;

        public int ThumbnailLength => _thumbnailPng.Length;

        public static bool IsPng(byte[] data)
        {
            if (data == null || data.Length < _pngSignature.Length)
            {
                return false;
            }

            for (var i = 0; i < _pngSignature.Length; i++)
            {
                if (data[i] != _pngSignature[i])
                {
                    return false;
                }
            }

            return true;
        }

        // 読み出した配列を書き換えても一覧情報が変わらないよう、毎回写しを返す。
        public byte[] CopyThumbnailPng()
        {
            return (byte[])_thumbnailPng.Clone();
        }
    }
}
