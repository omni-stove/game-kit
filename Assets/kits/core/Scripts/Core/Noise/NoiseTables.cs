using System;

namespace GameKit.Core
{
    internal static class NoiseTables
    {
        public const int RandomVectorCount = 256;

        private const int _gradientRepeats = 5;

        // 元の Gradients2D は 15 度おきの 24 の向きを 5 回並べ、8 つを足した 128 個なので、256 個の数を書き写さず組み立てる。
        private static readonly float[] _circle2D =
        {
            0.130526192220052f, 0.99144486137381f, 0.38268343236509f, 0.923879532511287f, 0.608761429008721f, 0.793353340291235f, 0.793353340291235f, 0.608761429008721f,
            0.923879532511287f, 0.38268343236509f, 0.99144486137381f, 0.130526192220051f, 0.99144486137381f, -0.130526192220051f, 0.923879532511287f, -0.38268343236509f,
            0.793353340291235f, -0.60876142900872f, 0.608761429008721f, -0.793353340291235f, 0.38268343236509f, -0.923879532511287f, 0.130526192220052f, -0.99144486137381f,
            -0.130526192220052f, -0.99144486137381f, -0.38268343236509f, -0.923879532511287f, -0.608761429008721f, -0.793353340291235f, -0.793353340291235f, -0.608761429008721f,
            -0.923879532511287f, -0.38268343236509f, -0.99144486137381f, -0.130526192220052f, -0.99144486137381f, 0.130526192220051f, -0.923879532511287f, 0.38268343236509f,
            -0.793353340291235f, 0.608761429008721f, -0.608761429008721f, 0.793353340291235f, -0.38268343236509f, 0.923879532511287f, -0.130526192220052f, 0.99144486137381f,
        };

        private static readonly float[] _circleTail2D =
        {
            0.38268343236509f, 0.923879532511287f, 0.923879532511287f, 0.38268343236509f, 0.923879532511287f, -0.38268343236509f, 0.38268343236509f, -0.923879532511287f,
            -0.38268343236509f, -0.923879532511287f, -0.923879532511287f, -0.38268343236509f, -0.923879532511287f, 0.38268343236509f, -0.38268343236509f, 0.923879532511287f,
        };

        // 元の Gradients3D も立方体の 12 の辺の向きを 5 回並べ、4 つを足した 64 個なので組み立てる。
        private static readonly float[] _edges3D =
        {
            0, 1, 1, 0, 0, -1, 1, 0, 0, 1, -1, 0, 0, -1, -1, 0,
            1, 0, 1, 0, -1, 0, 1, 0, 1, 0, -1, 0, -1, 0, -1, 0,
            1, 1, 0, 0, -1, 1, 0, 0, 1, -1, 0, 0, -1, -1, 0, 0,
        };

        private static readonly float[] _edgesTail3D =
        {
            1, 1, 0, 0, 0, -1, 1, 0, -1, 1, 0, 0, 0, -1, -1, 0,
        };

        public static readonly float[] Gradients2D = Repeat(_circle2D, _gradientRepeats, _circleTail2D);

        public static readonly float[] Gradients3D = Repeat(_edges3D, _gradientRepeats, _edgesTail3D);

        // 元の RandVecs2D・RandVecs3D は乱数で作った値をそのまま書いた表で、この移植には写していない。
        // 代わりに同じ性質 (長さ 1 の向きを 256 個) の表を決まった手順で作るので、Cellular の揺らぎとドメインワープの値は元と一致しない。
        // 三角関数は実行環境で最後の桁が変わりうるので、四則と平方根 (IEEE 754 で丸めが決まっている) だけで作る。
        public static readonly float[] RandomVectors2D = UnitVectors(2, 0x2D2D2D2Du);

        public static readonly float[] RandomVectors3D = UnitVectors(3, 0x3D3D3D3Du);

        private static float[] Repeat(float[] block, int times, float[] tail)
        {
            var table = new float[(block.Length * times) + tail.Length];
            for (var i = 0; i < times; i++)
            {
                Array.Copy(block, 0, table, i * block.Length, block.Length);
            }

            Array.Copy(tail, 0, table, block.Length * times, tail.Length);
            return table;
        }

        // 3 次元の表は元と同じく 4 つずつ並べ、添字を & (255 << 2) で引けるようにする。
        private static float[] UnitVectors(int dimensions, uint salt)
        {
            var stride = dimensions == 3 ? 4 : 2;
            var table = new float[RandomVectorCount * stride];
            var state = salt;
            for (var i = 0; i < RandomVectorCount; i++)
            {
                double x;
                double y;
                double z;
                double lengthSquared;

                // 正方形の中から円 (球) の中の点だけを拾い、向きが角に寄らないようにする。
                while (true)
                {
                    x = NextSigned(ref state);
                    y = NextSigned(ref state);
                    z = dimensions == 3 ? NextSigned(ref state) : 0d;
                    lengthSquared = (x * x) + (y * y) + (z * z);
                    if (lengthSquared <= 1d && lengthSquared >= 1e-4)
                    {
                        break;
                    }
                }

                var length = Math.Sqrt(lengthSquared);
                table[i * stride] = (float)(x / length);
                table[(i * stride) + 1] = (float)(y / length);
                if (dimensions == 3)
                {
                    table[(i * stride) + 2] = (float)(z / length);
                }
            }

            return table;
        }

        private static double NextSigned(ref uint state)
        {
            unchecked
            {
                state = (state * 1664525u) + 1013904223u;
            }

            return ((state >> 8) * (2d / 16777216d)) - 1d;
        }
    }
}
