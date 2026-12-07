using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    public sealed class TimeOfDaySpec
    {
        public const float HoursPerDay = 24f;

        public const float DefaultDayLengthSeconds = 1200f;

        public const float DefaultStartHours = 8f;

        public const bool DefaultPaused = false;

        // 隣り合う向きの差を 180 度未満にしておくのは、向きを近い回りで補間するため。夜明けと日暮れの暗い間に月から太陽へ向きを渡す。
        public static IReadOnlyList<TimeOfDayKeyframe> DefaultKeyframes { get; } = new[]
        {
            new TimeOfDayKeyframe(0f, new PaletteColor(0.55f, 0.65f, 0.9f), 0.15f, 60f, 180f, night: true),
            new TimeOfDayKeyframe(5f, new PaletteColor(0.4f, 0.45f, 0.7f), 0.03f, 10f, 260f, night: true),
            new TimeOfDayKeyframe(6f, new PaletteColor(1f, 0.6f, 0.35f), 0.4f, 5f, 90f),
            new TimeOfDayKeyframe(9f, new PaletteColor(1f, 0.9f, 0.75f), 0.9f, 40f, 130f),
            new TimeOfDayKeyframe(12f, new PaletteColor(1f, 0.97f, 0.9f), 1.1f, 70f, 180f),
            new TimeOfDayKeyframe(15f, new PaletteColor(1f, 0.9f, 0.75f), 0.9f, 40f, 230f),
            new TimeOfDayKeyframe(18f, new PaletteColor(1f, 0.55f, 0.3f), 0.4f, 5f, 270f),
            new TimeOfDayKeyframe(19f, new PaletteColor(0.4f, 0.45f, 0.7f), 0.05f, 10f, 100f, night: true),
        };

        public static TimeOfDaySpec Default { get; } = new TimeOfDaySpec();

        public TimeOfDaySpec(
            float dayLengthSeconds = DefaultDayLengthSeconds,
            float startHours = DefaultStartHours,
            bool paused = DefaultPaused,
            IReadOnlyList<TimeOfDayKeyframe> keyframes = null)
        {
            DayLengthSeconds = SpecGuard.PositiveFinite(dayLengthSeconds, nameof(dayLengthSeconds));
            StartHours = Hours(startHours, nameof(startHours));
            Paused = paused;
            Keyframes = keyframes == null ? DefaultKeyframes : Sorted(keyframes, nameof(keyframes));
        }

        public float DayLengthSeconds { get; }

        public float StartHours { get; }

        public bool Paused { get; }

        // 時刻の早い順に並ぶ。
        public IReadOnlyList<TimeOfDayKeyframe> Keyframes { get; }

        public static float Hours(float hours, string paramName)
        {
            if (!(hours >= 0f && hours < HoursPerDay))
            {
                throw new ArgumentOutOfRangeException(paramName, hours, paramName + " must be at least 0 and less than 24");
            }

            return hours;
        }

        // 最後のキーフレームから翌日の最初のキーフレームへも補間するので、0 時ちょうどのキーフレームが無くても 1 日がつながる。
        public TimeOfDayLight LightAt(float hours)
        {
            var at = TimeOfDayClock.Wrap(hours);
            if (Keyframes.Count == 1)
            {
                return Keyframes[0].Light;
            }

            var next = 0;
            while (next < Keyframes.Count && Keyframes[next].Hours <= at)
            {
                next++;
            }

            var before = Keyframes[next == 0 ? Keyframes.Count - 1 : next - 1];
            var after = Keyframes[next == Keyframes.Count ? 0 : next];
            var start = before.Hours;
            var end = after.Hours;
            if (end <= start)
            {
                end += HoursPerDay;
                if (at < start)
                {
                    at += HoursPerDay;
                }
            }

            return TimeOfDayLight.Lerp(before.Light, after.Light, (at - start) / (end - start));
        }

        // 夜か昼かは間を取れないので、補間せずにその時刻までで最後のキーフレームのものを続ける。
        public bool IsNightAt(float hours)
        {
            var at = TimeOfDayClock.Wrap(hours);
            var last = Keyframes[Keyframes.Count - 1];
            for (var i = 0; i < Keyframes.Count && Keyframes[i].Hours <= at; i++)
            {
                last = Keyframes[i];
            }

            return last.Night;
        }

        private static TimeOfDayKeyframe[] Sorted(IReadOnlyList<TimeOfDayKeyframe> keyframes, string paramName)
        {
            if (keyframes.Count == 0)
            {
                throw new ArgumentException(paramName + " must have at least one keyframe, since the light needs a value at every hour", paramName);
            }

            var sorted = new TimeOfDayKeyframe[keyframes.Count];
            for (var i = 0; i < sorted.Length; i++)
            {
                sorted[i] = keyframes[i] ?? throw new ArgumentException(paramName + " must not contain null", paramName);
            }

            // Array.Sort は安定でないが、同じ時刻は下で断るので並びは一通りに決まる。
            Array.Sort(sorted, (a, b) => a.Hours.CompareTo(b.Hours));
            for (var i = 1; i < sorted.Length; i++)
            {
                if (sorted[i].Hours == sorted[i - 1].Hours)
                {
                    throw new ArgumentException(paramName + " has two keyframes at hour " + sorted[i].Hours.ToString(CultureInfo.InvariantCulture), paramName);
                }
            }

            return sorted;
        }
    }

    public sealed class TimeOfDayKeyframe
    {
        public TimeOfDayKeyframe(float hours, PaletteColor color, float intensity, float pitchDegrees, float yawDegrees, bool night = false)
        {
            Hours = TimeOfDaySpec.Hours(hours, nameof(hours));
            Light = new TimeOfDayLight(color, intensity, pitchDegrees, yawDegrees);
            Night = night;
        }

        public float Hours { get; }

        public TimeOfDayLight Light { get; }

        // 光の向きは月か太陽かを区別しないので、夜かどうかはデータに書かせる。
        public bool Night { get; }
    }
}
