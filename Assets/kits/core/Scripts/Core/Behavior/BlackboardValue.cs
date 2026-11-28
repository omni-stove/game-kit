using System;
using System.Globalization;

namespace GameKit.Core
{
    public readonly struct BlackboardValue : IEquatable<BlackboardValue>
    {
        private readonly bool _bool;
        private readonly int _int;
        private readonly float _float;
        private readonly string _text;

        private BlackboardValue(BlackboardValueKind kind, bool boolValue, int intValue, float floatValue, string textValue)
        {
            Kind = kind;
            _bool = boolValue;
            _int = intValue;
            _float = floatValue;
            _text = textValue;
        }

        public BlackboardValueKind Kind { get; }

        public bool IsSet => Kind != BlackboardValueKind.None;

        public static BlackboardValue FromBool(bool value) => new BlackboardValue(BlackboardValueKind.Bool, value, 0, 0f, null);

        public static BlackboardValue FromInt(int value) => new BlackboardValue(BlackboardValueKind.Int, false, value, 0f, null);

        public static BlackboardValue FromFloat(float value) => new BlackboardValue(BlackboardValueKind.Float, false, 0, value, null);

        public static BlackboardValue FromText(string value)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            return new BlackboardValue(BlackboardValueKind.Text, false, 0, 0f, value);
        }

        public bool AsBool()
        {
            Expect(BlackboardValueKind.Bool);
            return _bool;
        }

        public int AsInt()
        {
            Expect(BlackboardValueKind.Int);
            return _int;
        }

        // 整数で書いた調整値 ("range": 5) を小数としても読めるよう、Int は Float に広げて返す。
        public float AsFloat()
        {
            if (Kind == BlackboardValueKind.Int)
            {
                return _int;
            }

            Expect(BlackboardValueKind.Float);
            return _float;
        }

        public string AsText()
        {
            Expect(BlackboardValueKind.Text);
            return _text;
        }

        public bool Equals(BlackboardValue other)
        {
            if (Kind != other.Kind)
            {
                return false;
            }

            switch (Kind)
            {
                case BlackboardValueKind.Bool:
                    return _bool == other._bool;
                case BlackboardValueKind.Int:
                    return _int == other._int;
                case BlackboardValueKind.Float:
                    return _float.Equals(other._float);
                case BlackboardValueKind.Text:
                    return string.Equals(_text, other._text, StringComparison.Ordinal);
                default:
                    return true;
            }
        }

        public static bool operator ==(BlackboardValue left, BlackboardValue right) => left.Equals(right);

        public static bool operator !=(BlackboardValue left, BlackboardValue right) => !left.Equals(right);

        public override bool Equals(object obj) => obj is BlackboardValue other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = (int)Kind * 397;
                switch (Kind)
                {
                    case BlackboardValueKind.Bool:
                        return hash ^ (_bool ? 1 : 0);
                    case BlackboardValueKind.Int:
                        return hash ^ _int;
                    case BlackboardValueKind.Float:
                        return hash ^ _float.GetHashCode();
                    case BlackboardValueKind.Text:
                        return hash ^ StringComparer.Ordinal.GetHashCode(_text);
                    default:
                        return hash;
                }
            }
        }

        public override string ToString()
        {
            switch (Kind)
            {
                case BlackboardValueKind.Bool:
                    return _bool ? "true" : "false";
                case BlackboardValueKind.Int:
                    return _int.ToString(CultureInfo.InvariantCulture);
                case BlackboardValueKind.Float:
                    return _float.ToString("R", CultureInfo.InvariantCulture);
                case BlackboardValueKind.Text:
                    return "\"" + _text + "\"";
                default:
                    return "(none)";
            }
        }

        private void Expect(BlackboardValueKind kind)
        {
            if (Kind != kind)
            {
                throw new InvalidOperationException("the value is " + Kind + ", not " + kind);
            }
        }
    }
}
