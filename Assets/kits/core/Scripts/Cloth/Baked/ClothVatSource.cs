using System;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace GameKit.Cloth
{
    public sealed class ClothVatSource : IClothBakedFrameSource, IDisposable
    {
        private const int Channels = 4;

        private Texture2D _staging;

        public ClothVatSource(ClothBakedClip clip)
        {
            if (clip == null)
            {
                throw new ArgumentNullException(nameof(clip));
            }

            clip.Validate();
            if (clip.PositionTexture == null)
            {
                throw new ArgumentException($"cloth baked clip '{clip.name}' has no raw position texture", nameof(clip));
            }

            Clip = clip;
        }

        public ClothBakedClip Clip { get; }

        public Texture2D PositionTexture => Clip.PositionTexture;

        public static int Row(int frame, int texelY, int frameHeight)
        {
            return frame * frameHeight + texelY;
        }

        public ClothBakedFrame Sample(double clipTime, bool loop)
        {
            return Clip.Sample(clipTime, loop);
        }

        public Vector3 Position(int vertex, ClothBakedFrame frame)
        {
            if (vertex < 0 || vertex >= Clip.VertexCount)
            {
                throw new ArgumentOutOfRangeException(nameof(vertex), vertex, $"must be below {Clip.VertexCount}");
            }

            CheckFrame(frame);
            var data = ReadableData();
            var texel = Clip.Texels[vertex];
            var from = Normalized(data, Index(frame.From, texel.x, texel.y));
            var to = Normalized(data, Index(frame.To, texel.x, texel.y));
            return Clip.Denormalize(Vector3.LerpUnclamped(from, to, frame.Blend));
        }

        // 生の VAT はシェーダーが位置テクスチャを直に引くので、ここは 1 フレーム分の位置だけを要る側のために CPU で混ぜて写す。
        public ClothBakedFrame Write(double clipTime, bool loop, RenderTexture target)
        {
            Clip.CheckTarget(target);
            var frame = Sample(clipTime, loop);
            var data = ReadableData();
            var staging = Staging();
            var output = staging.GetPixelData<ushort>(0);
            var length = Clip.TextureWidth * Clip.TextureHeight * Channels;
            var fromStart = Index(frame.From, 0, 0);
            if (frame.From == frame.To || frame.Blend == 0f)
            {
                NativeArray<ushort>.Copy(data, fromStart, output, 0, length);
            }
            else
            {
                var toStart = Index(frame.To, 0, 0);
                for (var i = 0; i < length; i++)
                {
                    var a = Mathf.HalfToFloat(data[fromStart + i]);
                    var b = Mathf.HalfToFloat(data[toStart + i]);
                    output[i] = Mathf.FloatToHalf(Mathf.LerpUnclamped(a, b, frame.Blend));
                }
            }

            staging.Apply(false);
            if (!target.IsCreated())
            {
                target.Create();
            }

            if ((SystemInfo.copyTextureSupport & CopyTextureSupport.TextureToRT) != 0)
            {
                Graphics.CopyTexture(staging, target);
            }
            else
            {
                Graphics.Blit(staging, target);
            }

            return frame;
        }

        public void Dispose()
        {
            if (_staging == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(_staging);
            }
            else
            {
                Object.DestroyImmediate(_staging);
            }

            _staging = null;
        }

        private int Index(int frame, int x, int y)
        {
            return (Row(frame, y, Clip.TextureHeight) * Clip.TextureWidth + x) * Channels;
        }

        private void CheckFrame(ClothBakedFrame frame)
        {
            if (frame.From < 0 || frame.From >= Clip.FrameCount || frame.To < 0 || frame.To >= Clip.FrameCount)
            {
                throw new ArgumentOutOfRangeException(nameof(frame), frame, $"must name frames below {Clip.FrameCount}");
            }
        }

        // clip は作った後も Set で中身を差し替えられるので、引くたびに今のテクスチャを確かめる。頂点ごとに呼ばれるので clip 全体は見直さない。
        private NativeArray<ushort> ReadableData()
        {
            var texture = Clip.PositionTexture;
            if (texture == null)
            {
                throw new InvalidOperationException($"cloth baked clip '{Clip.name}' has no raw position texture");
            }

            if (texture.graphicsFormat != ClothBakedClip.PositionFormat
                || texture.width != Clip.TextureWidth
                || texture.height != (long)Clip.TextureHeight * Clip.FrameCount)
            {
                throw new InvalidOperationException(
                    $"position texture '{texture.name}' of cloth baked clip '{Clip.name}' no longer matches the clip; validate the clip");
            }

            if (!texture.isReadable)
            {
                throw new InvalidOperationException(
                    $"position texture '{texture.name}' of cloth baked clip '{Clip.name}' is not readable on the CPU");
            }

            return texture.GetPixelData<ushort>(0);
        }

        private Texture2D Staging()
        {
            if (_staging != null && _staging.width == Clip.TextureWidth && _staging.height == Clip.TextureHeight)
            {
                return _staging;
            }

            Dispose();
            _staging = new Texture2D(Clip.TextureWidth, Clip.TextureHeight, ClothBakedClip.PositionFormat, TextureCreationFlags.None)
            {
                name = $"{Clip.name} (frame)",
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            return _staging;
        }

        private static Vector3 Normalized(NativeArray<ushort> data, int index)
        {
            return new Vector3(Mathf.HalfToFloat(data[index]), Mathf.HalfToFloat(data[index + 1]), Mathf.HalfToFloat(data[index + 2]));
        }
    }
}
