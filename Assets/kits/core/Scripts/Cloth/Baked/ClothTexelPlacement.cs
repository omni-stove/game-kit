using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace GameKit.Cloth
{
    public sealed class ClothTexelPlacement
    {
        private readonly int2[] _texels;
        private readonly ClothTexelFill[] _fills;

        public ClothTexelPlacement(int width, int height, int2[] texels, ClothTexelFill[] fills = null)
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
                if (!Inside(t, width, height))
                {
                    throw new ArgumentException($"vertex {i} is placed at {t.x},{t.y} outside {width}x{height}", nameof(texels));
                }
            }

            if (fills != null && fills.Length > 0)
            {
                CheckFills(width, height, texels, fills);
            }

            Width = width;
            Height = height;
            _texels = (int2[])texels.Clone();
            _fills = fills == null ? Array.Empty<ClothTexelFill>() : (ClothTexelFill[])fills.Clone();
        }

        public int Width { get; }

        public int Height { get; }

        public int VertexCount => _texels.Length;

        public IReadOnlyList<int2> Texels => _texels;

        // 頂点の無いテクセルと、そこへ値を写す元のテクセル。焼く側が埋めて、圧縮で高周波が立たないようにする。
        public IReadOnlyList<ClothTexelFill> Fills => _fills;

        private static void CheckFills(int width, int height, int2[] texels, ClothTexelFill[] fills)
        {
            var used = new bool[width * height];
            foreach (var t in texels)
            {
                used[t.y * width + t.x] = true;
            }

            var filled = new bool[width * height];
            for (var i = 0; i < fills.Length; i++)
            {
                var target = fills[i].Target;
                var source = fills[i].Source;
                if (!Inside(target, width, height) || !Inside(source, width, height))
                {
                    throw new ArgumentException($"fill {i} ({fills[i]}) is outside {width}x{height}", nameof(fills));
                }

                var targetIndex = target.y * width + target.x;
                if (used[targetIndex])
                {
                    throw new ArgumentException($"fill {i} overwrites texel {target.x},{target.y} that a vertex uses", nameof(fills));
                }

                if (!used[source.y * width + source.x])
                {
                    throw new ArgumentException($"fill {i} copies texel {source.x},{source.y} that no vertex uses", nameof(fills));
                }

                if (filled[targetIndex])
                {
                    throw new ArgumentException($"texel {target.x},{target.y} is filled twice", nameof(fills));
                }

                filled[targetIndex] = true;
            }
        }

        private static bool Inside(int2 t, int width, int height)
        {
            return t.x >= 0 && t.x < width && t.y >= 0 && t.y < height;
        }
    }
}
