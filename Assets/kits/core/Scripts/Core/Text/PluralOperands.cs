using System;
using System.Globalization;

namespace GameKit.Core
{
    // 数を 1 つの double で持たず CLDR の n・i・v・w・f・t に分けるのは、ru の "1.5" (other) と "1" (one) のように
    // 小数の桁の有る無しで形が変わる言語があるため。
    public readonly struct PluralOperands : IEquatable<PluralOperands>
    {
        // decimal に収まらない大きな数は小数部を持たない整数として扱う。それより先は桁が正しく取れないため。
        private const double _largestExact = 7.9e28;

        public PluralOperands(double n, long i, int v, int w, long f, long t)
        {
            N = n;
            I = i;
            V = v;
            W = w;
            F = f;
            T = t;
        }

        public double N { get; }

        public long I { get; }

        public int V { get; }

        public int W { get; }

        public long F { get; }

        public long T { get; }

        // NaN と無限大はどの規則にも合わない数にし、other を選ばせる。
        public bool IsFinite => !double.IsNaN(N) && !double.IsInfinity(N);

        public static PluralOperands Of(long value)
        {
            var abs = value == long.MinValue ? long.MaxValue : Math.Abs(value);
            return new PluralOperands(abs, abs, 0, 0, 0, 0);
        }

        // 2 進の double を 10 進の見た目に直すのは、1.5 が 1.5 の桁として規則に掛かるようにするため。
        public static PluralOperands Of(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                return new PluralOperands(double.NaN, 0, 0, 0, 0, 0);
            }

            var abs = Math.Abs(value);
            if (abs >= _largestExact)
            {
                var whole = abs >= long.MaxValue ? long.MaxValue : (long)abs;
                return new PluralOperands(Math.Floor(abs), whole, 0, 0, 0, 0);
            }

            return Of((decimal)abs);
        }

        // float を double に広げてから見ると 1.1f が 1.10000002384186 の桁になるので、float の精度 (7 桁) のまま 10 進に直す。
        public static PluralOperands Of(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || Math.Abs(value) >= _largestExact)
            {
                return Of((double)value);
            }

            return Of(DecimalOf(value));
        }

        // (decimal)float は実行環境 (Mono など) によっては 7 桁に丸めないため、7 桁の文字を経由して直す。
        internal static decimal DecimalOf(float value)
        {
            return decimal.Parse(value.ToString("G7", CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        public static PluralOperands Of(decimal value)
        {
            var text = Math.Abs(value).ToString(CultureInfo.InvariantCulture);
            var point = text.IndexOf('.');
            var integerText = point < 0 ? text : text.Substring(0, point);
            var fractionText = point < 0 ? string.Empty : text.Substring(point + 1);
            var trimmed = fractionText.TrimEnd('0');
            return new PluralOperands(
                (double)Math.Abs(value),
                ParseCapped(integerText),
                fractionText.Length,
                trimmed.Length,
                ParseCapped(fractionText),
                ParseCapped(trimmed));
        }

        // 呼び出し側が数をそのまま渡せるよう、数の型から暗黙に変える。int を別に置くのは long と float のどちらを通るかで迷わせないため。
        public static implicit operator PluralOperands(int value) => Of(value);

        public static implicit operator PluralOperands(long value) => Of(value);

        public static implicit operator PluralOperands(float value) => Of(value);

        public static implicit operator PluralOperands(double value) => Of(value);

        public static implicit operator PluralOperands(decimal value) => Of(value);

        public bool Equals(PluralOperands other)
        {
            return N.Equals(other.N) && I == other.I && V == other.V && W == other.W && F == other.F && T == other.T;
        }

        public override bool Equals(object obj)
        {
            return obj is PluralOperands other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(N, I, V, W, F, T);
        }

        public static bool operator ==(PluralOperands left, PluralOperands right) => left.Equals(right);

        public static bool operator !=(PluralOperands left, PluralOperands right) => !left.Equals(right);

        public override string ToString()
        {
            return string.Format(CultureInfo.InvariantCulture, "n={0} i={1} v={2} w={3} f={4} t={5}", N, I, V, W, F, T);
        }

        private static long ParseCapped(string digits)
        {
            if (digits.Length == 0)
            {
                return 0;
            }

            return long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) ? parsed : long.MaxValue;
        }
    }
}
