using System;

namespace GameKit.Core
{
    public readonly struct ChallengePeriod : IEquatable<ChallengePeriod>
    {
        public ChallengePeriod(ChallengeCadence cadence, string key, DateTime startUtc, DateTime endUtc)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("key must not be empty", nameof(key));
            }

            Cadence = SpecGuard.Defined(cadence, nameof(cadence));
            Key = key.Trim();
            StartUtc = ChallengeSchedule.ToUtc(startUtc, nameof(startUtc));
            EndUtc = ChallengeSchedule.ToUtc(endUtc, nameof(endUtc));
            if (EndUtc <= StartUtc)
            {
                throw new ArgumentException("endUtc must be after startUtc", nameof(endUtc));
            }
        }

        public ChallengeCadence Cadence { get; }

        // 保存に書く名前。日付やシーズンの Id から作るので、同じ期間ならどの端末でも同じ文字列になる。
        public string Key { get; }

        public DateTime StartUtc { get; }

        public DateTime EndUtc { get; }

        public TimeSpan Remaining(DateTime utcNow)
        {
            var now = ChallengeSchedule.ToUtc(utcNow, nameof(utcNow));
            return now >= EndUtc ? TimeSpan.Zero : EndUtc - now;
        }

        public bool Equals(ChallengePeriod other)
        {
            return Cadence == other.Cadence
                && string.Equals(Key, other.Key, StringComparison.Ordinal)
                && StartUtc == other.StartUtc
                && EndUtc == other.EndUtc;
        }

        public override bool Equals(object obj)
        {
            return obj is ChallengePeriod other && Equals(other);
        }

        public static bool operator ==(ChallengePeriod left, ChallengePeriod right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(ChallengePeriod left, ChallengePeriod right)
        {
            return !left.Equals(right);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Cadence, Key == null ? 0 : StringComparer.Ordinal.GetHashCode(Key), StartUtc, EndUtc);
        }

        public override string ToString()
        {
            return Key + " " + ChallengeSchedule.Format(StartUtc) + ".." + ChallengeSchedule.Format(EndUtc);
        }
    }
}
