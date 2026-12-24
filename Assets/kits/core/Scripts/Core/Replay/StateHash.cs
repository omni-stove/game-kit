using System;

namespace GameKit.Core
{
    // GetHashCode は実行環境 (Mono と .NET、プロセスごとの乱数の種) で値が変わりうるので使わず、HashRandom.Mix だけで混ぜる。
    // 記録と再生を別の端末で比べても同じ値になるよう、値を足した順にだけ依存させる。
    public readonly struct StateHash : IEquatable<StateHash>
    {
        // string の null と空を分けるため、長さの代わりに足す。
        private const ulong _nullText = ulong.MaxValue;

        public StateHash(ulong value)
        {
            Value = value;
        }

        public static StateHash Empty => default;

        public ulong Value { get; }

        public StateHash Add(ulong value)
        {
            return new StateHash(HashRandom.Mix(Value ^ value));
        }

        public StateHash Add(long value)
        {
            return Add(unchecked((ulong)value));
        }

        public StateHash Add(int value)
        {
            return Add((ulong)(uint)value);
        }

        public StateHash Add(uint value)
        {
            return Add((ulong)value);
        }

        public StateHash Add(bool value)
        {
            return Add(value ? 1UL : 0UL);
        }

        // 丸めると記録と再生のわずかなずれを見逃すので、ビットのまま足す (0 と -0 も別の値になる)。
        public StateHash Add(float value)
        {
            return Add((ulong)(uint)BitConverter.SingleToInt32Bits(value));
        }

        public StateHash Add(double value)
        {
            return Add(BitConverter.DoubleToInt64Bits(value));
        }

        public StateHash Add(string value)
        {
            if (value == null)
            {
                return Add(_nullText);
            }

            var hash = Add((ulong)value.Length);
            var i = 0;
            for (; i + 4 <= value.Length; i += 4)
            {
                hash = hash.Add(value[i] | ((ulong)value[i + 1] << 16) | ((ulong)value[i + 2] << 32) | ((ulong)value[i + 3] << 48));
            }

            if (i < value.Length)
            {
                ulong rest = 0;
                for (var shift = 0; i < value.Length; i++, shift += 16)
                {
                    rest |= (ulong)value[i] << shift;
                }

                hash = hash.Add(rest);
            }

            return hash;
        }

        public bool Equals(StateHash other)
        {
            return Value == other.Value;
        }

        public override bool Equals(object obj)
        {
            return obj is StateHash other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Value.GetHashCode();
        }

        public static bool operator ==(StateHash left, StateHash right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(StateHash left, StateHash right)
        {
            return !left.Equals(right);
        }

        public override string ToString()
        {
            return Value.ToString("X16", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
