namespace GameKit.Core
{
    // System.Random は実装 (Mono と .NET) で列が変わりうるので使わず、整数の演算だけで決める (端末やサーバーで同じ値にそろえるため)。
    public static class HashRandom
    {
        public const ulong Golden = 0x9E3779B97F4A7C15UL;

        public const ulong SubIndexMultiplier = 0xD1B54A32D192ED03UL;

        // 上位 53 ビットだけを使うのは、double の仮数に収まらない桁を残すと丸めで 1.0 になり [0, 1) を外れうるため。
        private const double _unitScale = 1.0 / 9007199254740992.0;

        // SplitMix64 の仕上げ。近い入力 (連番) からでも偏りの無い値を出す。
        public static ulong Mix(ulong z)
        {
            unchecked
            {
                z += Golden;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        // SplitMix64 の列の次の値。state を進める。
        public static ulong Next(ref ulong state)
        {
            unchecked
            {
                var value = Mix(state);
                state += Golden;
                return value;
            }
        }

        public static ulong Hash(int key, int index, ulong stream)
        {
            unchecked
            {
                return Mix(Mix(Pack(key, index)) ^ (stream * Golden));
            }
        }

        public static ulong Hash(int key, int index, int subIndex, ulong stream)
        {
            unchecked
            {
                var x = Mix(Pack(key, index));
                x = Mix(x ^ ((ulong)(uint)subIndex * SubIndexMultiplier));
                return Mix(x ^ (stream * Golden));
            }
        }

        public static double Unit(ulong bits)
        {
            return (bits >> 11) * _unitScale;
        }

        public static double Sample(int key, int index, ulong stream)
        {
            return Unit(Hash(key, index, stream));
        }

        public static double Sample(int key, int index, int subIndex, ulong stream)
        {
            return Unit(Hash(key, index, subIndex, stream));
        }

        private static ulong Pack(int key, int index)
        {
            return ((ulong)(uint)key << 32) | (uint)index;
        }
    }
}
