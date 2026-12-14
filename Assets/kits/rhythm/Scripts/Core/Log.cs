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

        private static string Count(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
