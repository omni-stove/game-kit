using System;
using System.Globalization;
using System.Text;

namespace GameKit.Core
{
    // 認識した文字列と、文法・候補に書いた文字列を同じ形にそろえ、その上で照らし合わせる。
    // 認識器は同じ語を全角・半角・ひらがな・カタカナ・漢数字・数字のどれでも返しうるため。
    public static class VoiceText
    {
        public const char LongVowelMark = 'ー';

        private const char _halfWidthKatakanaFirst = '･';
        private const char _halfWidthKatakanaLast = 'ﾟ';
        private const char _fullWidthAsciiFirst = '！';
        private const char _fullWidthAsciiLast = '～';
        private const int _fullWidthAsciiOffset = 0xFEE0;
        private const char _katakanaFirst = 'ァ';
        private const char _katakanaLast = 'ヶ';
        private const int _katakanaToHiragana = 0x60;

        // 半角カナから全角へは文字コードの差が一定でないので、U+FF65 から U+FF9F までを順に並べた表で引く。
        private const string _fullWidthKatakana =
            "・ヲァィゥェォャュョッーアイウエオカキクケコサシスセソタチツテトナニヌネノハヒフヘホマミムメモヤユヨラリルレロワン゛゜";

        private const string _voicedBases = "カキクケコサシスセソタチツテトハヒフヘホかきくけこさしすせそたちつてとはひふへほ";
        private const string _semiVoicedBases = "ハヒフヘホはひふへほ";

        // 濁点・半濁点・小書きを外した字が同じなら、聞き違えやすい近い音として安く置き換える。
        private const string _nearKana = "がぎぐげござじずぜぞだぢづでどばびぶべぼぱぴぷぺぽゔぁぃぅぇぉっゃゅょゎゕゖを";
        private const string _nearKanaBases = "かきくけこさしすせそたちつてとはひふへほはひふへほうあいうえおつやゆよわかけお";

        private const string _kanjiDigits = "〇一二三四五六七八九";
        private const char _kanjiZero = '零';
        private const char _kanjiTen = '十';
        private const char _kanjiHundred = '百';
        private const char _kanjiThousand = '千';
        private const char _kanjiTenThousand = '万';

        public static string Normalize(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            var result = new StringBuilder(text.Length);
            var segment = new StringBuilder(text.Length);
            for (var i = 0; i < text.Length; i++)
            {
                var c = Fold(text, i, out var used);
                i += used - 1;
                if (IsVoicedMark(c) || IsSemiVoicedMark(c))
                {
                    continue;
                }

                // 消す文字で漢数字の並びを区切り、元の文の区切りをまたいで 1 つの数にまとまらないようにする。
                if (char.IsWhiteSpace(c) || char.IsPunctuation(c) || char.IsSymbol(c) || char.IsControl(c))
                {
                    result.Append(KanjiNumeralsToDigits(segment.ToString()));
                    segment.Clear();
                    continue;
                }

                segment.Append(c);
            }

            result.Append(KanjiNumeralsToDigits(segment.ToString()));
            return result.ToString();
        }

        // 中で Normalize しないのは、候補の書き方を読み込みで 1 度だけそろえておき、照らすたびにそろえ直さないため。
        public static float Similarity(string a, string b, float nearSoundCost)
        {
            if (a == null)
            {
                throw new ArgumentNullException(nameof(a));
            }

            if (b == null)
            {
                throw new ArgumentNullException(nameof(b));
            }

            SpecGuard.Fraction(nearSoundCost, nameof(nearSoundCost));
            var longest = Math.Max(a.Length, b.Length);
            if (longest == 0)
            {
                return 1f;
            }

            var distance = Distance(a, b, nearSoundCost);
            return Math.Max(0f, 1f - (distance / longest));
        }

        private static float Distance(string a, string b, float near)
        {
            var previous = new float[b.Length + 1];
            var current = new float[b.Length + 1];
            for (var j = 1; j <= b.Length; j++)
            {
                previous[j] = previous[j - 1] + GapCost(b[j - 1], near);
            }

            for (var i = 1; i <= a.Length; i++)
            {
                current[0] = previous[0] + GapCost(a[i - 1], near);
                for (var j = 1; j <= b.Length; j++)
                {
                    var replace = previous[j - 1] + ReplaceCost(a[i - 1], b[j - 1], near);
                    var delete = previous[j] + GapCost(a[i - 1], near);
                    var insert = current[j - 1] + GapCost(b[j - 1], near);
                    current[j] = Math.Min(replace, Math.Min(delete, insert));
                }

                var swap = previous;
                previous = current;
                current = swap;
            }

            return previous[b.Length];
        }

        // 伸ばす音と促音は認識器が落としたり足したりしやすいので、抜けても近い音と同じだけにする。
        private static float GapCost(char c, float near)
        {
            return c == LongVowelMark || c == 'っ' ? near : 1f;
        }

        private static float ReplaceCost(char a, char b, float near)
        {
            if (a == b)
            {
                return 0f;
            }

            return BaseKana(a) == BaseKana(b) ? near : 1f;
        }

        private static char BaseKana(char c)
        {
            var at = _nearKana.IndexOf(c, StringComparison.Ordinal);
            return at < 0 ? c : _nearKanaBases[at];
        }

        private static char Fold(string text, int index, out int used)
        {
            used = 1;
            var c = text[index];
            if (c >= _fullWidthAsciiFirst && c <= _fullWidthAsciiLast)
            {
                return char.ToLowerInvariant((char)(c - _fullWidthAsciiOffset));
            }

            if (c >= _halfWidthKatakanaFirst && c <= _halfWidthKatakanaLast)
            {
                c = _fullWidthKatakana[c - _halfWidthKatakanaFirst];
            }

            // 濁点を別の文字で書いたもの (半角・全角・結合文字) は、前の字と合わせて 1 文字にする。
            if (index + 1 < text.Length)
            {
                var mark = text[index + 1];
                if (IsVoicedMark(mark))
                {
                    if (c == 'ウ' || c == 'う')
                    {
                        used = 2;
                        c = 'ゔ';
                    }
                    else if (_voicedBases.Contains(c))
                    {
                        used = 2;
                        c = (char)(c + 1);
                    }
                }
                else if (IsSemiVoicedMark(mark) && _semiVoicedBases.Contains(c))
                {
                    used = 2;
                    c = (char)(c + 2);
                }
            }

            if (c >= _katakanaFirst && c <= _katakanaLast)
            {
                return (char)(c - _katakanaToHiragana);
            }

            return char.ToLowerInvariant(c);
        }

        private static bool IsVoicedMark(char c)
        {
            return c == 'ﾞ' || c == '゛' || c == '゙';
        }

        private static bool IsSemiVoicedMark(char c)
        {
            return c == 'ﾟ' || c == '゜' || c == '゚';
        }

        // 「二十三」のような位取りの書き方も「二〇二六」のような並べる書き方も数字にする。
        // 「百」「千」「万」だけの並びは「千葉」のような語の一部であることが多いので数にしない。
        private static string KanjiNumeralsToDigits(string text)
        {
            var result = new StringBuilder(text.Length);
            var i = 0;
            while (i < text.Length)
            {
                if (!IsKanjiNumeral(text[i]))
                {
                    result.Append(text[i]);
                    i++;
                    continue;
                }

                var start = i;
                while (i < text.Length && IsKanjiNumeral(text[i]))
                {
                    i++;
                }

                var run = text.Substring(start, i - start);
                result.Append(HasDigitOrTen(run) ? RunToDigits(run) : run);
            }

            return result.ToString();
        }

        private static bool IsKanjiNumeral(char c)
        {
            return KanjiDigit(c) >= 0 || c == _kanjiTen || c == _kanjiHundred || c == _kanjiThousand || c == _kanjiTenThousand;
        }

        private static bool HasDigitOrTen(string run)
        {
            foreach (var c in run)
            {
                if (KanjiDigit(c) >= 0 || c == _kanjiTen)
                {
                    return true;
                }
            }

            return false;
        }

        private static int KanjiDigit(char c)
        {
            return c == _kanjiZero ? 0 : _kanjiDigits.IndexOf(c, StringComparison.Ordinal);
        }

        private static string RunToDigits(string run)
        {
            var positional = true;
            foreach (var c in run)
            {
                if (KanjiDigit(c) < 0)
                {
                    positional = false;
                    break;
                }
            }

            if (positional)
            {
                var digits = new StringBuilder(run.Length);
                foreach (var c in run)
                {
                    digits.Append((char)('0' + KanjiDigit(c)));
                }

                return digits.ToString();
            }

            long total = 0;
            long section = 0;
            long pending = -1;
            foreach (var c in run)
            {
                var digit = KanjiDigit(c);
                if (digit >= 0)
                {
                    pending = pending < 0 ? digit : (pending * 10) + digit;
                    continue;
                }

                if (c == _kanjiTenThousand)
                {
                    section += Math.Max(pending, 0);
                    total += (section == 0 ? 1 : section) * 10000;
                    section = 0;
                }
                else
                {
                    var unit = c == _kanjiTen ? 10 : c == _kanjiHundred ? 100 : 1000;
                    section += (pending < 0 ? 1 : pending) * unit;
                }

                pending = -1;
            }

            total += section + Math.Max(pending, 0);
            return total.ToString(CultureInfo.InvariantCulture);
        }
    }
}
