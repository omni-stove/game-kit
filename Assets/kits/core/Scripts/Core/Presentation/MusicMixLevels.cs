using System;

namespace GameKit.Core
{
    // 低音が 2 曲ぶん重なると濁るので、次の曲は低音を切ったまま上げ、真ん中の小節の頭で低音を入れ替えてから前の曲を下げる。
    public readonly struct MusicMixLevels
    {
        public const double Middle = 0.5;

        // 真ん中の前後それぞれの幅。4 小節 (16 拍) を重ねるとき、前後 1 拍ずつで入れ替わる。
        public const double SwapHalfWidth = 1.0 / 16.0;

        private MusicMixLevels(float outVolume, float inVolume, float outLowCut, float inLowCut)
        {
            OutVolume = outVolume;
            InVolume = inVolume;
            OutLowCut = outLowCut;
            InLowCut = inLowCut;
        }

        public float OutVolume { get; }

        public float InVolume { get; }

        // 0 は低音をそのまま出し、1 は切り切る。
        public float OutLowCut { get; }

        public float InLowCut { get; }

        public static MusicMixLevels At(double progress)
        {
            var p = Clamp01(SpecGuard.Finite(progress, nameof(progress)));
            var rise = Clamp01(p / Middle);
            var fall = Clamp01((p - Middle) / (1.0 - Middle));
            var swap = Clamp01((p - (Middle - SwapHalfWidth)) / (2.0 * SwapHalfWidth));
            return new MusicMixLevels(
                (float)Math.Cos(fall * Math.PI / 2.0),
                (float)Math.Sin(rise * Math.PI / 2.0),
                (float)swap,
                (float)(1.0 - swap));
        }

        private static double Clamp01(double value)
        {
            return Math.Min(1.0, Math.Max(0.0, value));
        }
    }
}
