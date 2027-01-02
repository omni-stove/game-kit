using System;
using System.Globalization;

namespace Rhythm.Core
{
    // ログの行だけを組み立てる。画面に出す文はキットに持たせず、ゲームがイベントと状態から作る。
    public static class Log
    {
        public const string Tag = "[Rhythm]";

        public const string MissText = "miss";

        // 外れは段の Id が空なので MissText を出す。ずれは早いと負・遅いと正で、曲の拍から出した秒をミリ秒にする。
        public static string Judged(Judgment judgment)
        {
            var tier = judgment.IsMiss ? MissText : judgment.Result.TierId;
            return Tag + " " + tier + " " + Part(judgment.Part) + " note '" + judgment.NoteId + "' lane " + Count(judgment.Lane)
                + " offset " + Ms(judgment.Result.OffsetSeconds * 1000.0) + " combo " + Count(judgment.Combo);
        }

        public static string Ended(Outcome outcome, long score, int maxCombo, int misses)
        {
            return Tag + " ended " + outcome.ToString().ToLowerInvariant() + " score " + score.ToString(CultureInfo.InvariantCulture)
                + " max combo " + Count(maxCombo) + " misses " + Count(misses);
        }

        // index は 0 から数え、行には 1 から数えて出す。
        public static string Choosing(string songId, int index, int count)
        {
            return Tag + " choosing song '" + songId + "' (" + Count(index + 1) + " of " + Count(count) + ")";
        }

        public static string Calibrating(int beats, double bpm)
        {
            return Tag + " calibrating the latency: press a lane on each of the " + Count(beats) + " clicks at "
                + bpm.ToString("0.###", CultureInfo.InvariantCulture) + " bpm";
        }

        public static string Started(string songId, string chartId, int noteCount, double offsetMs)
        {
            return Tag + " started song '" + songId + "' chart '" + chartId + "' notes " + Count(noteCount) + " latency offset " + Ms(offsetMs);
        }

        public static string Paused(string songId, double audioSeconds)
        {
            return Tag + " paused song '" + songId + "' at " + Seconds(audioSeconds);
        }

        // fromSeconds は鳴らし直す曲の位置。止めた位置より前から鳴らし直すので、pausedSeconds より小さいか同じになる。
        public static string Resumed(string songId, double pausedSeconds, double fromSeconds)
        {
            return Tag + " resumed song '" + songId + "' paused at " + Seconds(pausedSeconds) + " from " + Seconds(fromSeconds);
        }

        public static string HostNotPrepared(string keyPrefix, string message)
        {
            return Tag + " the settings key prefix '" + keyPrefix + "' was refused (" + message + "); playing without sounds, feedback or the pause menu";
        }

        // 譜面を差し替えの欄にも Resources にも見つけられなかった。resourcePath は Resources の下の拡張子を除いたパス。
        public static string ChartMissing(string songId, string chartId, string resourcePath)
        {
            return Tag + " the song '" + songId + "' has no chart '" + chartId + "'; set it in the bootstrap's Charts or put it at Resources/" + resourcePath
                + ".json; it cannot be played";
        }

        public static string CalibrationUnplayable(int beats, double bpm, string message)
        {
            return Tag + " the latency calibration cannot be made with " + Count(beats) + " beats at "
                + bpm.ToString("0.###", CultureInfo.InvariantCulture) + " bpm (" + message + ")";
        }

        // 譜面は読めたが、tuning.json の遊び方で遊べない (レーンが多すぎるなど)。
        public static string ChartUnplayable(string songId, string chartId, string message)
        {
            return Tag + " the song '" + songId + "' cannot be played with the chart '" + chartId + "' (" + message + ")";
        }

        private static string Part(NotePart part)
        {
            switch (part)
            {
                case NotePart.Head:
                    return "press";
                case NotePart.Tail:
                    return "release";
                default:
                    throw new ArgumentOutOfRangeException(nameof(part), part, "unknown note part");
            }
        }

        // 0 にも符号を付けるのは、早い遅いの向きを並べて読むとき桁がそろうようにするため。
        private static string Ms(double value)
        {
            return (value < 0.0 ? "-" : "+") + Math.Abs(value).ToString("0.0", CultureInfo.InvariantCulture) + "ms";
        }

        private static string Seconds(double value)
        {
            return value.ToString("0.000", CultureInfo.InvariantCulture) + "s";
        }

        private static string Count(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
