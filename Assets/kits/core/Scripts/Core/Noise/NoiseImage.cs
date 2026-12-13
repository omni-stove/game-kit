using System;

namespace GameKit.Core
{
    public static class NoiseImage
    {
        // 行は下から並べる。Unity の Texture2D.SetPixels32 と同じ並びにして、y が増える向きを画像の上にする。
        public static byte[] Gray(NoiseField field, NoisePreviewArea area)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            if (area == null)
            {
                throw new ArgumentNullException(nameof(area));
            }

            var pixels = new byte[area.Width * area.Height];
            for (var row = 0; row < area.Height; row++)
            {
                var y = area.OriginY + (row * area.UnitsPerPixel);
                for (var column = 0; column < area.Width; column++)
                {
                    var x = area.OriginX + (column * area.UnitsPerPixel);
                    var value = area.Slice3D ? field.Sample(x, y, area.Depth) : field.Sample(x, y);
                    pixels[(row * area.Width) + column] = ToByte(value, area.Low, area.High);
                }
            }

            return pixels;
        }

        // NaN は黒にする。比べると偽になるので、そのままでは 0 から 255 の外へ出るため。
        public static byte ToByte(float value, float low, float high)
        {
            var t = (value - low) / (high - low);
            if (!(t > 0f))
            {
                return 0;
            }

            if (t >= 1f)
            {
                return 255;
            }

            return (byte)((t * 255f) + 0.5f);
        }
    }
}
