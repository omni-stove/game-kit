using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class NoiseFieldTests
    {
        private const float _tolerance = 1e-6f;

        // FastNoiseLiteTests と同じく、元の Value ノイズの原点の値 (シード 1 と 2)。
        private const float _valueSeed1 = 0.49889063835144043f;
        private const float _valueSeed2 = -9529436f / 2147483648f;

        private const string _ridgedWarp =
            "{\"seed\": 7, \"root\": {\"type\": \"DomainWarp\", \"warpType\": \"OpenSimplex2\", \"amplitude\": 30, \"frequency\": 0.005,"
            + " \"fractal\": \"Progressive\", \"octaves\": 2,"
            + " \"source\": {\"type\": \"Ridged\", \"octaves\": 5, \"source\": {\"type\": \"OpenSimplex2\", \"frequency\": 0.01}}}}";

        private static readonly NoiseBasisSpec _value0 = new NoiseBasisSpec(NoiseType.Value);
        private static readonly NoiseBasisSpec _value1 = new NoiseBasisSpec(NoiseType.Value, seedOffset: 1);

        [Test]
        public void ABasisNodeIsTheNoiseWithTheSeedAndItsOffset()
        {
            var basis = new NoiseBasisSpec(NoiseType.Perlin, 0.02f, 5, NoiseRotation3D.ImproveXYPlanes);
            var field = new NoiseField(new NoiseSpec(100, basis));
            var noise = new FastNoiseLite { Seed = 105, NoiseType = NoiseType.Perlin, Frequency = 0.02f, RotationType3D = NoiseRotation3D.ImproveXYPlanes };

            for (var i = 0; i < 16; i++)
            {
                var x = (i * 17.3f) - 50f;
                var y = (i * 3.7f) + 8f;
                Assert.That(field.Sample(x, y), Is.EqualTo(noise.GetNoise(x, y)));
                Assert.That(field.Sample(x, y, -x), Is.EqualTo(noise.GetNoise(x, y, -x)));
            }
        }

        [Test]
        public void ACellularNodePassesItsSettings()
        {
            var basis = new NoiseBasisSpec(
                NoiseType.Cellular, 0.05f, distanceFunction: NoiseCellularDistance.Manhattan, returnType: NoiseCellularReturn.Distance2Sub, jitter: 0.5f);
            var field = new NoiseField(new NoiseSpec(3, basis));
            var noise = new FastNoiseLite
            {
                Seed = 3,
                NoiseType = NoiseType.Cellular,
                Frequency = 0.05f,
                CellularDistanceFunction = NoiseCellularDistance.Manhattan,
                CellularReturnType = NoiseCellularReturn.Distance2Sub,
                CellularJitter = 0.5f,
            };

            Assert.That(field.Sample(12.5f, -7.25f), Is.EqualTo(noise.GetNoise(12.5f, -7.25f)));
            Assert.That(field.Sample(12.5f, -7.25f, 3f), Is.EqualTo(noise.GetNoise(12.5f, -7.25f, 3f)));
        }

        [Test]
        public void AFractalNodeIsTheFractalOfItsSource()
        {
            var fractal = new NoiseFractalSpec(NoiseFractalType.PingPong, new NoiseBasisSpec(NoiseType.OpenSimplex2, 0.03f), 4, 2.5f, 0.4f, 0.3f, 1.5f);
            var field = new NoiseField(new NoiseSpec(11, fractal));
            var noise = new FastNoiseLite
            {
                Seed = 11,
                Frequency = 0.03f,
                FractalType = NoiseFractalType.PingPong,
                Octaves = 4,
                Lacunarity = 2.5f,
                Gain = 0.4f,
                WeightedStrength = 0.3f,
                PingPongStrength = 1.5f,
            };

            Assert.That(field.Sample(40f, 2f), Is.EqualTo(noise.GetNoise(40f, 2f)));
            Assert.That(field.Sample(40f, 2f, 9f), Is.EqualTo(noise.GetNoise(40f, 2f, 9f)));
        }

        [Test]
        public void AWarpNodeSamplesItsSourceAtTheWarpedPoint()
        {
            var spec = NoiseJson.Parse(_ridgedWarp, "ridged-warp.json");
            var field = new NoiseField(spec);

            var warp = new FastNoiseLite
            {
                Seed = 7,
                Frequency = 0.005f,
                DomainWarpType = NoiseWarpType.OpenSimplex2,
                DomainWarpAmplitude = 30f,
                DomainWarpFractalType = NoiseWarpFractalType.Progressive,
                Octaves = 2,
            };
            var ridged = new FastNoiseLite { Seed = 7, Frequency = 0.01f, FractalType = NoiseFractalType.Ridged, Octaves = 5 };

            var moved = false;
            for (var i = 0; i < 16; i++)
            {
                var point = new Vector2((i * 31.7f) - 200f, (i * -11.3f) + 90f);
                var warped = warp.DomainWarp(point);
                moved |= warped != point;
                Assert.That(field.Sample(point.X, point.Y), Is.EqualTo(ridged.GetNoise(warped.X, warped.Y)));

                var point3 = new Vector3(point, i * 4f);
                var warped3 = warp.DomainWarp(point3);
                Assert.That(field.Sample(point3.X, point3.Y, point3.Z), Is.EqualTo(ridged.GetNoise(warped3.X, warped3.Y, warped3.Z)));
            }

            Assert.That(moved, Is.True);
        }

        [Test]
        public void AWarpWithoutLayersUsesItsAmplitudeAsWritten()
        {
            // 重ねないワープでは、元の FastNoiseLite がオクターブの数から求める縮みを掛けない。
            var spec = new NoiseSpec(1, new NoiseWarpSpec(_value0, NoiseWarpType.BasicGrid, 4f, 1f));
            var warp = new FastNoiseLite { Seed = 1, Frequency = 1f, DomainWarpType = NoiseWarpType.BasicGrid, DomainWarpAmplitude = 4f, Octaves = 1 };
            var value = new FastNoiseLite { Seed = 1, NoiseType = NoiseType.Value };

            var warped = warp.DomainWarp(new Vector2(3f, 5f));
            Assert.That((warped - new Vector2(3f, 5f)).Length(), Is.EqualTo(4f).Within(1e-4f));
            Assert.That(new NoiseField(spec).Sample(3f, 5f), Is.EqualTo(value.GetNoise(warped.X, warped.Y)));
        }

        [TestCase(NoiseNodeKind.Add, _valueSeed1 + _valueSeed2)]
        [TestCase(NoiseNodeKind.Multiply, _valueSeed1 * _valueSeed2)]
        [TestCase(NoiseNodeKind.Min, _valueSeed2)]
        [TestCase(NoiseNodeKind.Max, _valueSeed1)]
        [TestCase(NoiseNodeKind.Blend, (_valueSeed1 + _valueSeed2) * 0.5f)]
        public void CombineNodesJoinTheirTwoBranches(NoiseNodeKind operation, float expected)
        {
            var field = new NoiseField(new NoiseSpec(1, new NoiseCombineSpec(operation, _value0, _value1)));

            Assert.That(field.Sample(0f, 0f), Is.EqualTo(expected).Within(_tolerance));
            Assert.That(field.Sample(0f, 0f, 0f), Is.EqualTo(expected).Within(_tolerance));
        }

        [Test]
        public void ABlendLeansTowardsBByItsAmount()
        {
            var field = new NoiseField(new NoiseSpec(1, new NoiseCombineSpec(NoiseNodeKind.Blend, _value0, _value1, 0.25f)));

            Assert.That(field.Sample(0f, 0f), Is.EqualTo(_valueSeed1 + ((_valueSeed2 - _valueSeed1) * 0.25f)).Within(_tolerance));
        }

        [Test]
        public void ABlendMaskChoosesTheAmountAtEachPoint()
        {
            // マスクの値 v を (v + 1) / 2 の割合にする。
            var field = new NoiseField(new NoiseSpec(1, new NoiseCombineSpec(NoiseNodeKind.Blend, _value0, _value1, mask: _value0)));
            var weight = (_valueSeed1 + 1f) * 0.5f;

            Assert.That(field.Sample(0f, 0f), Is.EqualTo(_valueSeed1 + ((_valueSeed2 - _valueSeed1) * weight)).Within(_tolerance));
            Assert.That(field.Sample(0f, 0f, 0f), Is.EqualTo(_valueSeed1 + ((_valueSeed2 - _valueSeed1) * weight)).Within(_tolerance));
        }

        [Test]
        public void ABlendMaskOutsideMinusOneToOneIsClamped()
        {
            var bigMask = new NoiseScaleOffsetSpec(_value0, 1f, 10f);
            var field = new NoiseField(new NoiseSpec(1, new NoiseCombineSpec(NoiseNodeKind.Blend, _value0, _value1, mask: bigMask)));

            Assert.That(field.Sample(0f, 0f), Is.EqualTo(_valueSeed2).Within(_tolerance));
        }

        [Test]
        public void AScaleOffsetNodeScalesThenShiftsTheValue()
        {
            var field = new NoiseField(new NoiseSpec(1, new NoiseScaleOffsetSpec(_value0, 2f, 0.5f)));

            Assert.That(field.Sample(0f, 0f), Is.EqualTo((_valueSeed1 * 2f) + 0.5f).Within(_tolerance));
            Assert.That(field.Sample(0f, 0f, 0f), Is.EqualTo((_valueSeed1 * 2f) + 0.5f).Within(_tolerance));
        }

        [Test]
        public void TheSameSpecGivesTheSameValuesAndAnotherSeedOthers()
        {
            var first = new NoiseField(NoiseJson.Parse(_ridgedWarp, "a.json"));
            var second = new NoiseField(NoiseJson.Parse(_ridgedWarp, "b.json"));
            var reseeded = new NoiseField(NoiseJson.Parse(_ridgedWarp.Replace("\"seed\": 7", "\"seed\": 8"), "c.json"));

            var differs = false;
            for (var i = 0; i < 64; i++)
            {
                var x = (i % 8) * 37.5f;
                var y = (i / 8) * -21.25f;
                Assert.That(second.Sample(x, y), Is.EqualTo(first.Sample(x, y)));
                Assert.That(second.Sample(x, y, x + y), Is.EqualTo(first.Sample(x, y, x + y)));
                differs |= reseeded.Sample(x, y) != first.Sample(x, y);
            }

            Assert.That(differs, Is.True);
        }

        [Test]
        public void ASeedOffsetGivesABranchItsOwnPattern()
        {
            var same = new NoiseField(new NoiseSpec(5, new NoiseCombineSpec(NoiseNodeKind.Add, NoiseBasisSpec.Default, NoiseBasisSpec.Default)));
            var single = new NoiseField(new NoiseSpec(5, NoiseBasisSpec.Default));
            var offset = new NoiseField(new NoiseSpec(5, new NoiseBasisSpec(NoiseType.OpenSimplex2, seedOffset: 1)));

            Assert.That(same.Sample(31f, 47f), Is.EqualTo(single.Sample(31f, 47f) * 2f).Within(_tolerance));
            Assert.That(offset.Sample(31f, 47f), Is.Not.EqualTo(single.Sample(31f, 47f)));
        }

        [Test]
        public void TheDefaultSpecIsOpenSimplex2WithTheOriginalDefaults()
        {
            var field = new NoiseField(NoiseSpec.Default);
            var noise = new FastNoiseLite();

            Assert.That(NoiseSpec.Default.Seed, Is.EqualTo(1337));
            Assert.That(field.Sample(123f, -45f), Is.EqualTo(noise.GetNoise(123f, -45f)));
            Assert.That(field.Sample(123f, -45f, 6f), Is.EqualTo(noise.GetNoise(123f, -45f, 6f)));
        }

        [Test]
        public void ANullSpecIsRejected()
        {
            Assert.Throws<ArgumentNullException>(() => _ = new NoiseField(null));
        }
    }
}
