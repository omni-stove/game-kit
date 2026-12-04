using System;
using System.Collections;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // IPhotoCapture はフレームの終わりにファイルへ書いてパスを返すだけなので、縮小した PNG のバイト列を一覧情報に入れるここでは使わない。
    public sealed class SaveThumbnailCapture
    {
        public const string LogTag = "[SaveThumbnail]";

        public SaveThumbnailCapture(SaveThumbnailSpec spec = null)
        {
            Spec = spec ?? SaveThumbnailSpec.Default;
        }

        public SaveThumbnailSpec Spec { get; }

        public static SaveThumbnailSpec ReadSpec(string text, string sourceName)
        {
            if (text == null)
            {
                return SaveThumbnailSpec.Default;
            }

            try
            {
                return SaveThumbnailJson.Parse(text, sourceName);
            }
            catch (TuningJsonException e)
            {
                // 大きさの誤りでセーブを止めず、既定の大きさで続けて誤りの場所をログに残す。
                Debug.LogError($"{LogTag} {e.Message}; using the built-in defaults");
                return SaveThumbnailSpec.Default;
            }
        }

        public static SaveThumbnailSpec LoadSpec(TextAsset tuning = null)
        {
            var asset = tuning != null ? tuning : Resources.Load<TextAsset>(SaveThumbnailJson.ResourcePath);
            return ReadSpec(asset != null ? asset.text : null, asset != null ? asset.name : SaveThumbnailJson.ResourcePath);
        }

        // ScreenCapture は描き終えた後でないと画面を読めないので、フレームの終わりまで待ってから撮る。MonoBehaviour.StartCoroutine で回す。
        public IEnumerator Capture(Action<byte[]> captured)
        {
            if (captured == null)
            {
                throw new ArgumentNullException(nameof(captured));
            }

            yield return new WaitForEndOfFrame();

            byte[] png;
            try
            {
                png = CaptureAfterRendering();
            }
            catch (Exception e) when (!(e is OutOfMemoryException))
            {
                // 撮れなくてもセーブは続けられるよう、サムネイル無しとして渡す。投げると待っている側に何も返らない。
                Debug.LogError($"{LogTag} failed to capture the screen; saving without a thumbnail: {e.Message}");
                png = Array.Empty<byte>();
            }

            captured(png);
        }

        public byte[] CaptureAfterRendering()
        {
            var screen = ScreenCapture.CaptureScreenshotAsTexture();
            if (screen == null)
            {
                throw new InvalidOperationException("the screen could not be captured");
            }

            try
            {
                return EncodePng(screen, Spec.Width, Spec.Height);
            }
            finally
            {
                DestroyTexture(screen);
            }
        }

        public static byte[] EncodePng(Texture2D source, int width, int height)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            var pixels = Shrink(source.GetPixels32(), source.width, source.height, width, height);
            var target = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                target.SetPixels32(pixels);
                target.Apply(false);
                return target.EncodeToPNG();
            }
            finally
            {
                DestroyTexture(target);
            }
        }

        // GPU の縮小 (Blit) を使わずに画素を平均するのは、描画の無いバッチ実行でも同じ結果になり、大きく縮めてもちらつかないようにするため。
        public static Color32[] Shrink(Color32[] source, int sourceWidth, int sourceHeight, int width, int height)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (sourceWidth < 1 || sourceHeight < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(sourceWidth), "the source must have at least one pixel");
            }

            if ((long)sourceWidth * sourceHeight != source.Length)
            {
                throw new ArgumentException("source must hold sourceWidth * sourceHeight pixels", nameof(source));
            }

            if (width < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(width), width, "width must be 1 or more");
            }

            if (height < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, "height must be 1 or more");
            }

            // 縦横比が違う画面でも引き伸ばさないよう、目標の縦横比で中央を切り出してから縮める。
            int cropX = 0, cropY = 0, cropWidth = sourceWidth, cropHeight = sourceHeight;
            if ((long)sourceWidth * height > (long)sourceHeight * width)
            {
                cropWidth = Math.Max(1, (int)((long)sourceHeight * width / height));
                cropX = (sourceWidth - cropWidth) / 2;
            }
            else if ((long)sourceWidth * height < (long)sourceHeight * width)
            {
                cropHeight = Math.Max(1, (int)((long)sourceWidth * height / width));
                cropY = (sourceHeight - cropHeight) / 2;
            }

            var result = new Color32[width * height];
            for (var y = 0; y < height; y++)
            {
                var y0 = cropY + (int)((long)y * cropHeight / height);
                var y1 = Math.Max(y0 + 1, cropY + (int)((long)(y + 1) * cropHeight / height));
                for (var x = 0; x < width; x++)
                {
                    var x0 = cropX + (int)((long)x * cropWidth / width);
                    var x1 = Math.Max(x0 + 1, cropX + (int)((long)(x + 1) * cropWidth / width));
                    result[y * width + x] = Average(source, sourceWidth, x0, x1, y0, y1);
                }
            }

            return result;
        }

        private static Color32 Average(Color32[] source, int sourceWidth, int x0, int x1, int y0, int y1)
        {
            long r = 0, g = 0, b = 0, a = 0;
            for (var y = y0; y < y1; y++)
            {
                var row = y * sourceWidth;
                for (var x = x0; x < x1; x++)
                {
                    var pixel = source[row + x];
                    r += pixel.r;
                    g += pixel.g;
                    b += pixel.b;
                    a += pixel.a;
                }
            }

            long count = (x1 - x0) * (y1 - y0);
            var half = count / 2;
            return new Color32((byte)((r + half) / count), (byte)((g + half) / count), (byte)((b + half) / count), (byte)((a + half) / count));
        }

        private static void DestroyTexture(Texture2D texture)
        {
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(texture);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }
    }
}
