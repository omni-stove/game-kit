using System;
using System.Globalization;

namespace GameKit.Core
{
    // 言語ごとの複数形の規則と、数値・日付の書式。GameLanguageList の data から作る。
    // 区切りと日付の形を CultureInfo に任せきりにしないのは、プラットフォームの地域データ (ICU の版や IL2CPP の不変モード) で
    // 同じ言語でも空白の文字や日付の並びが変わり、data に書いた形で決めたいため。書かなかった所だけ CultureInfo から取る。
    public sealed class LanguageRules
    {
        public const int MaxDecimals = 9;

        // 桁を指定しない {0:n} の小数は、ここまでの桁で丸め、末尾の 0 を落とす。
        public const int DefaultFloatDecimals = 3;

        public const string NumberSpec = "n";
        public const string ShortDateSpec = "d";
        public const string LongDateSpec = "D";
        public const string ShortTimeSpec = "t";
        public const string LongTimeSpec = "T";
        public const string DateTimeSpec = "g";

        // 末尾の 0 を落とすのに decimal を通すので、decimal に入らない大きさの数は小数なしで書く。
        private const double _decimalLimit = 7.9e28;

        private static readonly DateTime _sampleDate = new DateTime(2001, 2, 3, 4, 5, 6, DateTimeKind.Unspecified);

        public LanguageRules(
            PluralRules plural = null,
            string culture = null,
            string decimalSeparator = null,
            string groupSeparator = null,
            string shortDatePattern = null,
            string longDatePattern = null,
            string shortTimePattern = null,
            string longTimePattern = null)
        {
            Plural = plural ?? PluralRules.OtherOnly;
            if (culture != null && !TryFindCulture(culture, out _))
            {
                throw new ArgumentException($"'{culture}' is not a culture this platform knows", nameof(culture));
            }

            CultureName = culture ?? string.Empty;
            var baseCulture = culture == null ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(culture);

            var number = (NumberFormatInfo)baseCulture.NumberFormat.Clone();
            if (decimalSeparator != null)
            {
                if (decimalSeparator.Length == 0)
                {
                    throw new ArgumentException("the decimal separator must not be empty", nameof(decimalSeparator));
                }

                number.NumberDecimalSeparator = decimalSeparator;
            }

            if (groupSeparator != null)
            {
                number.NumberGroupSeparator = groupSeparator;
            }

            var date = (DateTimeFormatInfo)baseCulture.DateTimeFormat.Clone();
            date.ShortDatePattern = CheckPattern(shortDatePattern, date.ShortDatePattern, date, nameof(shortDatePattern));
            date.LongDatePattern = CheckPattern(longDatePattern, date.LongDatePattern, date, nameof(longDatePattern));
            date.ShortTimePattern = CheckPattern(shortTimePattern, date.ShortTimePattern, date, nameof(shortTimePattern));
            date.LongTimePattern = CheckPattern(longTimePattern, date.LongTimePattern, date, nameof(longTimePattern));

            NumberFormat = NumberFormatInfo.ReadOnly(number);
            DateFormat = DateTimeFormatInfo.ReadOnly(date);
        }

        public static LanguageRules Invariant { get; } = new LanguageRules();

        public PluralRules Plural { get; }

        // 空はどの地域にも寄らない書式 (InvariantCulture) を土台にしたことを表す。
        public string CultureName { get; }

        public NumberFormatInfo NumberFormat { get; }

        public DateTimeFormatInfo DateFormat { get; }

        public static bool TryFindCulture(string name, out CultureInfo culture)
        {
            culture = null;
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            try
            {
                culture = CultureInfo.GetCultureInfo(name);
                return true;
            }
            catch (ArgumentException)
            {
                // CultureNotFoundException のほか、名前に使えない文字があると ArgumentException そのものが来るプラットフォームがある
                culture = null;
                return false;
            }
        }

        public PluralCategory PluralOf(PluralOperands count)
        {
            return Plural.Select(count);
        }

        public string FormatNumber(long value)
        {
            return value.ToString("N0", NumberFormat);
        }

        public string FormatNumber(double value, int decimals)
        {
            return value.ToString("N" + CheckDecimals(decimals), NumberFormat);
        }

        public string FormatNumber(float value, int decimals)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || Math.Abs(value) >= _decimalLimit)
            {
                return FormatNumber((double)value, decimals);
            }

            // float を double に広げると 2 進の値そのもので丸めるため、G7 経由の 10 進に直す。
            return PluralOperands.DecimalOf(value).ToString("N" + CheckDecimals(decimals), NumberFormat);
        }

        public string FormatNumber(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || Math.Abs(value) >= _decimalLimit)
            {
                return value.ToString("N0", NumberFormat);
            }

            return FormatTrimmed((decimal)value);
        }

        public string FormatNumber(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || Math.Abs(value) >= _decimalLimit)
            {
                return FormatNumber((double)value);
            }

            return FormatTrimmed(PluralOperands.DecimalOf(value));
        }

        public string FormatDate(DateTime value, string spec)
        {
            switch (spec)
            {
                case ShortDateSpec:
                    return value.ToString(DateFormat.ShortDatePattern, DateFormat);
                case LongDateSpec:
                    return value.ToString(DateFormat.LongDatePattern, DateFormat);
                case ShortTimeSpec:
                    return value.ToString(DateFormat.ShortTimePattern, DateFormat);
                case LongTimeSpec:
                    return value.ToString(DateFormat.LongTimePattern, DateFormat);
                case DateTimeSpec:
                    return value.ToString(DateFormat.ShortDatePattern, DateFormat) + " " + value.ToString(DateFormat.ShortTimePattern, DateFormat);
                default:
                    throw new ArgumentException($"'{spec}' is not a date format (d, D, t, T or g)", nameof(spec));
            }
        }

        // 文の {0:spec} の spec のうち読めるもの。読めない spec の所は StringTable が前と同じく文字のまま残す。
        public static bool IsKnownSpec(string spec)
        {
            return IsDateSpec(spec) || TryReadNumberSpec(spec, out _);
        }

        // 書式の合わない値 (数でない値に n、日付でない値に d など) は false にし、StringTable は書式なしで埋める。
        public bool TryFormat(object value, string spec, out string text)
        {
            text = null;
            if (TryReadNumberSpec(spec, out var decimals))
            {
                switch (value)
                {
                    case int i:
                        text = decimals < 0 ? FormatNumber(i) : FormatNumber((double)i, decimals);
                        return true;
                    case long l:
                        text = decimals < 0 ? FormatNumber(l) : FormatNumber((double)l, decimals);
                        return true;
                    case float f:
                        text = decimals < 0 ? FormatNumber(f) : FormatNumber(f, decimals);
                        return true;
                    case double d:
                        text = decimals < 0 ? FormatNumber(d) : FormatNumber(d, decimals);
                        return true;
                    case decimal m:
                        text = decimals < 0 ? FormatTrimmed(m) : m.ToString("N" + decimals.ToString(CultureInfo.InvariantCulture), NumberFormat);
                        return true;
                    default:
                        return false;
                }
            }

            if (IsDateSpec(spec))
            {
                switch (value)
                {
                    case DateTime dateTime:
                        text = FormatDate(dateTime, spec);
                        return true;
                    case DateTimeOffset offset:
                        text = FormatDate(offset.DateTime, spec);
                        return true;
                    default:
                        return false;
                }
            }

            return false;
        }

        private static bool IsDateSpec(string spec)
        {
            return spec == ShortDateSpec || spec == LongDateSpec || spec == ShortTimeSpec || spec == LongTimeSpec || spec == DateTimeSpec;
        }

        // n は桁を値に任せ (decimals = -1)、n0..n9 は桁を決める。
        private static bool TryReadNumberSpec(string spec, out int decimals)
        {
            decimals = -1;
            if (spec == null || spec.Length == 0 || spec[0] != 'n' || spec.Length > 2)
            {
                return false;
            }

            if (spec.Length == 1)
            {
                return true;
            }

            var digit = spec[1];
            if (digit < '0' || digit > '9')
            {
                return false;
            }

            decimals = digit - '0';
            return true;
        }

        private string FormatTrimmed(decimal value)
        {
            var rounded = Math.Round(value, DefaultFloatDecimals, MidpointRounding.AwayFromZero);
            var scale = 0;
            for (var digits = 1; digits <= DefaultFloatDecimals; digits++)
            {
                if (Math.Round(rounded, digits - 1) != rounded)
                {
                    scale = digits;
                }
            }

            return rounded.ToString("N" + scale.ToString(CultureInfo.InvariantCulture), NumberFormat);
        }

        private static int CheckDecimals(int decimals)
        {
            if (decimals < 0 || decimals > MaxDecimals)
            {
                throw new ArgumentOutOfRangeException(nameof(decimals), decimals, $"decimals must be 0 to {MaxDecimals}");
            }

            return decimals;
        }

        // 誤った形は表示のたびでなく読んだときに見つけたいので、試しに 1 度書いてみる。
        private static string CheckPattern(string pattern, string fallback, DateTimeFormatInfo format, string name)
        {
            if (pattern == null)
            {
                return fallback;
            }

            if (pattern.Trim().Length == 0)
            {
                throw new ArgumentException("a date or time pattern must not be empty", name);
            }

            try
            {
                _ = _sampleDate.ToString(pattern, format);
            }
            catch (FormatException e)
            {
                throw new ArgumentException($"'{pattern}' is not a date or time pattern: {e.Message}", name, e);
            }

            return pattern;
        }
    }
}
