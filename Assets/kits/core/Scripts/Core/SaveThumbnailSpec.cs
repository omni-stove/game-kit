using System;

namespace GameKit.Core
{
    public sealed class SaveThumbnailSpec
    {
        public const int DefaultWidth = 320;
        public const int DefaultHeight = 180;

        // Base64 にして一覧情報の JSON に入れるので、一覧を読むたびの重さが膨らまないよう大きさに上限を置く。
        public const int MaxSize = 1024;

        public static SaveThumbnailSpec Default { get; } = new SaveThumbnailSpec();

        public SaveThumbnailSpec(int width = DefaultWidth, int height = DefaultHeight)
        {
            if (width < 1 || width > MaxSize)
            {
                throw new ArgumentOutOfRangeException(nameof(width), width, $"width must be 1 to {MaxSize}");
            }

            if (height < 1 || height > MaxSize)
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, $"height must be 1 to {MaxSize}");
            }

            Width = width;
            Height = height;
        }

        public int Width { get; }

        public int Height { get; }
    }
}
