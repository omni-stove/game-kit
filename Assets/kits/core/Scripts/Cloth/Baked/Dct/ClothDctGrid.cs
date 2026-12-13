using System;

namespace GameKit.Cloth
{
    public readonly struct ClothDctGrid : IEquatable<ClothDctGrid>
    {
        public const int MaxSize = 16384;

        public ClothDctGrid(int width, int height)
        {
            if (width < 1 || width > MaxSize)
            {
                throw new ArgumentOutOfRangeException(nameof(width), width, $"must be 1 to {MaxSize}");
            }

            if (height < 1 || height > MaxSize)
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, $"must be 1 to {MaxSize}");
            }

            Width = width;
            Height = height;
            BlocksX = (width + ClothDctCodec.BlockSize - 1) / ClothDctCodec.BlockSize;
            BlocksY = (height + ClothDctCodec.BlockSize - 1) / ClothDctCodec.BlockSize;
        }

        public int Width { get; }

        public int Height { get; }

        public int BlocksX { get; }

        public int BlocksY { get; }

        public int PaddedWidth => BlocksX * ClothDctCodec.BlockSize;

        public int PaddedHeight => BlocksY * ClothDctCodec.BlockSize;

        public int UnitCount => BlocksX * BlocksY * ClothDctCodec.ChannelCount;

        public int CoefficientCount => UnitCount * ClothDctCodec.BlockArea;

        public int StateLength => PaddedWidth * PaddedHeight * ClothDctCodec.ChannelCount;

        public int TexelLength => Width * Height * ClothDctCodec.ChannelCount;

        public int UnitOf(int blockX, int blockY, int channel)
        {
            return (blockY * BlocksX + blockX) * ClothDctCodec.ChannelCount + channel;
        }

        public int StateIndex(int paddedX, int paddedY, int channel)
        {
            return (paddedY * PaddedWidth + paddedX) * ClothDctCodec.ChannelCount + channel;
        }

        public int TexelIndex(int x, int y, int channel)
        {
            return (y * Width + x) * ClothDctCodec.ChannelCount + channel;
        }

        public bool Equals(ClothDctGrid other)
        {
            return Width == other.Width && Height == other.Height;
        }

        public override bool Equals(object obj)
        {
            return obj is ClothDctGrid other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Width, Height);
        }

        public override string ToString()
        {
            return $"{Width}x{Height} ({BlocksX}x{BlocksY} blocks)";
        }
    }
}
