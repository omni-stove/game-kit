using System;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using Object = UnityEngine.Object;

namespace GameKit.Cloth.Tests
{
    // 2x2 のテクセルに 4 頂点を並べ、1 フレーム目は y=0、2 フレーム目は y=1 に置いた 2 フレームの clip。値はどれも half で割り切れる。
    internal sealed class ClothBakedTestClip : IDisposable
    {
        public const float FrameRate = 10f;
        public const int FrameCount = 2;
        public const int Width = 2;
        public const int Height = 2;

        public static readonly Vector3 BoundsMin = Vector3.zero;
        public static readonly Vector3 BoundsMax = new Vector3(2f, 2f, 2f);

        public static readonly int2[] Texels = { new int2(0, 0), new int2(1, 0), new int2(0, 1), new int2(1, 1) };

        public ClothBakedTestClip()
        {
            Mesh = new Mesh
            {
                name = "quad",
                vertices = new[] { new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(0f, 0f, 1f), new Vector3(1f, 0f, 1f) },
                normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up },
                uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) },
                triangles = new[] { 0, 2, 1, 1, 2, 3 },
            };
            Texture = BuildTexture(Width, Height * FrameCount);
            Clip = ScriptableObject.CreateInstance<ClothBakedClip>();
            Clip.name = "two frames";
            Clip.Set(FrameRate, FrameCount, Texels.Length, Width, Height, BoundsMin, BoundsMax, Texels, Mesh, Texture);
        }

        public Mesh Mesh { get; }

        public Texture2D Texture { get; }

        public ClothBakedClip Clip { get; }

        public static Vector3 Normalized(int frame, int vertex)
        {
            return new Vector3(0.25f * vertex, frame, 0.5f);
        }

        public static Texture2D BuildTexture(int width, int height)
        {
            var texture = new Texture2D(width, height, ClothBakedClip.PositionFormat, TextureCreationFlags.None) { name = "positions" };
            var data = new ushort[width * height * 4];
            for (var frame = 0; frame * Height < height; frame++)
            {
                for (var vertex = 0; vertex < Texels.Length; vertex++)
                {
                    var texel = Texels[vertex];
                    if (texel.x >= width)
                    {
                        continue;
                    }

                    var index = ((frame * Height + texel.y) * width + texel.x) * 4;
                    var position = Normalized(frame, vertex);
                    data[index] = Mathf.FloatToHalf(position.x);
                    data[index + 1] = Mathf.FloatToHalf(position.y);
                    data[index + 2] = Mathf.FloatToHalf(position.z);
                    data[index + 3] = Mathf.FloatToHalf(1f);
                }
            }

            texture.SetPixelData(data, 0);
            texture.Apply(false);
            return texture;
        }

        public void Dispose()
        {
            // テストの中で先に壊したものもあるので、残っているものだけを壊す。
            if (Clip != null)
            {
                Object.DestroyImmediate(Clip);
            }

            if (Texture != null)
            {
                Object.DestroyImmediate(Texture);
            }

            if (Mesh != null)
            {
                Object.DestroyImmediate(Mesh);
            }
        }
    }
}
