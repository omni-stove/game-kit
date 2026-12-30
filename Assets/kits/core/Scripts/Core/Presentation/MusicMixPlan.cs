using System;

namespace GameKit.Core
{
    // 2 曲の小節の頭をそろえて重ねる計画。そろえられない組では作らず、呼ぶ側が重ねずにつなぐ。
    public sealed class MusicMixPlan
    {
        // 圧縮した音の端に付く余白などで、曲の長さは小節の整数倍から少しずれる。
        public const double GridToleranceSeconds = 0.02;

        private const double _rateTolerance = 1e-6;

        private MusicMixPlan(double rate, double startSeconds, double seconds)
        {
            Rate = rate;
            StartSeconds = startSeconds;
            Seconds = seconds;
        }

        // 次の曲を前の曲のテンポに合わせる再生の速さ。
        public double Rate { get; }

        // 次の曲を鳴らし始める曲の中の位置。
        public double StartSeconds { get; }

        // 重ねる実時間。
        public double Seconds { get; }

        // seamSeconds は前の曲の中の切れ目の位置で、くり返しをまたぐなら曲の長さを超えてよい。fromRate は前の曲の今の再生の速さ。
        public static bool TryCreate(
            TempoMap from,
            double fromLength,
            bool fromLoops,
            double fromRate,
            double seamSeconds,
            TempoMap to,
            double toLength,
            bool toLoops,
            int bars,
            double maxTempoShift,
            out MusicMixPlan plan)
        {
            if (from == null)
            {
                throw new ArgumentNullException(nameof(from));
            }

            if (to == null)
            {
                throw new ArgumentNullException(nameof(to));
            }

            Positive(fromLength, nameof(fromLength));
            Positive(fromRate, nameof(fromRate));
            Positive(toLength, nameof(toLength));
            SpecGuard.Finite(seamSeconds, nameof(seamSeconds));
            SpecGuard.NonNegative(bars, nameof(bars));
            plan = null;

            // 途中でテンポの変わる曲は、重ねている間に拍がずれるので重ねない。
            if (bars == 0 || from.Changes.Count != 1 || to.Changes.Count != 1 || from.Changes[0].BeatsPerBar != to.Changes[0].BeatsPerBar)
            {
                return false;
            }

            var rate = fromRate * from.Changes[0].Bpm / to.Changes[0].Bpm;
            if (!(Math.Abs(rate - 1.0) <= maxTempoShift + _rateTolerance))
            {
                return false;
            }

            var fromBar = BarSeconds(from);
            var toBar = BarSeconds(to);
            var seam = fromLoops && seamSeconds >= fromLength ? seamSeconds % fromLength : seamSeconds;
            var start = to.OffsetSeconds - (Math.Floor(to.OffsetSeconds / toBar) * toBar);
            if (!OnGrid(seam - from.OffsetSeconds, fromBar)
                || !KeepsGrid(seam, bars * fromBar, fromLength, fromLoops, fromBar)
                || !KeepsGrid(start, bars * toBar, toLength, toLoops, toBar))
            {
                return false;
            }

            plan = new MusicMixPlan(rate, start, bars * fromBar / fromRate);
            return true;
        }

        private static bool KeepsGrid(double start, double span, double length, bool loops, double bar)
        {
            return start + span <= length + GridToleranceSeconds || (loops && OnGrid(length, bar));
        }

        private static bool OnGrid(double seconds, double bar)
        {
            return Math.Abs(seconds - (Math.Round(seconds / bar) * bar)) <= GridToleranceSeconds;
        }

        private static double BarSeconds(TempoMap tempo)
        {
            return tempo.Changes[0].BeatsPerBar * tempo.Changes[0].SecondsPerBeat;
        }

        private static void Positive(double value, string paramName)
        {
            if (!(SpecGuard.IsFinite(value) && value > 0.0))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be a finite number greater than 0");
            }
        }
    }
}
