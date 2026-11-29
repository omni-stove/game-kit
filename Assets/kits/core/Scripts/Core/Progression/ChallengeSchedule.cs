using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    // 今出す課題を UTC の日付と Spec の種だけから決める。端末の時間帯や乱数の状態を使わないのは、端末が変わっても同じ課題を出すため。
    public sealed class ChallengeSchedule
    {
        public const string DailyKeyPrefix = "daily:";
        public const string WeeklyKeyPrefix = "weekly:";
        public const string SeasonKeyPrefix = "season:";

        private const string _dateFormat = "yyyy-MM-dd";
        private const string _timeFormat = "yyyy-MM-dd'T'HH:mm:ss'Z'";

        private static readonly DateTime _epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public ChallengeSchedule(ChallengeSpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public ChallengeSpec Spec { get; }

        public static ChallengePeriod DailyPeriod(DateTime utcNow)
        {
            var day = ToUtc(utcNow, nameof(utcNow)).Date;
            return new ChallengePeriod(
                ChallengeCadence.Daily, DailyKeyPrefix + day.ToString(_dateFormat, CultureInfo.InvariantCulture), day, day.AddDays(1));
        }

        public ChallengePeriod WeeklyPeriod(DateTime utcNow)
        {
            var day = ToUtc(utcNow, nameof(utcNow)).Date;
            var start = day.AddDays(-(((int)day.DayOfWeek - (int)Spec.WeekStart + 7) % 7));
            return new ChallengePeriod(
                ChallengeCadence.Weekly, WeeklyKeyPrefix + start.ToString(_dateFormat, CultureInfo.InvariantCulture), start, start.AddDays(7));
        }

        // シーズンの合間は null
        public ChallengeSeason SeasonAt(DateTime utcNow)
        {
            var now = ToUtc(utcNow, nameof(utcNow));
            foreach (var season in Spec.Seasons)
            {
                if (season.Contains(now))
                {
                    return season;
                }
            }

            return null;
        }

        // これから始まるシーズンが無ければ null
        public ChallengeSeason NextSeason(DateTime utcNow)
        {
            var now = ToUtc(utcNow, nameof(utcNow));
            foreach (var season in Spec.Seasons)
            {
                if (season.StartUtc > now)
                {
                    return season;
                }
            }

            return null;
        }

        public bool TryPeriodOf(ChallengeCadence cadence, DateTime utcNow, out ChallengePeriod period)
        {
            switch (cadence)
            {
                case ChallengeCadence.Daily:
                    period = DailyPeriod(utcNow);
                    return true;
                case ChallengeCadence.Weekly:
                    period = WeeklyPeriod(utcNow);
                    return true;
                case ChallengeCadence.Season:
                    var season = SeasonAt(utcNow);
                    period = season == null ? default : SeasonPeriod(season);
                    return season != null;
                default:
                    throw new ArgumentOutOfRangeException(nameof(cadence), cadence, "cadence must be a ChallengeCadence value");
            }
        }

        public static ChallengePeriod SeasonPeriod(ChallengeSeason season)
        {
            if (season == null)
            {
                throw new ArgumentNullException(nameof(season));
            }

            return new ChallengePeriod(ChallengeCadence.Season, SeasonKeyPrefix + season.Id, season.StartUtc, season.EndUtc);
        }

        // 日ごと、週ごと、シーズンの順に並べ、同じ周期の中は選んだ順にする。
        public IReadOnlyList<ChallengeAssignment> Active(DateTime utcNow)
        {
            var now = ToUtc(utcNow, nameof(utcNow));
            var active = new List<ChallengeAssignment>();
            var daily = DailyPeriod(now);
            Pick(ChallengeCadence.Daily, daily, DayNumber(daily.StartUtc), null, active);
            var weekly = WeeklyPeriod(now);
            Pick(ChallengeCadence.Weekly, weekly, DayNumber(weekly.StartUtc), null, active);
            var season = SeasonAt(now);
            if (season != null)
            {
                Pick(ChallengeCadence.Season, SeasonPeriod(season), DayNumber(season.StartUtc), season, active);
            }

            return active.AsReadOnly();
        }

        // 時間帯を持たない時刻を断るのは、端末の時間帯で読み替えると日付が端末ごとにずれるため。
        public static DateTime ToUtc(DateTime value, string paramName)
        {
            switch (value.Kind)
            {
                case DateTimeKind.Utc:
                    return value;
                case DateTimeKind.Local:
                    return value.ToUniversalTime();
                default:
                    throw new ArgumentException(paramName + " must be a UTC or local time, not one without a time zone", paramName);
            }
        }

        public static string Format(DateTime utc)
        {
            return ToUtc(utc, nameof(utc)).ToString(_timeFormat, CultureInfo.InvariantCulture);
        }

        private void Pick(ChallengeCadence cadence, ChallengePeriod period, int periodNumber, ChallengeSeason season, List<ChallengeAssignment> into)
        {
            var candidates = new List<ChallengeDefinition>();
            foreach (var challenge in Spec.Challenges)
            {
                if (challenge.Cadence == cadence && (cadence != ChallengeCadence.Season || challenge.BelongsTo(season)))
                {
                    candidates.Add(challenge);
                }
            }

            if (cadence == ChallengeCadence.Season)
            {
                foreach (var challenge in candidates)
                {
                    into.Add(new ChallengeAssignment(challenge, period));
                }

                return;
            }

            // System.Random を使わないのは、種から出る並びが .NET の実装ごとに同じだと約束されていないため。
            var count = Math.Min(Spec.CountOf(cadence), candidates.Count);
            var state = SeedOf(Spec.Seed, cadence, periodNumber);
            for (var i = 0; i < count; i++)
            {
                var j = i + (int)(Next(ref state) % (ulong)(candidates.Count - i));
                var picked = candidates[j];
                candidates[j] = candidates[i];
                candidates[i] = picked;
                into.Add(new ChallengeAssignment(picked, period));
            }
        }

        private static int DayNumber(DateTime utc)
        {
            return (utc.Date - _epoch).Days;
        }

        private static ulong SeedOf(int seed, ChallengeCadence cadence, int periodNumber)
        {
            unchecked
            {
                return ((ulong)(uint)seed << 32) ^ ((ulong)(uint)periodNumber << 2) ^ (ulong)cadence;
            }
        }

        private static ulong Next(ref ulong state)
        {
            unchecked
            {
                state += 0x9E3779B97F4A7C15UL;
                var z = state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }
    }

    public sealed class ChallengeAssignment
    {
        public ChallengeAssignment(ChallengeDefinition definition, ChallengePeriod period)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            if (period.Key == null)
            {
                throw new ArgumentException("period must be set", nameof(period));
            }

            if (period.Cadence != definition.Cadence)
            {
                throw new ArgumentException(
                    $"challenge '{definition.Id}' is {definition.Cadence}, but the period is {period.Cadence}", nameof(period));
            }

            Period = period;
        }

        public ChallengeDefinition Definition { get; }

        public ChallengePeriod Period { get; }

        public override string ToString()
        {
            return Definition.Id + " " + Period;
        }
    }
}
