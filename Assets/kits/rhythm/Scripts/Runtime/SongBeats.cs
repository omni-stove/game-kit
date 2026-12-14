using System;
using GameKit.Core;
using GameKit.Runtime;

namespace Rhythm.Runtime
{
    // 過去の dspTime を、SongClock の今の位置から遡って曲の秒と拍に直す。
    // dspNow は SongClock が読むのと同じ時計の今の値を渡す。
    public static class SongBeats
    {
        // 判定に使う、音の遅れを補正した位置。
        public static double SecondsAt(SongClock clock, double dspTime, double dspNow)
        {
            return Require(clock).Seconds - Age(dspTime, dspNow);
        }

        // 補正を掛けない、鳴っている音の位置。補正値を測るときに使う。
        public static double AudioSecondsAt(SongClock clock, double dspTime, double dspNow)
        {
            return Require(clock).AudioSeconds - Age(dspTime, dspNow);
        }

        public static double BeatAt(SongClock clock, double dspTime, double dspNow)
        {
            return Require(clock).Tempo.BeatAt(SecondsAt(clock, dspTime, dspNow));
        }

        private static double Age(double dspTime, double dspNow)
        {
            SpecGuard.Finite(dspTime, nameof(dspTime));
            SpecGuard.Finite(dspNow, nameof(dspNow));
            return dspNow - dspTime;
        }

        private static SongClock Require(SongClock clock)
        {
            return clock ?? throw new ArgumentNullException(nameof(clock));
        }
    }
}
