using System;

namespace GameKit.Core
{
    public sealed class TimeOfDayClock
    {
        public TimeOfDayClock(TimeOfDaySpec spec)
            : this(
                (spec ?? throw new ArgumentNullException(nameof(spec))).DayLengthSeconds,
                spec.StartHours,
                spec.Paused)
        {
        }

        public TimeOfDayClock(float dayLengthSeconds, float startHours, bool paused, int day = 0)
        {
            DayLengthSeconds = SpecGuard.PositiveFinite(dayLengthSeconds, nameof(dayLengthSeconds));
            Hours = TimeOfDaySpec.Hours(startHours, nameof(startHours));
            Paused = paused;
            Day = SpecGuard.NonNegative(day, nameof(day));
        }

        public float DayLengthSeconds { get; }

        // 0 以上 24 未満。
        public float Hours { get; private set; }

        // 始めた日を 0 として、0 時を越えるたびに 1 増える。
        public int Day { get; private set; }

        public bool Paused { get; set; }

        public float DayFraction => Hours / TimeOfDaySpec.HoursPerDay;

        public static float Wrap(float hours)
        {
            if (float.IsNaN(hours) || float.IsInfinity(hours))
            {
                throw new ArgumentOutOfRangeException(nameof(hours), hours, nameof(hours) + " must be a finite number");
            }

            var wrapped = hours % TimeOfDaySpec.HoursPerDay;
            if (wrapped < 0f)
            {
                wrapped += TimeOfDaySpec.HoursPerDay;
            }

            // 負のごく小さい値に 24 を足すと丸めで 24 ちょうどになる。
            return wrapped >= TimeOfDaySpec.HoursPerDay ? 0f : wrapped;
        }

        // 進んだ日数を返す。1 回で何日分進んでも、その分だけ日付を繰り上げる。
        public int Advance(float seconds)
        {
            SpecGuard.NonNegativeFinite(seconds, nameof(seconds));
            if (Paused || seconds == 0f)
            {
                return 0;
            }

            // float のまま足すと何日分もの大きな進みで端数が落ち、繰り上げた後の時刻がずれるので、double で足してから戻す。
            var total = Hours + ((double)seconds * TimeOfDaySpec.HoursPerDay / DayLengthSeconds);
            var days = Math.Floor(total / TimeOfDaySpec.HoursPerDay);
            var hours = (float)(total - (days * TimeOfDaySpec.HoursPerDay));
            if (hours >= TimeOfDaySpec.HoursPerDay)
            {
                hours = 0f;
                days += 1d;
            }

            var passed = checked((int)days);
            Day = checked(Day + passed);
            Hours = hours;
            return passed;
        }

        // 日付は変えずに時刻だけを合わせる。
        public void SetHours(float hours)
        {
            Hours = Wrap(hours);
        }

        public void SetDay(int day)
        {
            Day = SpecGuard.NonNegative(day, nameof(day));
        }
    }
}
