using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothDctCodecTests
    {
        private const float ToleranceMillimeters = 5f;
        private const double MeterSlack = 1e-6;

        [Test]
        public void ForwardThenInverseRestoresTheBlock()
        {
            var random = new Random(7);
            var block = new float[ClothDctCodec.BlockArea];
            for (var i = 0; i < block.Length; i++)
            {
                block[i] = (float)(random.NextDouble() * 2d - 1d);
            }

            var coefficients = new float[ClothDctCodec.BlockArea];
            var restored = new float[ClothDctCodec.BlockArea];
            ClothDctCodec.Forward(block, 0, coefficients, 0);
            ClothDctCodec.Inverse(coefficients, 0, restored, 0);

            for (var i = 0; i < block.Length; i++)
            {
                Assert.That(restored[i], Is.EqualTo(block[i]).Within(1e-5f), $"texel {i}");
            }
        }

        [Test]
        public void AFlatBlockHasOnlyTheDcCoefficient()
        {
            var block = Enumerable.Repeat(0.5f, ClothDctCodec.BlockArea).ToArray();
            var coefficients = new float[ClothDctCodec.BlockArea];

            ClothDctCodec.Forward(block, 0, coefficients, 0);

            Assert.That(coefficients[0], Is.EqualTo(4f).Within(1e-5f));
            for (var i = 1; i < coefficients.Length; i++)
            {
                Assert.That(coefficients[i], Is.EqualTo(0f).Within(1e-5f), $"coefficient {i}");
            }
        }

        [Test]
        public void TheZigzagVisitsEveryCoefficientOnceFromTheLowestFrequency()
        {
            Assert.That(ClothDctCodec.Zigzag.Distinct().Count(), Is.EqualTo(ClothDctCodec.BlockArea));
            Assert.That(ClothDctCodec.Zigzag.Take(3), Is.EqualTo(new[] { 0, 1, 8 }));
            Assert.That(ClothDctCodec.Zigzag.Last(), Is.EqualTo(ClothDctCodec.BlockArea - 1));
        }

        [Test]
        public void TheToleranceIsSplitOverTheThreeAxesAndNormalizedByTheBounds()
        {
            var tolerances = ClothDctCodec.ChannelTolerances(5f, 1f, 0.5f, 2f);

            var axis = 0.005f / Math.Sqrt(3d);
            Assert.That(tolerances[0], Is.EqualTo(axis).Within(1e-7));
            Assert.That(tolerances[1], Is.EqualTo(axis / 0.5d).Within(1e-7));
            Assert.That(tolerances[2], Is.EqualTo(axis / 2d).Within(1e-7));
        }

        [Test]
        public void AFlatAxisUsesTheCoarsestStepAndZeroToleranceUsesTheFinest()
        {
            Assert.That(ClothDctCodec.ChannelTolerances(5f, 0f, 1f, 1f)[0], Is.EqualTo(ClothDctCodec.MaxStep));
            Assert.That(ClothDctCodec.ChannelTolerances(0f, 1f, 1f, 1f)[1], Is.EqualTo(ClothDctCodec.MinStep));
        }

        [Test]
        public void ANegativeOrNotFiniteToleranceIsAnError()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothDctCodec.ChannelTolerances(-1f, 1f, 1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothDctCodec.ChannelTolerances(float.NaN, 1f, 1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothDctCodec.ChannelTolerances(1f, float.PositiveInfinity, 1f, 1f));
        }

        [Test]
        public void ASmoothSineClothStaysWithinTheToleranceAndIsMostlyZeros()
        {
            var cloth = ClothDctTestFrames.SineCloth(64, 30);

            var encoded = cloth.Encode(ToleranceMillimeters);
            var errors = cloth.FrameErrorsMeters(encoded.CreateDecoder());

            Assert.That(encoded.FrameCount, Is.EqualTo(30));
            Assert.That(errors.Max(), Is.LessThanOrEqualTo(ToleranceMillimeters * 0.001d + MeterSlack));
            Assert.That(encoded.ZeroRatio, Is.GreaterThanOrEqualTo(0.9d));
        }

        [Test]
        public void TheErrorDoesNotBuildUpOverThirtyFrames()
        {
            var cloth = ClothDctTestFrames.SineCloth(64, 30);
            var encoded = cloth.Encode(ToleranceMillimeters);
            var decoder = encoded.CreateDecoder();

            var errors = cloth.FrameErrorsMeters(decoder);

            for (var f = 0; f < errors.Count; f++)
            {
                Assert.That(errors[f], Is.LessThanOrEqualTo(ToleranceMillimeters * 0.001d + MeterSlack), $"frame {f}");
            }

            Assert.That(decoder.Current, Is.EqualTo(29));
            Assert.That(errors[29], Is.LessThanOrEqualTo(ToleranceMillimeters * 0.001d + MeterSlack));
        }

        [Test]
        public void TheEncoderReportsTheSameErrorTheDecoderGives()
        {
            var cloth = ClothDctTestFrames.SineCloth(16, 6);
            var encoded = cloth.Encode(ToleranceMillimeters);
            var decoder = encoded.CreateDecoder();

            var measured = new float[3];
            for (var f = 0; f < cloth.Frames.Length; f++)
            {
                decoder.Seek(f);
                for (var y = 0; y < cloth.Height; y++)
                {
                    for (var x = 0; x < cloth.Width; x++)
                    {
                        for (var c = 0; c < 3; c++)
                        {
                            var diff = Math.Abs(cloth.Frames[f][(y * cloth.Width + x) * 3 + c] - decoder.ValueAt(x, y, c));
                            measured[c] = Math.Max(measured[c], diff);
                        }
                    }
                }
            }

            Assert.That(measured, Is.EqualTo(encoded.MaxChannelErrors.ToArray()));
        }

        [Test]
        public void ALargerToleranceMakesASmallerClip()
        {
            var cloth = ClothDctTestFrames.SineCloth(64, 30);

            var fine = cloth.Encode(1f).ByteCount;
            var middle = cloth.Encode(5f).ByteCount;
            var coarse = cloth.Encode(20f).ByteCount;

            Assert.That(middle, Is.LessThan(fine));
            Assert.That(coarse, Is.LessThan(middle));
        }

        [TestCase(10, 5)]
        [TestCase(1, 1)]
        [TestCase(17, 9)]
        public void ATextureThatIsNotAMultipleOfEightIsPaddedAndStillRestored(int width, int height)
        {
            var cloth = ClothDctTestFrames.Random(width, height, 4, width * 31 + height);

            var encoded = cloth.Encode(ToleranceMillimeters);
            var errors = cloth.FrameErrorsMeters(encoded.CreateDecoder());

            Assert.That(encoded.Grid.BlocksX, Is.EqualTo((width + 7) / 8));
            Assert.That(encoded.Grid.BlocksY, Is.EqualTo((height + 7) / 8));
            Assert.That(errors.Max(), Is.LessThanOrEqualTo(ToleranceMillimeters * 0.001d + MeterSlack));
        }

        [Test]
        public void AStillClothStoresNothingAfterTheFirstFrame()
        {
            var cloth = ClothDctTestFrames.SineCloth(16, 1);
            var still = Enumerable.Repeat(cloth.Frames[0], 5).ToArray();

            var encoded = ClothDctCodec.Encode(16, 16, still, cloth.Tolerances(ToleranceMillimeters));

            var first = encoded.FrameOffsets[1] - encoded.FrameOffsets[0];
            for (var f = 1; f < encoded.FrameCount; f++)
            {
                var bytes = encoded.FrameOffsets[f + 1] - encoded.FrameOffsets[f];
                Assert.That(bytes, Is.LessThanOrEqualTo(16), $"frame {f}");
                Assert.That(bytes, Is.LessThan(first / 4), $"frame {f}");
            }
        }

        [Test]
        public void SeekingBackRebuildsFromTheFirstFrameAndMatchesAFreshDecode()
        {
            var cloth = ClothDctTestFrames.SineCloth(16, 12);
            var encoded = cloth.Encode(ToleranceMillimeters);
            var rewound = encoded.CreateDecoder();
            var fresh = encoded.CreateDecoder();

            rewound.Seek(11);
            rewound.Seek(4);
            fresh.Seek(4);

            Assert.That(rewound.Current, Is.EqualTo(4));
            Assert.That(rewound.State.ToArray(), Is.EqualTo(fresh.State.ToArray()));
        }

        [Test]
        public void PeekGivesTheFrameWithoutMovingTheDecoder()
        {
            var cloth = ClothDctTestFrames.SineCloth(16, 6);
            var encoded = cloth.Encode(ToleranceMillimeters);
            var decoder = encoded.CreateDecoder();
            var reference = encoded.CreateDecoder();
            var peeked = new float[decoder.Grid.StateLength];

            decoder.Seek(3);
            decoder.Peek(4, peeked);
            reference.Seek(4);
            Assert.That(decoder.Current, Is.EqualTo(3));
            Assert.That(peeked, Is.EqualTo(reference.State.ToArray()));

            decoder.Peek(0, peeked);
            reference.Seek(0);
            Assert.That(decoder.Current, Is.EqualTo(3));
            Assert.That(peeked, Is.EqualTo(reference.State.ToArray()));
        }

        [Test]
        public void AccumulateAddsTheCoefficientsOfEachFrame()
        {
            var cloth = ClothDctTestFrames.SineCloth(16, 6);
            var decoder = cloth.Encode(ToleranceMillimeters).CreateDecoder();
            var count = decoder.Grid.CoefficientCount;
            var expected = new float[count];
            var one = new float[count];
            for (var f = 2; f <= 4; f++)
            {
                decoder.ReadFrame(f, one);
                for (var i = 0; i < count; i++)
                {
                    expected[i] += one[i];
                }
            }

            var summed = new float[count];
            decoder.Accumulate(2, 4, summed);

            Assert.That(summed, Is.EqualTo(expected));
        }

        [Test]
        public void ATruncatedFrameIsAnError()
        {
            var cloth = ClothDctTestFrames.SineCloth(16, 2);
            var encoded = cloth.Encode(ToleranceMillimeters);
            var data = encoded.Data.ToArray();
            var offsets = encoded.FrameOffsets.ToArray();
            var coefficients = new float[encoded.Grid.CoefficientCount];

            Assert.Throws<InvalidDataException>(() =>
                ClothDctCodec.DecodeFrame(encoded.Grid, encoded.Steps, data, offsets[0], offsets[1] - 1, coefficients));
        }

        [Test]
        public void FrameOffsetsThatDoNotCoverTheBytesAreAnError()
        {
            var cloth = ClothDctTestFrames.SineCloth(16, 2);
            var encoded = cloth.Encode(ToleranceMillimeters);
            var data = encoded.Data.ToArray();
            var offsets = encoded.FrameOffsets.ToArray();
            offsets[offsets.Length - 1]--;

            Assert.Throws<InvalidDataException>(() => new ClothDctDecoder(encoded.Grid, encoded.Steps, data, offsets));
        }

        [Test]
        public void FramesOfTheWrongSizeOrWithNaNAreAnError()
        {
            var tolerances = new[] { 0.01f, 0.01f, 0.01f };

            Assert.Throws<ArgumentException>(() => ClothDctCodec.Encode(2, 2, new[] { new float[11] }, tolerances));
            Assert.Throws<ArgumentException>(() => ClothDctCodec.Encode(2, 2, Array.Empty<float[]>(), tolerances));
            var withNaN = new float[12];
            withNaN[5] = float.NaN;
            Assert.Throws<ArgumentException>(() => ClothDctCodec.Encode(2, 2, new[] { withNaN }, tolerances));
        }
    }
}
