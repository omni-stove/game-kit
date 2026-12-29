using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GameKit.Core
{
    // 記法は ｜親文字《ルビ》 だけにする。｜ の無い 漢字《かんじ》 を読まないのは、親文字の範囲を推し量らず、《》 を普通の括弧としても使えるようにするため。
    // TextMeshPro などのタグにしないのは、文字送りがタグの途中で文を切らないようにし、窓の作りを選ばないため。
    public sealed class RubyText
    {
        public const char BaseMark = '｜';

        // 日本語入力を切ったまま打った印が、画面に記法のまま出ないようにするため。
        public const char HalfWidthBaseMark = '|';

        public const char Open = '《';
        public const char Close = '》';

        // 行の頭に置かない文字
        private const string _noLineHead = " 　、。，．,.!?！？…‥・：；:;)]}）］｝」』】〉》〕”’ーぁぃぅぇぉっゃゅょゎァィゥェォッャュョヮヵヶ々";

        private static readonly char[] _marks = { Open, Close, BaseMark, HalfWidthBaseMark, '\n' };

        private static readonly RubySpan[] _noSpans = Array.Empty<RubySpan>();

        private readonly RubySpan[] _spans;

        private RubyText(string body, RubySpan[] spans, bool hasRuby)
        {
            Body = body;
            _spans = spans;
            HasRuby = hasRuby;
        }

        public static RubyText Empty { get; } = new RubyText(string.Empty, _noSpans, false);

        // 記法を除いた、画面に出す文
        public string Body { get; }

        public IReadOnlyList<RubySpan> Spans => _spans;

        // 切り出す前の文にルビがあれば、Spans が空でも true。文字送りの途中で最初のルビが出たときに、行の高さが変わって文が動かないようにするため。
        public bool HasRuby { get; }

        // 記法を読まずに、そのままの文にする。
        public static RubyText Plain(string text)
        {
            return string.IsNullOrEmpty(text) ? Empty : new RubyText(text, _noSpans, false);
        }

        // 記法として読めない印は、台詞を止めずにそのまま文に残す。
        public static RubyText Parse(string text)
        {
            if (string.IsNullOrEmpty(text) || !text.Contains(Open))
            {
                return Plain(text);
            }

            var body = new StringBuilder(text.Length);
            var spans = new List<RubySpan>();
            var i = 0;
            while (i < text.Length)
            {
                var open = IsBaseMark(text[i]) ? MarkAfter(text, i + 1, Open) : -1;
                var close = open < 0 ? -1 : MarkAfter(text, open + 1, Close);
                if (close < 0)
                {
                    body.Append(text[i]);
                    i++;
                    continue;
                }

                spans.Add(new RubySpan(body.Length, open - i - 1, text.Substring(open + 1, close - open - 1)));
                body.Append(text, i + 1, open - i - 1);
                i = close + 1;
            }

            return new RubyText(body.ToString(), spans.ToArray(), spans.Count > 0);
        }

        // ルビを出さない一覧や戦闘の画面に、台詞と同じキーの名前を出すときに使う。
        public static string BodyOf(string text)
        {
            return Parse(text).Body;
        }

        // 文字送りで先頭から length 文字 (char) だけ見せる。ルビは親文字が揃ってから出す。
        public RubyText Prefix(int length)
        {
            if (length < 0 || length > Body.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(length), length, "length must be within the body");
            }

            return length == Body.Length
                ? this
                : new RubyText(Body.Substring(0, length), Array.FindAll(_spans, s => s.End <= length), HasRuby);
        }

        // measure が返す幅が width に収まるように行へ分ける。親文字と英単語の途中では、1 行に収まらないときのほかは分けない。
        public IReadOnlyList<RubyText> Wrap(float width, Func<string, float> measure)
        {
            if (measure == null)
            {
                throw new ArgumentNullException(nameof(measure));
            }

            var lines = new List<RubyText>();
            var starts = StringInfo.ParseCombiningCharacters(Body);
            var element = 0;
            var start = 0;
            while (start < Body.Length)
            {
                var newline = Body.IndexOf('\n', start);
                var limit = newline < 0 ? Body.Length : newline;
                while (element < starts.Length && starts[element] <= start)
                {
                    element++;
                }

                var end = LineEnd(starts, element, start, limit, width, measure);
                lines.Add(Slice(start, end));
                start = end == newline ? end + 1 : end;
            }

            return lines;
        }

        // next は start より後ろの最初の書記素の番号
        private int LineEnd(int[] starts, int next, int start, int limit, float width, Func<string, float> measure)
        {
            var fit = start;
            var best = start;
            for (var i = next; fit < limit; i++)
            {
                var end = i < starts.Length ? Math.Min(starts[i], limit) : limit;
                if (fit > start && measure(Body.Substring(start, end - start)) > width)
                {
                    return best > start ? best : fit;
                }

                fit = end;
                if (end < limit && CanBreakBefore(end))
                {
                    best = end;
                }
            }

            return limit;
        }

        private bool CanBreakBefore(int index)
        {
            if (_noLineHead.Contains(Body[index]) || (IsWord(Body[index - 1]) && IsWord(Body[index])))
            {
                return false;
            }

            foreach (var span in _spans)
            {
                if (span.Start < index && index < span.End)
                {
                    return false;
                }
            }

            return true;
        }

        // 行をまたぐ親文字のルビは、親文字が始まる行に出す。
        private RubyText Slice(int start, int end)
        {
            var spans = new List<RubySpan>();
            foreach (var span in _spans)
            {
                if (span.Start >= start && span.Start < end)
                {
                    spans.Add(new RubySpan(span.Start - start, Math.Min(span.End, end) - span.Start, span.Reading));
                }
            }

            return new RubyText(Body.Substring(start, end - start), spans.ToArray(), HasRuby);
        }

        private static bool IsWord(char c)
        {
            return c > ' ' && c < '\u0250';
        }

        private static bool IsBaseMark(char c)
        {
            return c == BaseMark || c == HalfWidthBaseMark;
        }

        // start から次の印までに文字があり、その印が mark ならその位置を、違えば -1 を返す。
        private static int MarkAfter(string text, int start, char mark)
        {
            var end = text.IndexOfAny(_marks, start);
            return end >= 0 && text[end] == mark && !string.IsNullOrWhiteSpace(text.Substring(start, end - start)) ? end : -1;
        }
    }
}
