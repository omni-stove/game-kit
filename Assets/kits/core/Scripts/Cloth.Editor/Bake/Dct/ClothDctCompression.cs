using System;
using System.Globalization;

namespace GameKit.Cloth.Editor
{
    public sealed class ClothDctCompression
    {
        public const int RawBytesPerTexel = 8;

        public ClothDctCompression(ClothDctClip clip, long rawByteCount, double zeroRatio, float maxErrorMillimeters)
        {
            Clip = clip != null ? clip : throw new ArgumentNullException(nameof(clip));
            RawByteCount = rawByteCount;
            ZeroRatio = zeroRatio;
            MaxErrorMillimeters = maxErrorMillimeters;
        }

        public ClothDctClip Clip { get; }

        // 生の位置テクスチャ（RGBAHalf、全フレーム）のバイト数。
        public long RawByteCount { get; }

        public int CompressedByteCount => Clip.CompressedByteCount;

        public double Ratio => CompressedByteCount > 0 ? RawByteCount / (double)CompressedByteCount : 0d;

        public double ZeroRatio { get; }

        public float MaxErrorMillimeters { get; }

        public float ToleranceMillimeters => Clip.ToleranceMillimeters;

        public bool WithinTolerance => MaxErrorMillimeters <= ToleranceMillimeters + ClothDctCompressor.MeasureSlackMillimeters;

        public string Describe(string sourcePath, string outPath)
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "{0} compressed '{1}' into '{2}': ratio {3:0.0}x ({4} -> {5} bytes), zero coefficients {6:0.0}%, max error {7:0.###} mm (tolerance {8:0.###} mm)",
                ClothDctCompressor.LogTag,
                sourcePath,
                outPath,
                Ratio,
                RawByteCount,
                CompressedByteCount,
                ZeroRatio * 100d,
                MaxErrorMillimeters,
                ToleranceMillimeters);
        }
    }
}
