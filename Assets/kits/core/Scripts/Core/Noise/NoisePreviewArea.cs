using System;
using System.Globalization;

namespace GameKit.Core
{
    public sealed class NoisePreviewArea
    {
        public const int DefaultSize = 256;
        public const float DefaultUnitsPerPixel = 1f;
        public const float DefaultLow = -1f;
        public const float DefaultHigh = 1f;

        // 1 枚を焼くのにノイズを幅 × 高さ回引くので、書き間違えた大きさでエディタが長く止まらないよう上限を置く。
        public const int MaxSize = 4096;

        public NoisePreviewArea(
            int width = DefaultSize,
            int height = DefaultSize,
            float originX = 0f,
            float originY = 0f,
            float unitsPerPixel = DefaultUnitsPerPixel,
            bool slice3D = false,
            float depth = 0f,
            float low = DefaultLow,
            float high = DefaultHigh)
        {
            Width = Size(width, nameof(width));
            Height = Size(height, nameof(height));
            OriginX = SpecGuard.Finite(originX, nameof(originX));
            OriginY = SpecGuard.Finite(originY, nameof(originY));
            UnitsPerPixel = SpecGuard.PositiveFinite(unitsPerPixel, nameof(unitsPerPixel));
            Slice3D = slice3D;
            Depth = SpecGuard.Finite(depth, nameof(depth));
            Low = SpecGuard.Finite(low, nameof(low));
            High = SpecGuard.Finite(high, nameof(high));
            if (!(high > low))
            {
                throw new ArgumentOutOfRangeException(nameof(high), high, "high must be greater than low");
            }
        }

        public static NoisePreviewArea Default { get; } = new NoisePreviewArea();

        public int Width { get; }

        public int Height { get; }

        public float OriginX { get; }

        public float OriginY { get; }

        public float UnitsPerPixel { get; }

        public bool Slice3D { get; }

        public float Depth { get; }

        public float Low { get; }

        public float High { get; }

        private static int Size(int size, string paramName)
        {
            if (size < 1 || size > MaxSize)
            {
                throw new ArgumentOutOfRangeException(
                    paramName, size, paramName + " must be between 1 and " + MaxSize.ToString(CultureInfo.InvariantCulture));
            }

            return size;
        }
    }
}
