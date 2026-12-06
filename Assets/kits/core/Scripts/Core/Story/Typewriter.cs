using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    // 1 文字を char でなく書記素 (結合文字・サロゲートペアを 1 つ) で数えるのは、絵文字や濁点の結合文字を半分だけ見せないため。
    public sealed class Typewriter
    {
        private TypewriterSpec _spec;
        private int[] _starts = Array.Empty<int>();
        private double[] _times = Array.Empty<double>();
        private double _elapsed;
        private bool _completed;

        public Typewriter(TypewriterSpec spec = null)
        {
            _spec = spec ?? TypewriterSpec.Default;
        }

        // 設定画面で速さを変えたら、見せている文にもすぐ効かせる。
        public TypewriterSpec Spec
        {
            get => _spec;
            set
            {
                _spec = value ?? throw new ArgumentNullException(nameof(value));
                _times = Times(Text, _starts, _spec);
            }
        }

        public string Text { get; private set; } = string.Empty;

        public float Elapsed => (float)_elapsed;

        public int CharacterCount => _starts.Length;

        public int VisibleCharacters => _completed ? _starts.Length : CountAt(_times, _elapsed);

        // Text の先頭から見せる char の数。Text.Substring(0, VisibleLength) が見せる文になる。
        public int VisibleLength => LengthOf(Text, _starts, VisibleCharacters);

        public string VisibleText => Text.Substring(0, VisibleLength);

        public bool IsComplete => VisibleCharacters == _starts.Length;

        // 最後の文字が出るまでの秒
        public float Duration => _times.Length == 0 ? 0f : (float)_times[_times.Length - 1];

        public void Begin(string text)
        {
            Text = text ?? throw new ArgumentNullException(nameof(text));
            _starts = StringInfo.ParseCombiningCharacters(text);
            _times = Times(text, _starts, _spec);
            _elapsed = 0d;
            _completed = false;
        }

        public void Tick(float seconds)
        {
            _elapsed += SpecGuard.NonNegativeFinite(seconds, nameof(seconds));
        }

        // 全文をすぐ見せる。
        public void Complete()
        {
            _completed = true;
        }

        public static int VisibleLengthAt(string text, TypewriterSpec spec, float seconds)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            SpecGuard.NonNegativeFinite(seconds, nameof(seconds));
            var starts = StringInfo.ParseCombiningCharacters(text);
            var times = Times(text, starts, spec ?? TypewriterSpec.Default);
            return LengthOf(text, starts, CountAt(times, seconds));
        }

        public static float DurationOf(string text, TypewriterSpec spec)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            var starts = StringInfo.ParseCombiningCharacters(text);
            var times = Times(text, starts, spec ?? TypewriterSpec.Default);
            return times.Length == 0 ? 0f : (float)times[times.Length - 1];
        }

        // 足し続けると誤差がたまるので、文字の番号と止めた回数から毎回掛けて求める。
        private static double[] Times(string text, int[] starts, TypewriterSpec spec)
        {
            var times = new double[starts.Length];
            if (spec.IsInstant || starts.Length == 0)
            {
                return times;
            }

            var punctuation = Elements(spec.Punctuation);
            var interval = 1d / spec.CharactersPerSecond;
            var pauses = 0;
            var previousIsPunctuation = punctuation.Contains(ElementAt(text, starts, 0));
            for (var i = 1; i < starts.Length; i++)
            {
                var isPunctuation = punctuation.Contains(ElementAt(text, starts, i));
                if (previousIsPunctuation && !isPunctuation)
                {
                    pauses++;
                }

                times[i] = (i * interval) + (pauses * (double)spec.PunctuationPauseSeconds);
                previousIsPunctuation = isPunctuation;
            }

            return times;
        }

        private static int CountAt(double[] times, double seconds)
        {
            var count = 0;
            while (count < times.Length && times[count] <= seconds)
            {
                count++;
            }

            return count;
        }

        private static int LengthOf(string text, int[] starts, int count)
        {
            return count >= starts.Length ? text.Length : starts[count];
        }

        private static string ElementAt(string text, int[] starts, int index)
        {
            var end = index + 1 < starts.Length ? starts[index + 1] : text.Length;
            return text.Substring(starts[index], end - starts[index]);
        }

        private static HashSet<string> Elements(string text)
        {
            var starts = StringInfo.ParseCombiningCharacters(text);
            var set = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < starts.Length; i++)
            {
                set.Add(ElementAt(text, starts, i));
            }

            return set;
        }
    }
}
