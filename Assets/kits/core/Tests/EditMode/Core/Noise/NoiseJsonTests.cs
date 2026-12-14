using System;
using System.Text;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class NoiseJsonTests
    {
        private const string _source = "noise.json";

        private const string _value = "{\"type\": \"Value\"}";

        private static readonly string[] _expectedItemNames = { "seed", "root" };

        private static readonly string[] _expectedBasisItemNames = { "type", "frequency", "seedOffset", "rotation3D" };

        private static readonly string[] _expectedCellularItemNames =
        {
            "type", "frequency", "seedOffset", "rotation3D", "distanceFunction", "returnType", "jitter",
        };

        private static readonly string[] _expectedFractalItemNames = { "type", "source", "octaves", "lacunarity", "gain", "weightedStrength" };

        private static readonly string[] _expectedPingPongItemNames =
        {
            "type", "source", "octaves", "lacunarity", "gain", "weightedStrength", "pingPongStrength",
        };

        private static readonly string[] _expectedWarpItemNames =
        {
            "type", "source", "warpType", "amplitude", "frequency", "fractal", "octaves", "lacunarity", "gain", "seedOffset", "rotation3D",
        };

        private static readonly string[] _expectedCombineItemNames = { "type", "a", "b" };

        private static readonly string[] _expectedBlendItemNames = { "type", "a", "b", "amount", "mask" };

        private static readonly string[] _expectedScaleOffsetItemNames = { "type", "source", "scale", "offset" };

        [Test]
        public void ReadsARidgedRangeUnderADomainWarp()
        {
            var spec = NoiseJson.Parse(
                "{\"seed\": 42, \"root\": {\"type\": \"DomainWarp\", \"warpType\": \"BasicGrid\", \"amplitude\": 25.5, \"frequency\": 0.004,"
                + " \"fractal\": \"Independent\", \"octaves\": 4, \"lacunarity\": 1.8, \"gain\": 0.6, \"seedOffset\": 3, \"rotation3D\": \"ImproveXZPlanes\","
                + " \"source\": {\"type\": \"Ridged\", \"octaves\": 6, \"lacunarity\": 2.2, \"gain\": 0.45, \"weightedStrength\": 0.7,"
                + " \"source\": {\"type\": \"OpenSimplex2\", \"frequency\": 0.02, \"seedOffset\": -1, \"rotation3D\": \"ImproveXYPlanes\"}}}}",
                _source);

            Assert.That(spec.Seed, Is.EqualTo(42));
            var warp = (NoiseWarpSpec)spec.Root;
            Assert.That(warp.Kind, Is.EqualTo(NoiseNodeKind.DomainWarp));
            Assert.That(warp.WarpType, Is.EqualTo(NoiseWarpType.BasicGrid));
            Assert.That(warp.Amplitude, Is.EqualTo(25.5f));
            Assert.That(warp.Frequency, Is.EqualTo(0.004f));
            Assert.That(warp.Fractal, Is.EqualTo(NoiseWarpFractalType.Independent));
            Assert.That(warp.Octaves, Is.EqualTo(4));
            Assert.That(warp.Lacunarity, Is.EqualTo(1.8f));
            Assert.That(warp.Gain, Is.EqualTo(0.6f));
            Assert.That(warp.SeedOffset, Is.EqualTo(3));
            Assert.That(warp.Rotation3D, Is.EqualTo(NoiseRotation3D.ImproveXZPlanes));

            var ridged = (NoiseFractalSpec)warp.Source;
            Assert.That(ridged.Kind, Is.EqualTo(NoiseNodeKind.Ridged));
            Assert.That(ridged.FractalType, Is.EqualTo(NoiseFractalType.Ridged));
            Assert.That(ridged.Octaves, Is.EqualTo(6));
            Assert.That(ridged.Lacunarity, Is.EqualTo(2.2f));
            Assert.That(ridged.Gain, Is.EqualTo(0.45f));
            Assert.That(ridged.WeightedStrength, Is.EqualTo(0.7f));

            Assert.That(ridged.Source.Kind, Is.EqualTo(NoiseNodeKind.OpenSimplex2));
            Assert.That(ridged.Source.NoiseType, Is.EqualTo(NoiseType.OpenSimplex2));
            Assert.That(ridged.Source.Frequency, Is.EqualTo(0.02f));
            Assert.That(ridged.Source.SeedOffset, Is.EqualTo(-1));
            Assert.That(ridged.Source.Rotation3D, Is.EqualTo(NoiseRotation3D.ImproveXYPlanes));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var spec = NoiseJson.Parse("{\"root\": {\"type\": \"Cellular\"}}", _source);

            Assert.That(spec.Seed, Is.EqualTo(NoiseSpec.DefaultSeed));
            Assert.That(NoiseSpec.DefaultSeed, Is.EqualTo(1337));
            var cellular = (NoiseBasisSpec)spec.Root;
            Assert.That(cellular.NoiseType, Is.EqualTo(NoiseType.Cellular));
            Assert.That(cellular.Frequency, Is.EqualTo(0.01f));
            Assert.That(cellular.SeedOffset, Is.EqualTo(0));
            Assert.That(cellular.Rotation3D, Is.EqualTo(NoiseRotation3D.None));
            Assert.That(cellular.DistanceFunction, Is.EqualTo(NoiseCellularDistance.EuclideanSq));
            Assert.That(cellular.ReturnType, Is.EqualTo(NoiseCellularReturn.Distance));
            Assert.That(cellular.Jitter, Is.EqualTo(1f));

            var fractal = (NoiseFractalSpec)NoiseJson.Parse("{\"root\": {\"type\": \"PingPong\", \"source\": " + _value + "}}", _source).Root;
            Assert.That(fractal.Octaves, Is.EqualTo(3));
            Assert.That(fractal.Lacunarity, Is.EqualTo(2f));
            Assert.That(fractal.Gain, Is.EqualTo(0.5f));
            Assert.That(fractal.WeightedStrength, Is.EqualTo(0f));
            Assert.That(fractal.PingPongStrength, Is.EqualTo(2f));

            var warp = (NoiseWarpSpec)NoiseJson.Parse("{\"root\": {\"type\": \"DomainWarp\", \"source\": " + _value + "}}", _source).Root;
            Assert.That(warp.WarpType, Is.EqualTo(NoiseWarpType.OpenSimplex2));
            Assert.That(warp.Amplitude, Is.EqualTo(1f));
            Assert.That(warp.Frequency, Is.EqualTo(0.01f));
            Assert.That(warp.Fractal, Is.EqualTo(NoiseWarpFractalType.None));
            Assert.That(warp.SeedOffset, Is.EqualTo(0));

            var blend = (NoiseCombineSpec)NoiseJson.Parse("{\"root\": {\"type\": \"Blend\", \"a\": " + _value + ", \"b\": " + _value + "}}", _source).Root;
            Assert.That(blend.Amount, Is.EqualTo(0.5f));
            Assert.That(blend.Mask, Is.Null);

            var scaled = (NoiseScaleOffsetSpec)NoiseJson.Parse("{\"root\": {\"type\": \"ScaleOffset\", \"source\": " + _value + "}}", _source).Root;
            Assert.That(scaled.Scale, Is.EqualTo(1f));
            Assert.That(scaled.Offset, Is.EqualTo(0f));
        }

        [Test]
        public void ReadsTheCellularItems()
        {
            var spec = NoiseJson.Parse(
                "{\"root\": {\"type\": \"Cellular\", \"distanceFunction\": \"Hybrid\", \"returnType\": \"Distance2Div\", \"jitter\": 0.25}}", _source);

            var cellular = (NoiseBasisSpec)spec.Root;
            Assert.That(cellular.DistanceFunction, Is.EqualTo(NoiseCellularDistance.Hybrid));
            Assert.That(cellular.ReturnType, Is.EqualTo(NoiseCellularReturn.Distance2Div));
            Assert.That(cellular.Jitter, Is.EqualTo(0.25f));
        }

        [TestCase("Add", NoiseNodeKind.Add)]
        [TestCase("Multiply", NoiseNodeKind.Multiply)]
        [TestCase("Min", NoiseNodeKind.Min)]
        [TestCase("Max", NoiseNodeKind.Max)]
        [TestCase("Blend", NoiseNodeKind.Blend)]
        public void ReadsEachCombination(string type, NoiseNodeKind kind)
        {
            var spec = NoiseJson.Parse(
                "{\"root\": {\"type\": \"" + type + "\", \"a\": {\"type\": \"Perlin\"}, \"b\": {\"type\": \"Value\", \"seedOffset\": 2}}}", _source);

            var combine = (NoiseCombineSpec)spec.Root;
            Assert.That(combine.Kind, Is.EqualTo(kind));
            Assert.That(combine.Operation, Is.EqualTo(kind));
            Assert.That(combine.A.Kind, Is.EqualTo(NoiseNodeKind.Perlin));
            Assert.That(((NoiseBasisSpec)combine.B).SeedOffset, Is.EqualTo(2));
        }

        [Test]
        public void ReadsABlendMaskAndAScaleOffset()
        {
            var spec = NoiseJson.Parse(
                "{\"root\": {\"type\": \"ScaleOffset\", \"scale\": 0.5, \"offset\": -0.25, \"source\":"
                + " {\"type\": \"Blend\", \"a\": " + _value + ", \"b\": " + _value + ", \"mask\": {\"type\": \"Perlin\", \"frequency\": 0.001}}}}",
                _source);

            var scaled = (NoiseScaleOffsetSpec)spec.Root;
            Assert.That(scaled.Scale, Is.EqualTo(0.5f));
            Assert.That(scaled.Offset, Is.EqualTo(-0.25f));
            var blend = (NoiseCombineSpec)scaled.Source;
            Assert.That(blend.Mask.Kind, Is.EqualTo(NoiseNodeKind.Perlin));
            Assert.That(((NoiseBasisSpec)blend.Mask).Frequency, Is.EqualTo(0.001f));
        }

        [Test]
        public void TheSameTextGivesTheSameField()
        {
            const string text = "{\"seed\": 9, \"root\": {\"type\": \"FBm\", \"octaves\": 5, \"source\": {\"type\": \"Perlin\", \"frequency\": 0.05}}}";
            var first = new NoiseField(NoiseJson.Parse(text, _source));
            var second = new NoiseField(NoiseJson.Parse(text, _source));

            Assert.That(second.Sample(17.5f, -3.25f), Is.EqualTo(first.Sample(17.5f, -3.25f)));
            Assert.That(second.Sample(17.5f, -3.25f, 8f), Is.EqualTo(first.Sample(17.5f, -3.25f, 8f)));
        }

        [TestCase("{\"seed\": 1}", "root")]
        [TestCase("{\"root\": null}", "root")]
        [TestCase("{\"root\": " + _value + ", \"extra\": 1}", "extra")]
        [TestCase("{\"seed\": 1.5, \"root\": " + _value + "}", "seed")]
        [TestCase("{\"seed\": \"7\", \"root\": " + _value + "}", "seed")]
        [TestCase("{\"root\": {\"frequency\": 0.1}}", "root.type")]
        [TestCase("{\"root\": {\"type\": \"Simplex\"}}", "root.type")]
        [TestCase("{\"root\": {\"type\": \"value\"}}", "root.type")]
        [TestCase("{\"root\": {\"type\": \"Value\", \"colour\": 1}}", "root.colour")]
        [TestCase("{\"root\": {\"type\": \"Perlin\", \"jitter\": 0.5}}", "root.jitter")]
        [TestCase("{\"root\": {\"type\": \"Value\", \"frequency\": 0}}", "root.frequency")]
        [TestCase("{\"root\": {\"type\": \"Value\", \"frequency\": -0.01}}", "root.frequency")]
        [TestCase("{\"root\": {\"type\": \"Value\", \"frequency\": 1e39}}", "root.frequency")]
        [TestCase("{\"root\": {\"type\": \"Cellular\", \"jitter\": -1}}", "root.jitter")]
        [TestCase("{\"root\": {\"type\": \"Cellular\", \"returnType\": \"Nearest\"}}", "root.returnType")]
        [TestCase("{\"root\": {\"type\": \"Value\", \"rotation3D\": \"XY\"}}", "root.rotation3D")]
        [TestCase("{\"root\": {\"type\": \"FBm\"}}", "root.source")]
        [TestCase("{\"root\": {\"type\": \"FBm\", \"source\": {\"type\": \"Add\", \"a\": " + _value + ", \"b\": " + _value + "}}}", "root.source")]
        [TestCase("{\"root\": {\"type\": \"FBm\", \"source\": {\"type\": \"Ridged\", \"source\": " + _value + "}}}", "root.source")]
        [TestCase("{\"root\": {\"type\": \"FBm\", \"octaves\": 0, \"source\": " + _value + "}}", "root.octaves")]
        [TestCase("{\"root\": {\"type\": \"FBm\", \"octaves\": 17, \"source\": " + _value + "}}", "root.octaves")]
        [TestCase("{\"root\": {\"type\": \"FBm\", \"octaves\": 2.5, \"source\": " + _value + "}}", "root.octaves")]
        [TestCase("{\"root\": {\"type\": \"FBm\", \"pingPongStrength\": 3, \"source\": " + _value + "}}", "root.pingPongStrength")]
        [TestCase("{\"root\": {\"type\": \"Ridged\", \"source\": {\"type\": \"Value\", \"frequency\": 0}}}", "root.source.frequency")]
        [TestCase("{\"root\": {\"type\": \"DomainWarp\"}}", "root.source")]
        [TestCase("{\"root\": {\"type\": \"DomainWarp\", \"octaves\": 4, \"source\": " + _value + "}}", "root.octaves")]
        [TestCase("{\"root\": {\"type\": \"DomainWarp\", \"gain\": 0.4, \"source\": " + _value + "}}", "root.gain")]
        [TestCase("{\"root\": {\"type\": \"DomainWarp\", \"fractal\": \"Progressive\", \"octaves\": 0, \"source\": " + _value + "}}", "root.octaves")]
        [TestCase("{\"root\": {\"type\": \"DomainWarp\", \"warpType\": \"Grid\", \"source\": " + _value + "}}", "root.warpType")]
        [TestCase("{\"root\": {\"type\": \"DomainWarp\", \"frequency\": 0, \"source\": " + _value + "}}", "root.frequency")]
        [TestCase("{\"root\": {\"type\": \"DomainWarp\", \"source\": {\"type\": \"Value\", \"jitter\": 1}}}", "root.source.jitter")]
        [TestCase("{\"root\": {\"type\": \"Add\", \"a\": " + _value + "}}", "root.b")]
        [TestCase("{\"root\": {\"type\": \"Add\", \"a\": " + _value + ", \"b\": " + _value + ", \"amount\": 0.5}}", "root.amount")]
        [TestCase("{\"root\": {\"type\": \"Max\", \"a\": " + _value + ", \"b\": " + _value + ", \"mask\": " + _value + "}}", "root.mask")]
        [TestCase("{\"root\": {\"type\": \"Blend\", \"a\": " + _value + ", \"b\": " + _value + ", \"amount\": 1.5}}", "root.amount")]
        [TestCase("{\"root\": {\"type\": \"Blend\", \"a\": " + _value + ", \"b\": " + _value + ", \"amount\": 0.2, \"mask\": " + _value + "}}", "root.amount")]
        [TestCase("{\"root\": {\"type\": \"Blend\", \"a\": " + _value + ", \"b\": {\"type\": \"Min\"}}}", "root.b.a")]
        [TestCase("{\"root\": {\"type\": \"ScaleOffset\", \"scale\": 2}}", "root.source")]
        [TestCase("{\"root\": {\"type\": \"ScaleOffset\", \"scale\": [2], \"source\": " + _value + "}}", "root.scale")]
        public void AWrongItemIsRejectedWithItsPath(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => NoiseJson.Parse(json, _source));

            Assert.That(e.SourceName, Is.EqualTo(_source));
            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.Message, Does.Contain(item));
        }

        [TestCase("")]
        [TestCase("{\"root\": ")]
        [TestCase("[]")]
        [TestCase("{\"root\": {\"type\": \"Value\"},}")]
        public void TextThatIsNotANoiseObjectIsRejected(string json)
        {
            var e = Assert.Throws<TuningJsonException>(() => NoiseJson.Parse(json, _source));

            Assert.That(e.SourceName, Is.EqualTo(_source));
            Assert.That(e.Item, Is.Null);
        }

        [Test]
        public void ADeepCombinationWithinTheLimitIsRead()
        {
            var spec = NoiseJson.Parse(Nested(NoiseJson.MaxDepth - 2), _source);

            var depth = 0;
            var node = spec.Root;
            while (node is NoiseScaleOffsetSpec scaled)
            {
                depth++;
                node = scaled.Source;
            }

            Assert.That(depth, Is.EqualTo(NoiseJson.MaxDepth - 2));
            Assert.That(node.Kind, Is.EqualTo(NoiseNodeKind.Value));
        }

        [Test]
        public void ACombinationNestedTooDeeplyIsRejected()
        {
            var e = Assert.Throws<TuningJsonException>(() => NoiseJson.Parse(Nested(NoiseJson.MaxDepth), _source));

            Assert.That(e.Message, Does.Contain("too deep"));
        }

        [Test]
        public void ANullTextIsAnError()
        {
            Assert.Throws<ArgumentNullException>(() => NoiseJson.Parse(null, _source));
        }

        [Test]
        public void TheItemNamesStayAsWritten()
        {
            Assert.That(NoiseJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(NoiseJson.BasisItemNames, Is.EqualTo(_expectedBasisItemNames));
            Assert.That(NoiseJson.CellularItemNames, Is.EqualTo(_expectedCellularItemNames));
            Assert.That(NoiseJson.FractalItemNames, Is.EqualTo(_expectedFractalItemNames));
            Assert.That(NoiseJson.PingPongItemNames, Is.EqualTo(_expectedPingPongItemNames));
            Assert.That(NoiseJson.WarpItemNames, Is.EqualTo(_expectedWarpItemNames));
            Assert.That(NoiseJson.CombineItemNames, Is.EqualTo(_expectedCombineItemNames));
            Assert.That(NoiseJson.BlendItemNames, Is.EqualTo(_expectedBlendItemNames));
            Assert.That(NoiseJson.ScaleOffsetItemNames, Is.EqualTo(_expectedScaleOffsetItemNames));
        }

        [Test]
        public void EveryNodeKindHasItsItems()
        {
            // Unity の .NET には Enum.GetValues<TEnum>() が無いので、dotnet でだけ出る CA2263 を止める
#pragma warning disable CA2263
            var kinds = (NoiseNodeKind[])Enum.GetValues(typeof(NoiseNodeKind));
#pragma warning restore CA2263
            foreach (NoiseNodeKind kind in kinds)
            {
                Assert.That(NoiseJson.NodeItemNames(kind), Does.Contain("type"));
            }
        }

        // ScaleOffset を levels 段重ね、いちばん内側に Value を置く。トップの object と合わせて levels + 2 段になる。
        private static string Nested(int levels)
        {
            var text = new StringBuilder("{\"root\": ");
            for (var i = 0; i < levels; i++)
            {
                text.Append("{\"type\": \"ScaleOffset\", \"source\": ");
            }

            text.Append(_value);
            text.Append('}', levels);
            text.Append('}');
            return text.ToString();
        }
    }
}
