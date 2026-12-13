using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    // 期待値は元の FastNoise Lite (C# 版) の式をそのまま追って求めた値。格子点やジッター 0 のセルなど、乱数の向きの表に頼らない点を選んでいる。
    public sealed class FastNoiseLiteTests
    {
        private const float _tolerance = 1e-6f;

        // 元の ValCoord(1, 0, 0) = ((1 * 0x27d4eb2d)^2 ^ << 19) / 2^31。ハッシュ 0x3FDBA5E9 を float に丸めた 16739992 / 2^25。
        private const float _valueAtOriginSeed1 = 0.49889063835144043f;

        // 元の ValCoord(2, 0, 0)。ハッシュは 0xFF6E97A4 (= -9529436)。
        private const float _valueAtOriginSeed2 = -9529436f / 2147483648f;

        // 元のセルの値 (CellValue) は最も近いセルのハッシュ / 2^31。Hash(1, 0, 0) = 0x27d4eb2d を float に丸めた 10441645 / 2^25。
        private const float _cellValueAtOriginSeed1 = 10441645f / 33554432f;

        [Test]
        public void TheDefaultsAreThoseOfTheOriginal()
        {
            var noise = new FastNoiseLite();

            Assert.That(noise.Seed, Is.EqualTo(1337));
            Assert.That(noise.Frequency, Is.EqualTo(0.01f));
            Assert.That(noise.NoiseType, Is.EqualTo(NoiseType.OpenSimplex2));
            Assert.That(noise.RotationType3D, Is.EqualTo(NoiseRotation3D.None));
            Assert.That(noise.FractalType, Is.EqualTo(NoiseFractalType.None));
            Assert.That(noise.Octaves, Is.EqualTo(3));
            Assert.That(noise.Lacunarity, Is.EqualTo(2f));
            Assert.That(noise.Gain, Is.EqualTo(0.5f));
            Assert.That(noise.WeightedStrength, Is.EqualTo(0f));
            Assert.That(noise.PingPongStrength, Is.EqualTo(2f));
            Assert.That(noise.CellularDistanceFunction, Is.EqualTo(NoiseCellularDistance.EuclideanSq));
            Assert.That(noise.CellularReturnType, Is.EqualTo(NoiseCellularReturn.Distance));
            Assert.That(noise.CellularJitter, Is.EqualTo(1f));
            Assert.That(noise.DomainWarpType, Is.EqualTo(NoiseWarpType.OpenSimplex2));
            Assert.That(noise.DomainWarpFractalType, Is.EqualTo(NoiseWarpFractalType.None));
            Assert.That(noise.DomainWarpAmplitude, Is.EqualTo(1f));
        }

        [Test]
        public void ValueNoiseOnALatticePointIsTheHashedValueOfTheOriginal()
        {
            var noise = new FastNoiseLite { Seed = 1, NoiseType = NoiseType.Value, Frequency = 1f };

            Assert.That(noise.GetNoise(0f, 0f), Is.EqualTo(_valueAtOriginSeed1).Within(_tolerance));
            Assert.That(noise.GetNoise(0f, 0f, 0f), Is.EqualTo(_valueAtOriginSeed1).Within(_tolerance));

            noise.Seed = 2;
            Assert.That(noise.GetNoise(0f, 0f), Is.EqualTo(_valueAtOriginSeed2).Within(_tolerance));
            Assert.That(noise.GetNoise(0f, 0f, 0f), Is.EqualTo(_valueAtOriginSeed2).Within(_tolerance));
        }

        [Test]
        public void ValueNoiseWithTheSeedZeroIsZeroAtTheOrigin()
        {
            var noise = new FastNoiseLite { Seed = 0, NoiseType = NoiseType.Value };

            Assert.That(noise.GetNoise(0f, 0f), Is.EqualTo(0f));
            Assert.That(noise.GetNoise(0f, 0f, 0f), Is.EqualTo(0f));
        }

        [TestCase(1337, 3f, -2f, 7f)]
        [TestCase(1, 0f, 0f, 0f)]
        [TestCase(-42, -5f, 11f, -1f)]
        public void PerlinNoiseIsZeroOnEveryLatticePoint(int seed, float x, float y, float z)
        {
            var noise = new FastNoiseLite { Seed = seed, NoiseType = NoiseType.Perlin, Frequency = 1f };

            Assert.That(noise.GetNoise(x, y), Is.EqualTo(0f).Within(_tolerance));
            Assert.That(noise.GetNoise(x, y, z), Is.EqualTo(0f).Within(_tolerance));
        }

        [TestCase(1337)]
        [TestCase(-7)]
        public void OpenSimplex2IsZeroAtTheOrigin(int seed)
        {
            var noise = new FastNoiseLite { Seed = seed };

            Assert.That(noise.GetNoise(0f, 0f), Is.EqualTo(0f).Within(_tolerance));
            Assert.That(noise.GetNoise(0f, 0f, 0f), Is.EqualTo(0f).Within(_tolerance));
        }

        [TestCase(NoiseCellularDistance.Euclidean, NoiseCellularReturn.Distance, -0.52830094f)]
        [TestCase(NoiseCellularDistance.Euclidean, NoiseCellularReturn.Distance2, -0.35f)]
        [TestCase(NoiseCellularDistance.Euclidean, NoiseCellularReturn.Distance2Add, -0.43915047f)]
        [TestCase(NoiseCellularDistance.Euclidean, NoiseCellularReturn.Distance2Sub, -0.82169906f)]
        [TestCase(NoiseCellularDistance.EuclideanSq, NoiseCellularReturn.Distance, -0.7775f)]
        [TestCase(NoiseCellularDistance.EuclideanSq, NoiseCellularReturn.Distance2, -0.5775f)]
        [TestCase(NoiseCellularDistance.Manhattan, NoiseCellularReturn.Distance, -0.35f)]
        [TestCase(NoiseCellularDistance.Manhattan, NoiseCellularReturn.Distance2, -0.15f)]
        [TestCase(NoiseCellularDistance.Hybrid, NoiseCellularReturn.Distance, -0.1275f)]
        public void CellularWithoutJitterMeasuresToTheCellCenters(NoiseCellularDistance distance, NoiseCellularReturn returnType, float expected)
        {
            // ジッター 0 ではセルの点が格子点に並ぶ。(0.25, 0.4) から最も近いのは (0, 0)、次は (0, 1)。
            var noise = new FastNoiseLite
            {
                Seed = 1,
                NoiseType = NoiseType.Cellular,
                Frequency = 1f,
                CellularJitter = 0f,
                CellularDistanceFunction = distance,
                CellularReturnType = returnType,
            };

            Assert.That(noise.GetNoise(0.25f, 0.4f), Is.EqualTo(expected).Within(1e-5f));
        }

        [Test]
        public void CellularCellValueIsTheHashOfTheClosestCell()
        {
            var noise = new FastNoiseLite
            {
                Seed = 1,
                NoiseType = NoiseType.Cellular,
                Frequency = 1f,
                CellularJitter = 0f,
                CellularReturnType = NoiseCellularReturn.CellValue,
            };

            Assert.That(noise.GetNoise(0.25f, 0.4f), Is.EqualTo(_cellValueAtOriginSeed1).Within(_tolerance));
            Assert.That(noise.GetNoise(0.25f, 0.4f, 0.1f), Is.EqualTo(_cellValueAtOriginSeed1).Within(_tolerance));
        }

        [Test]
        public void Cellular3DWithoutJitterMeasuresToTheCellCenters()
        {
            var noise = new FastNoiseLite
            {
                NoiseType = NoiseType.Cellular,
                Frequency = 1f,
                CellularJitter = 0f,
                CellularDistanceFunction = NoiseCellularDistance.Euclidean,
            };

            // sqrt(0.25^2 + 0.4^2 + 0.1^2) - 1
            Assert.That(noise.GetNoise(0.25f, 0.4f, 0.1f), Is.EqualTo(-0.51781747f).Within(1e-5f));
        }

        [Test]
        public void FBmAddsTheOctavesWithTheirSeedsAndAmplitudes()
        {
            // 2 オクターブ・ゲイン 0.5 の縮みは 1 / 1.5。1 つ目はシード 1、2 つ目はシード 2 で、振れ幅は 2/3 と 1/3。
            var noise = new FastNoiseLite { Seed = 1, NoiseType = NoiseType.Value, FractalType = NoiseFractalType.FBm, Octaves = 2 };

            var expected = (_valueAtOriginSeed1 * (2f / 3f)) + (_valueAtOriginSeed2 * (1f / 3f));
            Assert.That(noise.GetNoise(0f, 0f), Is.EqualTo(expected).Within(1e-5f));
            Assert.That(noise.GetNoise(0f, 0f, 0f), Is.EqualTo(expected).Within(1e-5f));
        }

        [Test]
        public void RidgedFoldsEachOctave()
        {
            var noise = new FastNoiseLite { Seed = 1, NoiseType = NoiseType.Value, FractalType = NoiseFractalType.Ridged, Octaves = 1 };

            Assert.That(noise.GetNoise(0f, 0f), Is.EqualTo(1f - (2f * _valueAtOriginSeed1)).Within(_tolerance));

            noise.Octaves = 2;
            var expected = ((1f - (2f * _valueAtOriginSeed1)) * (2f / 3f)) + ((1f + (2f * _valueAtOriginSeed2)) * (1f / 3f));
            Assert.That(noise.GetNoise(0f, 0f), Is.EqualTo(expected).Within(1e-5f));
            Assert.That(noise.GetNoise(0f, 0f, 0f), Is.EqualTo(expected).Within(1e-5f));
        }

        [Test]
        public void PingPongBouncesTheScaledNoise()
        {
            // (0.4988906 + 1) * 2 = 2.9977813 は 2 で折り返して 0.9977813、それを -1 から 1 へ広げる。
            var noise = new FastNoiseLite { Seed = 1, NoiseType = NoiseType.Value, FractalType = NoiseFractalType.PingPong, Octaves = 1 };

            var bounced = ((_valueAtOriginSeed1 + 1f) * 2f) - 2f;
            Assert.That(noise.GetNoise(0f, 0f), Is.EqualTo((bounced - 0.5f) * 2f).Within(_tolerance));
            Assert.That(noise.GetNoise(0f, 0f, 0f), Is.EqualTo((bounced - 0.5f) * 2f).Within(_tolerance));
        }

        [Test]
        public void AWeightedStrengthChangesTheLaterOctaves()
        {
            var plain = new FastNoiseLite { NoiseType = NoiseType.Perlin, FractalType = NoiseFractalType.FBm, Octaves = 4 };
            var weighted = new FastNoiseLite { NoiseType = NoiseType.Perlin, FractalType = NoiseFractalType.FBm, Octaves = 4, WeightedStrength = 0.8f };

            Assert.That(weighted.GetNoise(123.4f, 56.7f), Is.Not.EqualTo(plain.GetNoise(123.4f, 56.7f)));
        }

        [TestCase(NoiseWarpFractalType.None)]
        [TestCase(NoiseWarpFractalType.Progressive)]
        [TestCase(NoiseWarpFractalType.Independent)]
        public void TheOpenSimplex2WarpLeavesTheOriginInPlace(NoiseWarpFractalType fractal)
        {
            // 原点では勾配との内積が 0 になるので、どのシードと振れ幅でもずれない。
            var warp = new FastNoiseLite { Seed = 99, DomainWarpAmplitude = 50f, DomainWarpFractalType = fractal };

            Assert.That(warp.DomainWarp(Vector2.Zero), Is.EqualTo(Vector2.Zero));
            Assert.That(warp.DomainWarp(Vector3.Zero), Is.EqualTo(Vector3.Zero));
        }

        [TestCase(NoiseWarpType.OpenSimplex2)]
        [TestCase(NoiseWarpType.OpenSimplex2Reduced)]
        [TestCase(NoiseWarpType.BasicGrid)]
        public void AWarpWithoutAmplitudeLeavesThePointInPlace(NoiseWarpType type)
        {
            var warp = new FastNoiseLite { DomainWarpType = type, DomainWarpAmplitude = 0f, Frequency = 0.05f };
            var point2 = new Vector2(12.5f, -40.25f);
            var point3 = new Vector3(12.5f, -40.25f, 7f);

            Assert.That(warp.DomainWarp(point2), Is.EqualTo(point2));
            Assert.That(warp.DomainWarp(point3), Is.EqualTo(point3));
        }

        [TestCase(NoiseWarpType.OpenSimplex2)]
        [TestCase(NoiseWarpType.OpenSimplex2Reduced)]
        [TestCase(NoiseWarpType.BasicGrid)]
        public void AWarpMovesThePointByAtMostAboutItsAmplitude(NoiseWarpType type)
        {
            var warp = new FastNoiseLite { DomainWarpType = type, DomainWarpAmplitude = 10f, Frequency = 0.05f };
            var moved = false;
            for (var i = 0; i < 64; i++)
            {
                var point = new Vector2((i * 7.3f) - 200f, (i * -3.1f) + 50f);
                var offset = warp.DomainWarp(point) - point;
                moved |= offset.Length() > 0.01f;
                Assert.That(offset.Length(), Is.LessThan(30f), "point " + i);
            }

            Assert.That(moved, Is.True);
        }

        [TestCase(NoiseType.OpenSimplex2)]
        [TestCase(NoiseType.Perlin)]
        [TestCase(NoiseType.Value)]
        [TestCase(NoiseType.Cellular)]
        public void TheSameSeedAndPointGiveTheSameValue(NoiseType type)
        {
            var first = new FastNoiseLite { Seed = 31, NoiseType = type, FractalType = NoiseFractalType.FBm };
            var second = new FastNoiseLite { Seed = 31, NoiseType = type, FractalType = NoiseFractalType.FBm };
            var other = new FastNoiseLite { Seed = 32, NoiseType = type, FractalType = NoiseFractalType.FBm };

            var differs = false;
            for (var i = 0; i < 32; i++)
            {
                var x = (i * 13.7f) - 100f;
                var y = (i * -5.3f) + 20f;
                var z = i * 2.9f;
                Assert.That(second.GetNoise(x, y), Is.EqualTo(first.GetNoise(x, y)));
                Assert.That(second.GetNoise(x, y, z), Is.EqualTo(first.GetNoise(x, y, z)));
                var sampled = first.GetNoise(x, y);
                Assert.That(first.GetNoise(x, y), Is.EqualTo(sampled), "sampling twice gives the same value");
                differs |= other.GetNoise(x, y) != sampled;
            }

            Assert.That(differs, Is.True, "another seed gives another pattern");
        }

        [TestCase(3f, 5f, 0f)]
        [TestCase(-8f, 2f, 11f)]
        public void ABasicGridWarpOnALatticePointMovesByTheAmplitude(float x, float y, float z)
        {
            // 格子点では補間の重みが 0 なので、その格子点の揺らぎの向き (長さ 1) に振れ幅を掛けただけずれる。
            var warp = new FastNoiseLite { DomainWarpType = NoiseWarpType.BasicGrid, DomainWarpAmplitude = 4f, Frequency = 1f, Octaves = 1 };

            var point2 = new Vector2(x, y);
            var point3 = new Vector3(x, y, z);
            Assert.That((warp.DomainWarp(point2) - point2).Length(), Is.EqualTo(4f).Within(1e-4f));
            Assert.That((warp.DomainWarp(point3) - point3).Length(), Is.EqualTo(4f).Within(1e-4f));
        }

        [Test]
        public void ASingleWarpIsShrunkByTheOctavesLikeTheOriginal()
        {
            // 元は重ねないワープにもオクターブから求めた縮み (3 オクターブ・ゲイン 0.5 なら 1 / 1.75) を掛ける。
            var warp = new FastNoiseLite { DomainWarpType = NoiseWarpType.BasicGrid, DomainWarpAmplitude = 7f, Frequency = 1f };

            var point = new Vector2(3f, 5f);
            Assert.That((warp.DomainWarp(point) - point).Length(), Is.EqualTo(4f).Within(1e-4f));
        }
    }
}
