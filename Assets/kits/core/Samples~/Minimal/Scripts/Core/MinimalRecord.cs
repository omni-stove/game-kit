using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GameKit.Core;

namespace GameKit.Samples.Minimal
{
    public sealed class MinimalRecord
    {
        public const int CurrentVersion = 1;

        public const string VersionKey = "version";
        public const string WinsKey = "wins";
        public const string PlaysKey = "plays";
        public const string TrophiesKey = "trophies";
        public const string BestClearMillisecondsKey = "bestClearMilliseconds";

        public static readonly MinimalRecord Empty = new MinimalRecord(0, 0, 0, null);

        public MinimalRecord(int plays, int wins, int trophies, long? bestClearMilliseconds)
        {
            Plays = SpecGuard.NonNegative(plays, nameof(plays));
            Wins = SpecGuard.NonNegative(wins, nameof(wins));
            if (wins > plays)
            {
                throw new ArgumentOutOfRangeException(nameof(wins), wins, "wins must not exceed plays");
            }

            Trophies = SpecGuard.NonNegative(trophies, nameof(trophies));
            if (bestClearMilliseconds.HasValue && bestClearMilliseconds.Value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(bestClearMilliseconds), bestClearMilliseconds, "bestClearMilliseconds must not be negative");
            }

            BestClearMilliseconds = bestClearMilliseconds;
        }

        public int Plays { get; }

        public int Wins { get; }

        public int Trophies { get; }

        public long? BestClearMilliseconds { get; }

        // 秒を小数で持たないのは、SaveJson が整数しか読まないため。
        public MinimalRecord WithPlay(MinimalOutcome outcome, double elapsedSeconds, int trophies)
        {
            if (outcome == MinimalOutcome.None)
            {
                throw new ArgumentException("a play that has not ended cannot be recorded", nameof(outcome));
            }

            if (!(elapsedSeconds >= 0d) || double.IsInfinity(elapsedSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(elapsedSeconds), elapsedSeconds, "elapsedSeconds must be finite and not negative");
            }

            var best = BestClearMilliseconds;
            if (outcome == MinimalOutcome.Won)
            {
                var milliseconds = (long)Math.Round(elapsedSeconds * 1000d);
                best = best.HasValue ? Math.Min(best.Value, milliseconds) : milliseconds;
            }

            return new MinimalRecord(
                Saturate(Plays, 1),
                Saturate(Wins, outcome == MinimalOutcome.Won ? 1 : 0),
                Saturate(Trophies, SpecGuard.NonNegative(trophies, nameof(trophies))),
                best);
        }

        public string ToJson()
        {
            var builder = new StringBuilder("{");
            Append(builder, VersionKey, CurrentVersion.ToString(CultureInfo.InvariantCulture), true);
            Append(builder, PlaysKey, Plays.ToString(CultureInfo.InvariantCulture), false);
            Append(builder, WinsKey, Wins.ToString(CultureInfo.InvariantCulture), false);
            Append(builder, TrophiesKey, Trophies.ToString(CultureInfo.InvariantCulture), false);
            Append(
                builder,
                BestClearMillisecondsKey,
                BestClearMilliseconds.HasValue ? BestClearMilliseconds.Value.ToString(CultureInfo.InvariantCulture) : "null",
                false);
            return builder.Append("}").ToString();
        }

        // 読めない保存は FormatException にし、呼ぶ側が記録無しで続けるか決める。
        public static MinimalRecord FromJson(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (!(SaveJson.Parse(text) is Dictionary<string, object> map))
            {
                throw new FormatException("invalid minimal record: the top level must be an object");
            }

            var version = ReadLong(map, VersionKey, true) ?? 0;
            if (version != CurrentVersion)
            {
                throw new FormatException("invalid minimal record: version " + version + " is not " + CurrentVersion);
            }

            try
            {
                return new MinimalRecord(
                    ToInt(ReadLong(map, PlaysKey, true).Value, PlaysKey),
                    ToInt(ReadLong(map, WinsKey, true).Value, WinsKey),
                    ToInt(ReadLong(map, TrophiesKey, true).Value, TrophiesKey),
                    ReadLong(map, BestClearMillisecondsKey, false));
            }
            catch (ArgumentException e)
            {
                throw new FormatException("invalid minimal record: " + e.Message, e);
            }
        }

        private static long? ReadLong(Dictionary<string, object> map, string key, bool required)
        {
            if (!map.TryGetValue(key, out var value) || value == null)
            {
                if (required)
                {
                    throw new FormatException("invalid minimal record: '" + key + "' is missing");
                }

                return null;
            }

            if (!(value is long number))
            {
                throw new FormatException("invalid minimal record: '" + key + "' must be an integer");
            }

            return number;
        }

        private static int ToInt(long value, string key)
        {
            if (value < int.MinValue || value > int.MaxValue)
            {
                throw new FormatException("invalid minimal record: '" + key + "' is out of range");
            }

            return (int)value;
        }

        private static int Saturate(int value, int add)
        {
            return value > int.MaxValue - add ? int.MaxValue : value + add;
        }

        private static void Append(StringBuilder builder, string key, string value, bool first)
        {
            if (!first)
            {
                builder.Append(',');
            }

            SaveJson.AppendString(builder, key);
            builder.Append(':').Append(value);
        }
    }
}
