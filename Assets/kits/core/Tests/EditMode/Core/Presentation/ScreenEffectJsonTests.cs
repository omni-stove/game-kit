using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ScreenEffectJsonTests
    {
        private const string _source = "screen-effects.json";

        private static readonly string[] _expectedItemNames =
        {
            "pulses",
            "motionBlurDecay",
            "radialBlurDecay",
            "chromaticAberrationDecay",
            "vignetteDecay",
            "lensDistortionDecay",
            "flashDecay",
            "depthOfFieldDecay",
        };

        private static readonly string[] _expectedPulseItemNames =
        {
            "id",
            "motionBlur",
            "radialBlur",
            "chromaticAberration",
            "vignette",
            "lensDistortion",
            "flash",
            "depthOfField",
        };

        private static readonly string[] _expectedDefaultIds = { "hit", "explosion", "special" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = ScreenEffectJson.Parse(
                "{\"pulses\": ["
                + "{\"id\": \"hit\", \"motionBlur\": 0.1, \"radialBlur\": 0.2, \"chromaticAberration\": 0.3,"
                + " \"vignette\": 0.4, \"lensDistortion\": 0.5, \"flash\": 0.6, \"depthOfField\": 0.7},"
                + " {\"id\": \" dash \", \"radialBlur\": 1}],"
                + " \"motionBlurDecay\": 1, \"radialBlurDecay\": 2, \"chromaticAberrationDecay\": 3,"
                + " \"vignetteDecay\": 4, \"lensDistortionDecay\": 5, \"flashDecay\": 6, \"depthOfFieldDecay\": 7}",
                _source);

            Assert.That(spec.Pulses.Count, Is.EqualTo(2));

            var hit = spec.Pulses[0];
            Assert.That(hit.Id, Is.EqualTo("hit"));
            Assert.That(hit.Strength(ScreenEffectKind.MotionBlur), Is.EqualTo(0.1f));
            Assert.That(hit.Strength(ScreenEffectKind.RadialBlur), Is.EqualTo(0.2f));
            Assert.That(hit.Strength(ScreenEffectKind.ChromaticAberration), Is.EqualTo(0.3f));
            Assert.That(hit.Strength(ScreenEffectKind.Vignette), Is.EqualTo(0.4f));
            Assert.That(hit.Strength(ScreenEffectKind.LensDistortion), Is.EqualTo(0.5f));
            Assert.That(hit.Strength(ScreenEffectKind.Flash), Is.EqualTo(0.6f));
            Assert.That(hit.Strength(ScreenEffectKind.DepthOfField), Is.EqualTo(0.7f));

            var dash = spec.Pulses[1];
            Assert.That(dash.Id, Is.EqualTo("dash"));
            Assert.That(dash.Strength(ScreenEffectKind.RadialBlur), Is.EqualTo(1f));
            Assert.That(dash.Strength(ScreenEffectKind.MotionBlur), Is.EqualTo(0f));
            Assert.That(dash.Strength(ScreenEffectKind.Flash), Is.EqualTo(0f));

            Assert.That(spec.DecayPerSecond(ScreenEffectKind.MotionBlur), Is.EqualTo(1f));
            Assert.That(spec.DecayPerSecond(ScreenEffectKind.RadialBlur), Is.EqualTo(2f));
            Assert.That(spec.DecayPerSecond(ScreenEffectKind.ChromaticAberration), Is.EqualTo(3f));
            Assert.That(spec.DecayPerSecond(ScreenEffectKind.Vignette), Is.EqualTo(4f));
            Assert.That(spec.DecayPerSecond(ScreenEffectKind.LensDistortion), Is.EqualTo(5f));
            Assert.That(spec.DecayPerSecond(ScreenEffectKind.Flash), Is.EqualTo(6f));
            Assert.That(spec.DecayPerSecond(ScreenEffectKind.DepthOfField), Is.EqualTo(7f));

            Assert.That(spec.Find("dash"), Is.SameAs(dash));
            Assert.That(spec.Find("missing"), Is.Null);
            Assert.That(spec.Find(null), Is.Null);
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var empty = ScreenEffectJson.Parse("{}", _source);

            Assert.That(IdsOf(empty), Is.EqualTo(_expectedDefaultIds));
            Assert.That(empty.DecayPerSecond(ScreenEffectKind.MotionBlur), Is.EqualTo(3f));
            Assert.That(empty.DecayPerSecond(ScreenEffectKind.RadialBlur), Is.EqualTo(3f));
            Assert.That(empty.DecayPerSecond(ScreenEffectKind.ChromaticAberration), Is.EqualTo(2.5f));
            Assert.That(empty.DecayPerSecond(ScreenEffectKind.Vignette), Is.EqualTo(1.5f));
            Assert.That(empty.DecayPerSecond(ScreenEffectKind.LensDistortion), Is.EqualTo(3f));
            Assert.That(empty.DecayPerSecond(ScreenEffectKind.Flash), Is.EqualTo(4f));
            Assert.That(empty.DecayPerSecond(ScreenEffectKind.DepthOfField), Is.EqualTo(1f));

            var hit = empty.Find("hit");
            Assert.That(hit.Strength(ScreenEffectKind.ChromaticAberration), Is.EqualTo(0.6f));
            Assert.That(hit.Strength(ScreenEffectKind.Vignette), Is.EqualTo(0.4f));
            Assert.That(hit.Strength(ScreenEffectKind.Flash), Is.EqualTo(0f));

            var explosion = empty.Find("explosion");
            Assert.That(explosion.Strength(ScreenEffectKind.RadialBlur), Is.EqualTo(0.5f));
            Assert.That(explosion.Strength(ScreenEffectKind.ChromaticAberration), Is.EqualTo(0.5f));
            Assert.That(explosion.Strength(ScreenEffectKind.LensDistortion), Is.EqualTo(0.4f));
            Assert.That(explosion.Strength(ScreenEffectKind.Flash), Is.EqualTo(0.8f));
            Assert.That(explosion.Strength(ScreenEffectKind.Vignette), Is.EqualTo(0f));

            var special = empty.Find("special");
            Assert.That(special.Strength(ScreenEffectKind.RadialBlur), Is.EqualTo(0.7f));
            Assert.That(special.Strength(ScreenEffectKind.ChromaticAberration), Is.EqualTo(0.3f));
            Assert.That(special.Strength(ScreenEffectKind.Flash), Is.EqualTo(0.5f));

            Assert.That(ScreenEffectJson.Parse("{\"pulses\": []}", _source).Pulses, Is.Empty);
            Assert.That(ScreenEffectJson.Parse("{\"flashDecay\": 8}", _source).DecayPerSecond(ScreenEffectKind.Flash), Is.EqualTo(8f));
            Assert.That(ScreenEffectJson.Parse("{\"flashDecay\": 8}", _source).DecayPerSecond(ScreenEffectKind.Vignette), Is.EqualTo(1.5f));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(ScreenEffectJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(ScreenEffectJson.PulseItemNames, Is.EqualTo(_expectedPulseItemNames));
            Assert.That(ScreenEffectJson.ResourcePath, Is.EqualTo("Tuning/screen-effects"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var noId = Reject("{\"pulses\": [{\"flash\": 0.5}]}");
            var blankId = Reject("{\"pulses\": [{\"id\": \" \", \"flash\": 0.5}]}");
            var overOne = Reject("{\"pulses\": [{\"id\": \"hit\", \"flash\": 1.5}]}");
            var negative = Reject("{\"pulses\": [{\"id\": \"hit\", \"vignette\": -0.1}]}");
            var textStrength = Reject("{\"pulses\": [{\"id\": \"hit\", \"motionBlur\": \"strong\"}]}");
            var twice = Reject("{\"pulses\": [{\"id\": \"hit\"}, {\"id\": \"hit\"}]}");
            var unknown = Reject("{\"pulses\": [{\"id\": \"hit\", \"bloom\": 0.5}]}");
            var zeroDecay = Reject("{\"flashDecay\": 0}");
            var negativeDecay = Reject("{\"vignetteDecay\": -1}");
            var textDecay = Reject("{\"motionBlurDecay\": \"fast\"}");
            var nullDecay = Reject("{\"depthOfFieldDecay\": null}");
            var notAList = Reject("{\"pulses\": {}}");
            var unknownTop = Reject("{\"pulse\": []}");

            Assert.That(noId.Item, Is.EqualTo("pulses[0].id"));
            Assert.That(blankId.Item, Is.EqualTo("pulses[0].id"));
            Assert.That(overOne.Item, Is.EqualTo("pulses[0].flash"));
            Assert.That(overOne.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(negative.Item, Is.EqualTo("pulses[0].vignette"));
            Assert.That(textStrength.Item, Is.EqualTo("pulses[0].motionBlur"));
            Assert.That(twice.Item, Is.EqualTo("pulses"));
            Assert.That(unknown.Item, Is.EqualTo("pulses[0].bloom"));
            Assert.That(zeroDecay.Item, Is.EqualTo("flashDecay"));
            Assert.That(zeroDecay.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(negativeDecay.Item, Is.EqualTo("vignetteDecay"));
            Assert.That(textDecay.Item, Is.EqualTo("motionBlurDecay"));
            Assert.That(nullDecay.Item, Is.EqualTo("depthOfFieldDecay"));
            Assert.That(notAList.Item, Is.EqualTo("pulses"));
            Assert.That(unknownTop.Item, Is.EqualTo("pulse"));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => ScreenEffectJson.Parse("{\"pulses\": [", _source));
            Assert.Throws<TuningJsonException>(() => ScreenEffectJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => ScreenEffectJson.Parse(null, _source));
        }

        [Test]
        public void TheSpecRefusesBadValues()
        {
            Assert.Throws<ArgumentException>(() => new ScreenEffectPulse(null));
            Assert.Throws<ArgumentException>(() => new ScreenEffectPulse(" "));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ScreenEffectPulse("hit", motionBlur: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ScreenEffectPulse("hit", depthOfField: 1.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ScreenEffectSpec(radialBlurDecay: float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ScreenEffectSpec(lensDistortionDecay: float.NaN));
            Assert.Throws<ArgumentException>(() => new ScreenEffectSpec(new ScreenEffectPulse[] { null }));
            Assert.Throws<ArgumentException>(() => new ScreenEffectSpec(new[]
            {
                new ScreenEffectPulse("hit", flash: 0.1f),
                new ScreenEffectPulse("hit", flash: 0.2f),
            }));
            Assert.Throws<ArgumentOutOfRangeException>(() => ScreenEffectSpec.Default.DecayPerSecond((ScreenEffectKind)7));
        }

        private static string[] IdsOf(ScreenEffectSpec spec)
        {
            var ids = new string[spec.Pulses.Count];
            for (var i = 0; i < ids.Length; i++)
            {
                ids[i] = spec.Pulses[i].Id;
            }

            return ids;
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => ScreenEffectJson.Parse(json, _source));
        }
    }
}
