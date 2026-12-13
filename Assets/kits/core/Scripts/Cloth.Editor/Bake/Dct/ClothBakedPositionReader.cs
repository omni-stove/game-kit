using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace GameKit.Cloth.Editor
{
    public static class ClothBakedPositionReader
    {
        // 位置テクスチャは clip と同じアセットファイルに入っている前提で、名前ではなく大きさで見分ける。
        // 各フレームを縦に積んだ Texture2D（幅 × 高さ×フレーム数、フレーム 0 が下）か、フレーム数ぶんの Texture2DArray のどちらでも読む。
        public static float[][] Read(ClothBakedClip clip)
        {
            if (clip == null)
            {
                throw new ArgumentNullException(nameof(clip));
            }

            clip.Validate();
            if (clip.PositionTexture != null)
            {
                return Read(clip.PositionTexture, clip.TextureWidth, clip.TextureHeight, clip.FrameCount);
            }

            var path = AssetDatabase.GetAssetPath(clip);
            if (string.IsNullOrEmpty(path))
            {
                throw new InvalidOperationException(
                    $"cloth baked clip '{clip.name}' is not saved as an asset, so there is no position texture stored with it");
            }

            var found = new List<Texture>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is Texture2D stacked && Matches(stacked, clip))
                {
                    found.Add(stacked);
                }
                else if (asset is Texture2DArray array && Matches(array, clip))
                {
                    found.Add(array);
                }
            }

            if (found.Count == 0)
            {
                throw new InvalidOperationException(
                    $"'{path}' holds no {clip.TextureWidth}x{clip.TextureHeight * clip.FrameCount} position texture "
                    + $"or {clip.TextureWidth}x{clip.TextureHeight}x{clip.FrameCount} texture array for cloth baked clip '{clip.name}'");
            }

            if (found.Count > 1)
            {
                throw new InvalidOperationException(
                    $"'{path}' holds {found.Count} textures that could be the positions of cloth baked clip '{clip.name}'");
            }

            return found[0] is Texture2DArray only
                ? Read(only, clip.TextureWidth, clip.TextureHeight, clip.FrameCount)
                : Read((Texture2D)found[0], clip.TextureWidth, clip.TextureHeight, clip.FrameCount);
        }

        public static float[][] Read(Texture2D stacked, int width, int height, int frameCount)
        {
            if (stacked == null)
            {
                throw new ArgumentNullException(nameof(stacked));
            }

            CheckSize(width, height, frameCount);
            if (stacked.width != width || stacked.height != height * frameCount)
            {
                throw new ArgumentException(
                    $"position texture '{stacked.name}' is {stacked.width}x{stacked.height}, not {width}x{height * frameCount}", nameof(stacked));
            }

            CheckReadable(stacked);
            var pixels = stacked.GetPixels();
            var frames = new float[frameCount][];
            for (var f = 0; f < frameCount; f++)
            {
                frames[f] = ToFrame(pixels, f * width * height, width, height);
            }

            return frames;
        }

        public static float[][] Read(Texture2DArray array, int width, int height, int frameCount)
        {
            if (array == null)
            {
                throw new ArgumentNullException(nameof(array));
            }

            CheckSize(width, height, frameCount);
            if (array.width != width || array.height != height || array.depth != frameCount)
            {
                throw new ArgumentException(
                    $"position texture array '{array.name}' is {array.width}x{array.height}x{array.depth}, not {width}x{height}x{frameCount}",
                    nameof(array));
            }

            CheckReadable(array);
            var frames = new float[frameCount][];
            for (var f = 0; f < frameCount; f++)
            {
                frames[f] = ToFrame(array.GetPixels(f), 0, width, height);
            }

            return frames;
        }

        private static float[] ToFrame(Color[] pixels, int start, int width, int height)
        {
            var frame = new float[width * height * ClothDctCodec.ChannelCount];
            for (var i = 0; i < width * height; i++)
            {
                var p = pixels[start + i];
                frame[i * ClothDctCodec.ChannelCount] = p.r;
                frame[i * ClothDctCodec.ChannelCount + 1] = p.g;
                frame[i * ClothDctCodec.ChannelCount + 2] = p.b;
            }

            return frame;
        }

        private static bool Matches(Texture2D texture, ClothBakedClip clip)
        {
            return texture.width == clip.TextureWidth && texture.height == (long)clip.TextureHeight * clip.FrameCount;
        }

        private static bool Matches(Texture2DArray array, ClothBakedClip clip)
        {
            return array.width == clip.TextureWidth && array.height == clip.TextureHeight && array.depth == clip.FrameCount;
        }

        private static void CheckSize(int width, int height, int frameCount)
        {
            if (width < 1 || height < 1 || frameCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(width), $"{width}x{height} with {frameCount} frames is empty");
            }
        }

        private static void CheckReadable(Texture texture)
        {
            if (!texture.isReadable)
            {
                throw new InvalidOperationException($"position texture '{texture.name}' is not readable from the CPU");
            }
        }
    }
}
