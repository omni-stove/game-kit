using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace GameKit.Cloth
{
    public sealed class ClothTexelPlacement
    {
        private readonly int2[] _texels;

        public ClothTexelPlacement(int width, int height, int2[] texels)
        {
            if (width < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(width), width, "must be at least 1");
            }

            if (height < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, "must be at least 1");
            }

            if (texels == null)
            {
                throw new ArgumentNullException(nameof(texels));
            }

            for (var i = 0; i < texels.Length; i++)
            {
                var t = texels[i];
                if (t.x < 0 || t.x >= width || t.y < 0 || t.y >= height)
                {
                    throw new ArgumentException($"vertex {i} is placed at {t.x},{t.y} outside {width}x{height}", nameof(texels));
                }
            }

            Width = width;
            Height = height;
            _texels = (int2[])texels.Clone();
        }

        public int Width { get; }

        public int Height { get; }

        public int VertexCount => _texels.Length;

        public IReadOnlyList<int2> Texels => _texels;
    }
}
