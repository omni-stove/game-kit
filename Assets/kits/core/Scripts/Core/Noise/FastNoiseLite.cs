// FastNoise Lite (https://github.com/Auburn/FastNoiseLite) の C# 版を GameKit.Core へ移したもの。元の使用許諾を下に残す。
//
// MIT License
//
// Copyright(c) 2023 Jordan Peck (jordan.me2@gmail.com)
// Copyright(c) 2023 Contributors
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using System;
using System.Numerics;

namespace GameKit.Core
{
    // ノイズとドメインワープは NoiseSpec で別の節にするので、元の 1 つの FractalType を 2 つに分け、節に無い OpenSimplex2S・ValueCubic は持たない。
    // 値を引く手順と定数は元と比べられるよう、元の式の形のまま残す。
    public sealed partial class FastNoiseLite
    {
        public const int DefaultSeed = 1337;
        public const float DefaultFrequency = 0.01f;
        public const int DefaultOctaves = 3;
        public const float DefaultLacunarity = 2f;
        public const float DefaultGain = 0.5f;
        public const float DefaultWeightedStrength = 0f;
        public const float DefaultPingPongStrength = 2f;
        public const NoiseCellularDistance DefaultCellularDistance = NoiseCellularDistance.EuclideanSq;
        public const NoiseCellularReturn DefaultCellularReturn = NoiseCellularReturn.Distance;
        public const float DefaultCellularJitter = 1f;
        public const float DefaultDomainWarpAmplitude = 1f;

        private const int _primeX = 501125321;
        private const int _primeY = 1136930381;
        private const int _primeZ = 1720413743;

        private int _seed = DefaultSeed;
        private float _frequency = DefaultFrequency;
        private NoiseType _noiseType;
        private NoiseRotation3D _rotation3D;
        private TransformType3D _transformType3D = TransformType3D.DefaultOpenSimplex2;

        private NoiseFractalType _fractalType;
        private int _octaves = DefaultOctaves;
        private float _lacunarity = DefaultLacunarity;
        private float _gain = DefaultGain;
        private float _weightedStrength = DefaultWeightedStrength;
        private float _pingPongStrength = DefaultPingPongStrength;
        private float _fractalBounding = 1 / 1.75f;

        private NoiseCellularDistance _cellularDistance = DefaultCellularDistance;
        private NoiseCellularReturn _cellularReturn = DefaultCellularReturn;
        private float _cellularJitter = DefaultCellularJitter;

        private NoiseWarpType _warpType;
        private NoiseWarpFractalType _warpFractalType;
        private TransformType3D _warpTransformType3D = TransformType3D.DefaultOpenSimplex2;
        private float _warpAmplitude = DefaultDomainWarpAmplitude;

        private enum TransformType3D
        {
            None,
            ImproveXYPlanes,
            ImproveXZPlanes,
            DefaultOpenSimplex2,
        }

        public int Seed
        {
            get => _seed;
            set => _seed = value;
        }

        public float Frequency
        {
            get => _frequency;
            set => _frequency = value;
        }

        public NoiseType NoiseType
        {
            get => _noiseType;
            set
            {
                _noiseType = SpecGuard.Defined(value, nameof(value));
                UpdateTransformType3D();
            }
        }

        public NoiseRotation3D RotationType3D
        {
            get => _rotation3D;
            set
            {
                _rotation3D = SpecGuard.Defined(value, nameof(value));
                UpdateTransformType3D();
                UpdateWarpTransformType3D();
            }
        }

        public NoiseFractalType FractalType
        {
            get => _fractalType;
            set => _fractalType = SpecGuard.Defined(value, nameof(value));
        }

        public int Octaves
        {
            get => _octaves;
            set
            {
                _octaves = value;
                CalculateFractalBounding();
            }
        }

        public float Lacunarity
        {
            get => _lacunarity;
            set => _lacunarity = value;
        }

        public float Gain
        {
            get => _gain;
            set
            {
                _gain = value;
                CalculateFractalBounding();
            }
        }

        public float WeightedStrength
        {
            get => _weightedStrength;
            set => _weightedStrength = value;
        }

        public float PingPongStrength
        {
            get => _pingPongStrength;
            set => _pingPongStrength = value;
        }

        public NoiseCellularDistance CellularDistanceFunction
        {
            get => _cellularDistance;
            set => _cellularDistance = SpecGuard.Defined(value, nameof(value));
        }

        public NoiseCellularReturn CellularReturnType
        {
            get => _cellularReturn;
            set => _cellularReturn = SpecGuard.Defined(value, nameof(value));
        }

        public float CellularJitter
        {
            get => _cellularJitter;
            set => _cellularJitter = value;
        }

        public NoiseWarpType DomainWarpType
        {
            get => _warpType;
            set
            {
                _warpType = SpecGuard.Defined(value, nameof(value));
                UpdateWarpTransformType3D();
            }
        }

        public NoiseWarpFractalType DomainWarpFractalType
        {
            get => _warpFractalType;
            set => _warpFractalType = SpecGuard.Defined(value, nameof(value));
        }

        public float DomainWarpAmplitude
        {
            get => _warpAmplitude;
            set => _warpAmplitude = value;
        }

        public float GetNoise(float x, float y)
        {
            TransformNoiseCoordinate(ref x, ref y);
            switch (_fractalType)
            {
                case NoiseFractalType.FBm:
                    return GenFractalFBm(x, y);
                case NoiseFractalType.Ridged:
                    return GenFractalRidged(x, y);
                case NoiseFractalType.PingPong:
                    return GenFractalPingPong(x, y);
                default:
                    return GenNoiseSingle(_seed, x, y);
            }
        }

        public float GetNoise(float x, float y, float z)
        {
            TransformNoiseCoordinate(ref x, ref y, ref z);
            switch (_fractalType)
            {
                case NoiseFractalType.FBm:
                    return GenFractalFBm(x, y, z);
                case NoiseFractalType.Ridged:
                    return GenFractalRidged(x, y, z);
                case NoiseFractalType.PingPong:
                    return GenFractalPingPong(x, y, z);
                default:
                    return GenNoiseSingle(_seed, x, y, z);
            }
        }

        // 元の DomainWarp(ref x, ref y) は座標を書き換えるが、公開の API で ref を受けないよう、ずらした座標を返す。
        public Vector2 DomainWarp(Vector2 coord)
        {
            var x = coord.X;
            var y = coord.Y;
            switch (_warpFractalType)
            {
                case NoiseWarpFractalType.Progressive:
                    DomainWarpFractalProgressive(ref x, ref y);
                    break;
                case NoiseWarpFractalType.Independent:
                    DomainWarpFractalIndependent(ref x, ref y);
                    break;
                default:
                    DomainWarpSingle(ref x, ref y);
                    break;
            }

            return new Vector2(x, y);
        }

        public Vector3 DomainWarp(Vector3 coord)
        {
            var x = coord.X;
            var y = coord.Y;
            var z = coord.Z;
            switch (_warpFractalType)
            {
                case NoiseWarpFractalType.Progressive:
                    DomainWarpFractalProgressive(ref x, ref y, ref z);
                    break;
                case NoiseWarpFractalType.Independent:
                    DomainWarpFractalIndependent(ref x, ref y, ref z);
                    break;
                default:
                    DomainWarpSingle(ref x, ref y, ref z);
                    break;
            }

            return new Vector3(x, y, z);
        }

        private static float FastMin(float a, float b)
        {
            return a < b ? a : b;
        }

        private static float FastMax(float a, float b)
        {
            return a > b ? a : b;
        }

        private static float FastAbs(float f)
        {
            return f < 0 ? -f : f;
        }

        private static float FastSqrt(float f)
        {
            return (float)Math.Sqrt(f);
        }

        private static int FastFloor(float f)
        {
            return f >= 0 ? (int)f : (int)f - 1;
        }

        private static int FastRound(float f)
        {
            return f >= 0 ? (int)(f + 0.5f) : (int)(f - 0.5f);
        }

        private static float Lerp(float a, float b, float t)
        {
            return a + (t * (b - a));
        }

        private static float InterpHermite(float t)
        {
            return t * t * (3 - (2 * t));
        }

        private static float InterpQuintic(float t)
        {
            return t * t * t * ((t * ((t * 6) - 15)) + 10);
        }

        private static float PingPong(float t)
        {
            t -= (int)(t * 0.5f) * 2;
            return t < 1 ? t : 2 - t;
        }

        private static int Hash(int seed, int xPrimed, int yPrimed)
        {
            var hash = seed ^ xPrimed ^ yPrimed;
            hash *= 0x27d4eb2d;
            return hash;
        }

        private static int Hash(int seed, int xPrimed, int yPrimed, int zPrimed)
        {
            var hash = seed ^ xPrimed ^ yPrimed ^ zPrimed;
            hash *= 0x27d4eb2d;
            return hash;
        }

        private static float ValCoord(int seed, int xPrimed, int yPrimed)
        {
            var hash = Hash(seed, xPrimed, yPrimed);
            hash *= hash;
            hash ^= hash << 19;
            return hash * (1 / 2147483648.0f);
        }

        private static float ValCoord(int seed, int xPrimed, int yPrimed, int zPrimed)
        {
            var hash = Hash(seed, xPrimed, yPrimed, zPrimed);
            hash *= hash;
            hash ^= hash << 19;
            return hash * (1 / 2147483648.0f);
        }

        private static float GradCoord(int seed, int xPrimed, int yPrimed, float xd, float yd)
        {
            var hash = Hash(seed, xPrimed, yPrimed);
            hash ^= hash >> 15;
            hash &= 127 << 1;

            var xg = NoiseTables.Gradients2D[hash];
            var yg = NoiseTables.Gradients2D[hash | 1];
            return (xd * xg) + (yd * yg);
        }

        private static float GradCoord(int seed, int xPrimed, int yPrimed, int zPrimed, float xd, float yd, float zd)
        {
            var hash = Hash(seed, xPrimed, yPrimed, zPrimed);
            hash ^= hash >> 15;
            hash &= 63 << 2;

            var xg = NoiseTables.Gradients3D[hash];
            var yg = NoiseTables.Gradients3D[hash | 1];
            var zg = NoiseTables.Gradients3D[hash | 2];
            return (xd * xg) + (yd * yg) + (zd * zg);
        }

        private static void GradCoordOut(int seed, int xPrimed, int yPrimed, out float xo, out float yo)
        {
            var hash = Hash(seed, xPrimed, yPrimed) & (255 << 1);
            xo = NoiseTables.RandomVectors2D[hash];
            yo = NoiseTables.RandomVectors2D[hash | 1];
        }

        private static void GradCoordOut(int seed, int xPrimed, int yPrimed, int zPrimed, out float xo, out float yo, out float zo)
        {
            var hash = Hash(seed, xPrimed, yPrimed, zPrimed) & (255 << 2);
            xo = NoiseTables.RandomVectors3D[hash];
            yo = NoiseTables.RandomVectors3D[hash | 1];
            zo = NoiseTables.RandomVectors3D[hash | 2];
        }

        private static void GradCoordDual(int seed, int xPrimed, int yPrimed, float xd, float yd, out float xo, out float yo)
        {
            var hash = Hash(seed, xPrimed, yPrimed);
            var index1 = hash & (127 << 1);
            var index2 = (hash >> 7) & (255 << 1);

            var xg = NoiseTables.Gradients2D[index1];
            var yg = NoiseTables.Gradients2D[index1 | 1];
            var value = (xd * xg) + (yd * yg);

            var xgo = NoiseTables.RandomVectors2D[index2];
            var ygo = NoiseTables.RandomVectors2D[index2 | 1];

            xo = value * xgo;
            yo = value * ygo;
        }

        private static void GradCoordDual(
            int seed, int xPrimed, int yPrimed, int zPrimed, float xd, float yd, float zd, out float xo, out float yo, out float zo)
        {
            var hash = Hash(seed, xPrimed, yPrimed, zPrimed);
            var index1 = hash & (63 << 2);
            var index2 = (hash >> 6) & (255 << 2);

            var xg = NoiseTables.Gradients3D[index1];
            var yg = NoiseTables.Gradients3D[index1 | 1];
            var zg = NoiseTables.Gradients3D[index1 | 2];
            var value = (xd * xg) + (yd * yg) + (zd * zg);

            var xgo = NoiseTables.RandomVectors3D[index2];
            var ygo = NoiseTables.RandomVectors3D[index2 | 1];
            var zgo = NoiseTables.RandomVectors3D[index2 | 2];

            xo = value * xgo;
            yo = value * ygo;
            zo = value * zgo;
        }

        private void CalculateFractalBounding()
        {
            var gain = FastAbs(_gain);
            var amp = gain;
            var ampFractal = 1.0f;
            for (var i = 1; i < _octaves; i++)
            {
                ampFractal += amp;
                amp *= gain;
            }

            _fractalBounding = 1 / ampFractal;
        }

        private void UpdateTransformType3D()
        {
            switch (_rotation3D)
            {
                case NoiseRotation3D.ImproveXYPlanes:
                    _transformType3D = TransformType3D.ImproveXYPlanes;
                    break;
                case NoiseRotation3D.ImproveXZPlanes:
                    _transformType3D = TransformType3D.ImproveXZPlanes;
                    break;
                default:
                    _transformType3D = _noiseType == NoiseType.OpenSimplex2 ? TransformType3D.DefaultOpenSimplex2 : TransformType3D.None;
                    break;
            }
        }

        private void UpdateWarpTransformType3D()
        {
            switch (_rotation3D)
            {
                case NoiseRotation3D.ImproveXYPlanes:
                    _warpTransformType3D = TransformType3D.ImproveXYPlanes;
                    break;
                case NoiseRotation3D.ImproveXZPlanes:
                    _warpTransformType3D = TransformType3D.ImproveXZPlanes;
                    break;
                default:
                    _warpTransformType3D = _warpType == NoiseWarpType.BasicGrid ? TransformType3D.None : TransformType3D.DefaultOpenSimplex2;
                    break;
            }
        }

        private void TransformNoiseCoordinate(ref float x, ref float y)
        {
            x *= _frequency;
            y *= _frequency;

            if (_noiseType == NoiseType.OpenSimplex2)
            {
                const float sqrt3 = 1.7320508075688772935274463415059f;
                const float f2 = 0.5f * (sqrt3 - 1);
                var t = (x + y) * f2;
                x += t;
                y += t;
            }
        }

        private void TransformNoiseCoordinate(ref float x, ref float y, ref float z)
        {
            x *= _frequency;
            y *= _frequency;
            z *= _frequency;
            Transform3D(_transformType3D, ref x, ref y, ref z);
        }

        private void TransformDomainWarpCoordinate(ref float x, ref float y)
        {
            if (_warpType != NoiseWarpType.BasicGrid)
            {
                const float sqrt3 = 1.7320508075688772935274463415059f;
                const float f2 = 0.5f * (sqrt3 - 1);
                var t = (x + y) * f2;
                x += t;
                y += t;
            }
        }

        private void TransformDomainWarpCoordinate(ref float x, ref float y, ref float z)
        {
            Transform3D(_warpTransformType3D, ref x, ref y, ref z);
        }

        private static void Transform3D(TransformType3D type, ref float x, ref float y, ref float z)
        {
            if (type == TransformType3D.ImproveXYPlanes)
            {
                var xy = x + y;
                var s2 = xy * -0.211324865405187f;
                z *= 0.577350269189626f;
                x += s2 - z;
                y = y + s2 - z;
                z += xy * 0.577350269189626f;
            }
            else if (type == TransformType3D.ImproveXZPlanes)
            {
                var xz = x + z;
                var s2 = xz * -0.211324865405187f;
                y *= 0.577350269189626f;
                x += s2 - y;
                z += s2 - y;
                y += xz * 0.577350269189626f;
            }
            else if (type == TransformType3D.DefaultOpenSimplex2)
            {
                const float r3 = 2.0f / 3.0f;
                var r = (x + y + z) * r3;
                x = r - x;
                y = r - y;
                z = r - z;
            }
        }

        private float GenNoiseSingle(int seed, float x, float y)
        {
            switch (_noiseType)
            {
                case NoiseType.Cellular:
                    return SingleCellular(seed, x, y);
                case NoiseType.Perlin:
                    return SinglePerlin(seed, x, y);
                case NoiseType.Value:
                    return SingleValue(seed, x, y);
                default:
                    return SingleSimplex(seed, x, y);
            }
        }

        private float GenNoiseSingle(int seed, float x, float y, float z)
        {
            switch (_noiseType)
            {
                case NoiseType.Cellular:
                    return SingleCellular(seed, x, y, z);
                case NoiseType.Perlin:
                    return SinglePerlin(seed, x, y, z);
                case NoiseType.Value:
                    return SingleValue(seed, x, y, z);
                default:
                    return SingleOpenSimplex2(seed, x, y, z);
            }
        }

        private float GenFractalFBm(float x, float y)
        {
            var seed = _seed;
            float sum = 0;
            var amp = _fractalBounding;

            for (var i = 0; i < _octaves; i++)
            {
                var noise = GenNoiseSingle(seed++, x, y);
                sum += noise * amp;
                amp *= Lerp(1.0f, FastMin(noise + 1, 2) * 0.5f, _weightedStrength);

                x *= _lacunarity;
                y *= _lacunarity;
                amp *= _gain;
            }

            return sum;
        }

        private float GenFractalFBm(float x, float y, float z)
        {
            var seed = _seed;
            float sum = 0;
            var amp = _fractalBounding;

            for (var i = 0; i < _octaves; i++)
            {
                var noise = GenNoiseSingle(seed++, x, y, z);
                sum += noise * amp;
                amp *= Lerp(1.0f, (noise + 1) * 0.5f, _weightedStrength);

                x *= _lacunarity;
                y *= _lacunarity;
                z *= _lacunarity;
                amp *= _gain;
            }

            return sum;
        }

        private float GenFractalRidged(float x, float y)
        {
            var seed = _seed;
            float sum = 0;
            var amp = _fractalBounding;

            for (var i = 0; i < _octaves; i++)
            {
                var noise = FastAbs(GenNoiseSingle(seed++, x, y));
                sum += ((noise * -2) + 1) * amp;
                amp *= Lerp(1.0f, 1 - noise, _weightedStrength);

                x *= _lacunarity;
                y *= _lacunarity;
                amp *= _gain;
            }

            return sum;
        }

        private float GenFractalRidged(float x, float y, float z)
        {
            var seed = _seed;
            float sum = 0;
            var amp = _fractalBounding;

            for (var i = 0; i < _octaves; i++)
            {
                var noise = FastAbs(GenNoiseSingle(seed++, x, y, z));
                sum += ((noise * -2) + 1) * amp;
                amp *= Lerp(1.0f, 1 - noise, _weightedStrength);

                x *= _lacunarity;
                y *= _lacunarity;
                z *= _lacunarity;
                amp *= _gain;
            }

            return sum;
        }

        private float GenFractalPingPong(float x, float y)
        {
            var seed = _seed;
            float sum = 0;
            var amp = _fractalBounding;

            for (var i = 0; i < _octaves; i++)
            {
                var noise = PingPong((GenNoiseSingle(seed++, x, y) + 1) * _pingPongStrength);
                sum += (noise - 0.5f) * 2 * amp;
                amp *= Lerp(1.0f, noise, _weightedStrength);

                x *= _lacunarity;
                y *= _lacunarity;
                amp *= _gain;
            }

            return sum;
        }

        private float GenFractalPingPong(float x, float y, float z)
        {
            var seed = _seed;
            float sum = 0;
            var amp = _fractalBounding;

            for (var i = 0; i < _octaves; i++)
            {
                var noise = PingPong((GenNoiseSingle(seed++, x, y, z) + 1) * _pingPongStrength);
                sum += (noise - 0.5f) * 2 * amp;
                amp *= Lerp(1.0f, noise, _weightedStrength);

                x *= _lacunarity;
                y *= _lacunarity;
                z *= _lacunarity;
                amp *= _gain;
            }

            return sum;
        }
    }
}
