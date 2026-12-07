using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    // 条件や行動の節に書ける引数 1 つの決まり。数か、決まった文字列のどれかを受ける。
    public sealed class BehaviorArgRule
    {
        private readonly float _min;
        private readonly bool _minInclusive;
        private readonly float _max;
        private readonly bool _maxInclusive;
        private readonly IReadOnlyList<string> _texts;

        private BehaviorArgRule(string name, float min, bool minInclusive, float max, bool maxInclusive, IReadOnlyList<string> texts, string requirement)
        {
            Name = name;
            _min = min;
            _minInclusive = minInclusive;
            _max = max;
            _maxInclusive = maxInclusive;
            _texts = texts;
            Requirement = requirement;
        }

        public string Name { get; }

        public bool IsText => _texts != null;

        public IReadOnlyList<string> Texts => _texts ?? Array.Empty<string>();

        public string Requirement { get; }

        public static BehaviorArgRule Positive(string name)
        {
            return Number(name, 0f, false, float.PositiveInfinity, false);
        }

        public static BehaviorArgRule AtLeastZero(string name)
        {
            return Number(name, 0f, true, float.PositiveInfinity, false);
        }

        public static BehaviorArgRule Fraction(string name)
        {
            return Number(name, 0f, false, 1f, true);
        }

        // 上を決めないときは max に float.PositiveInfinity を渡す。無限大そのものは maxInclusive を true にしない限り断る。
        public static BehaviorArgRule Number(string name, float min, bool minInclusive, float max, bool maxInclusive)
        {
            var key = NameOf(name);
            if (float.IsNaN(min) || float.IsInfinity(min))
            {
                throw new ArgumentOutOfRangeException(nameof(min), min, "min must be finite");
            }

            if (float.IsNaN(max) || float.IsNegativeInfinity(max))
            {
                throw new ArgumentOutOfRangeException(nameof(max), max, "max must be a number above min or positive infinity");
            }

            if (max < min || (max == min && !(minInclusive && maxInclusive)))
            {
                throw new ArgumentException("arg '" + key + "' accepts no number between " + Format(min) + " and " + Format(max), nameof(max));
            }

            return new BehaviorArgRule(key, min, minInclusive, max, maxInclusive, null, DescribeRange(min, minInclusive, max, maxInclusive));
        }

        public static BehaviorArgRule OneOf(string name, IEnumerable<string> texts)
        {
            var key = NameOf(name);
            if (texts == null)
            {
                throw new ArgumentNullException(nameof(texts));
            }

            var list = new List<string>();
            foreach (var text in texts)
            {
                if (text == null)
                {
                    throw new ArgumentException("arg '" + key + "' lists a null text", nameof(texts));
                }

                if (list.Contains(text))
                {
                    throw new ArgumentException("arg '" + key + "' lists '" + text + "' more than once", nameof(texts));
                }

                list.Add(text);
            }

            if (list.Count == 0)
            {
                throw new ArgumentException("arg '" + key + "' must list at least one text", nameof(texts));
            }

            return new BehaviorArgRule(key, 0f, false, 0f, false, list.AsReadOnly(), "one of " + string.Join(", ", list));
        }

        public static BehaviorArgRule OneOf(string name, params string[] texts)
        {
            return OneOf(name, (IEnumerable<string>)texts);
        }

        public bool Accepts(BlackboardValue value)
        {
            if (IsText)
            {
                return value.Kind == BlackboardValueKind.Text && Contains(_texts, value.AsText());
            }

            if (value.Kind != BlackboardValueKind.Int && value.Kind != BlackboardValueKind.Float)
            {
                return false;
            }

            var number = value.AsFloat();
            var aboveMin = _minInclusive ? number >= _min : number > _min;
            var belowMax = _maxInclusive ? number <= _max : number < _max;
            return aboveMin && belowMax;
        }

        // 受けられるなら null。数を待つ引数に数でない値が来たときは、範囲より先に数でないことを伝える。
        public string Problem(BlackboardValue value)
        {
            if (Accepts(value))
            {
                return null;
            }

            var isNumber = value.Kind == BlackboardValueKind.Int || value.Kind == BlackboardValueKind.Float;
            var requirement = !IsText && !isNumber ? "a number" : Requirement;
            return "must be " + requirement + ", but is " + value;
        }

        internal static bool Contains(IReadOnlyList<string> keys, string key)
        {
            foreach (var known in keys)
            {
                if (string.Equals(known, key, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static string NameOf(string name)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            if (name.Trim().Length == 0)
            {
                throw new ArgumentException("an arg name must not be blank", nameof(name));
            }

            return name;
        }

        private static string DescribeRange(float min, bool minInclusive, float max, bool maxInclusive)
        {
            var unbounded = float.IsPositiveInfinity(max) && !maxInclusive;
            if (unbounded && min == 0f && !minInclusive)
            {
                return "positive";
            }

            var lower = minInclusive ? Format(min) + " or more" : "greater than " + Format(min);
            if (unbounded)
            {
                return lower;
            }

            return lower + " and " + (maxInclusive ? "at most " : "less than ") + Format(max);
        }

        private static string Format(float value)
        {
            return value.ToString("R", CultureInfo.InvariantCulture);
        }
    }
}
