using System;
using Unity.Mathematics;
using UnityEngine;

namespace GameKit.Cloth
{
    public sealed class ClothLinearTexelLayout : IClothTexelLayout
    {
        public const int MaxTextureSize = 16384;

        public ClothTexelLayoutKind Kind => ClothTexelLayoutKind.Linear;

        public ClothTexelPlacement Place(Mesh mesh)
        {
            if (mesh == null)
            {
                throw new ArgumentNullException(nameof(mesh));
            }

            return Place(mesh.vertexCount);
        }

        // 正方形に近い形にするのは、片方の辺だけが GPU の上限を超えて作れなくなるのを避けるため。
        public ClothTexelPlacement Place(int vertexCount)
        {
            if (vertexCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(vertexCount), vertexCount, "must be at least 1");
            }

            var width = (int)Math.Ceiling(Math.Sqrt(vertexCount));
            var height = (vertexCount + width - 1) / width;
            if (width > MaxTextureSize || height > MaxTextureSize)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(vertexCount), vertexCount, $"needs a {width}x{height} texture, larger than {MaxTextureSize}");
            }

            var texels = new int2[vertexCount];
            for (var i = 0; i < vertexCount; i++)
            {
                texels[i] = new int2(i % width, i / width);
            }

            return new ClothTexelPlacement(width, height, texels);
        }
    }
}
