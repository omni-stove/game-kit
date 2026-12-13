using System;

namespace GameKit.Core
{
    // 経過秒を持たず、毎回クリップの頭からの秒で引く。持つ側が秒を巻き戻すだけで最初のコマへ戻せるようにするため。
    public static class FlipbookClock
    {
        // 0.7 秒 × 10 コマ毎秒のように float では整数のわずか下になる積を、前のコマに落とさないための余裕 (コマ数)。
        private const double _frameEpsilon = 1e-4;

        public static int FrameAt(FlipbookSpec clip, int frameCount, float seconds)
        {
            var step = StepAt(clip, frameCount, seconds);
            if (frameCount == 1)
            {
                return 0;
            }

            switch (clip.Wrap)
            {
                case FlipbookWrap.Repeat:
                    return (int)(step % frameCount);
                case FlipbookWrap.Once:
                    return (int)Math.Min(step, frameCount - 1);
                case FlipbookWrap.PingPong:
                    // 両端のコマを 2 度続けて出さないよう、1 往復は 2 × (コマ数 - 1) コマにする。
                    var period = 2L * (frameCount - 1);
                    var phase = step % period;
                    return (int)(phase < frameCount ? phase : period - phase);
                default:
                    throw new ArgumentOutOfRangeException(nameof(clip), clip.Wrap, "clip.Wrap is not a defined FlipbookWrap");
            }
        }

        // 1 回で止まるクリップが最後のコマを 1 コマぶん出し終えたか。止まらないクリップは常に false。
        public static bool IsDone(FlipbookSpec clip, int frameCount, float seconds)
        {
            var step = StepAt(clip, frameCount, seconds);
            return clip.Wrap == FlipbookWrap.Once && step >= frameCount;
        }

        // 1 巡りの秒。1 回で止まるクリップは巡らないので無限大。持つ側は秒をこれで割った余りにすれば、長く流しても桁が落ちない。
        public static double CycleSeconds(FlipbookSpec clip, int frameCount)
        {
            Require(clip, frameCount);
            switch (clip.Wrap)
            {
                case FlipbookWrap.Repeat:
                    return frameCount / (double)clip.FramesPerSecond;
                case FlipbookWrap.Once:
                    return double.PositiveInfinity;
                case FlipbookWrap.PingPong:
                    return frameCount == 1 ? 1d / clip.FramesPerSecond : 2d * (frameCount - 1) / clip.FramesPerSecond;
                default:
                    throw new ArgumentOutOfRangeException(nameof(clip), clip.Wrap, "clip.Wrap is not a defined FlipbookWrap");
            }
        }

        private static long StepAt(FlipbookSpec clip, int frameCount, float seconds)
        {
            Require(clip, frameCount);
            if (!SpecGuard.IsNonNegativeFinite(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, nameof(seconds) + " must be finite and not negative");
            }

            return (long)Math.Floor((seconds * (double)clip.FramesPerSecond) + _frameEpsilon);
        }

        private static void Require(FlipbookSpec clip, int frameCount)
        {
            if (clip == null)
            {
                throw new ArgumentNullException(nameof(clip));
            }

            SpecGuard.AtLeast(frameCount, 1, nameof(frameCount));
        }
    }
}
