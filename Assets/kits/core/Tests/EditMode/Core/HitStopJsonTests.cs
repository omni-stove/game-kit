using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class HitStopJsonTests
    {
        private const string _source = "hit-stop.json";

        private static readonly string[] _expectedItemNames = { "reason", "strengths" };
        private static readonly string[] _expectedStrengthItemNames = { "id", "seconds", "scale" };
        private static readonly string[] _expectedDefaultIds = { "light", "medium", "heavy" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = HitStopJson.Parse(
                "{\"reason\": \"impact\", \"strengths\": ["
                + "{\"id\": \"light\", \"seconds\": 0.05, \"scale\": 0.2},"
                + " {\"id\": \" crush \", \"seconds\": 0.3, \"scale\": 1}]}",
                _source);

            Assert.That(spec.Reason, Is.EqualTo("impact"));
            Assert.That(spec.Strengths.Count, Is.EqualTo(2));

            var light = spec.Strengths[0];
            Assert.That(light.Id, Is.EqualTo("light"));
            Assert.That(light.Seconds, Is.EqualTo(0.05f));
            Assert.That(light.Scale, Is.EqualTo(0.2f));

            var crush = spec.Strengths[1];
            Assert.That(crush.Id, Is.EqualTo("crush"));
            Assert.That(crush.Seconds, Is.EqualTo(0.3f));
            Assert.That(crush.Scale, Is.EqualTo(1f));

            Assert.That(spec.Find("crush"), Is.SameAs(crush));
            Assert.That(spec.Find("missing"), Is.Null);
            Assert.That(spec.Find(null), Is.Null);
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var empty = HitStopJson.Parse("{}", _source);

            Assert.That(empty.Reason, Is.EqualTo("hitStop"));
            Assert.That(IdsOf(empty), Is.EqualTo(_expectedDefaultIds));
            Assert.That(empty.Find("light").Seconds, Is.EqualTo(0.04f));
            Assert.That(empty.Find("light").Scale, Is.EqualTo(0.1f));
            Assert.That(empty.Find("medium").Seconds, Is.EqualTo(0.07f));
            Assert.That(empty.Find("medium").Scale, Is.EqualTo(0.05f));
            Assert.That(empty.Find("heavy").Seconds, Is.EqualTo(0.12f));
            Assert.That(empty.Find("heavy").Scale, Is.EqualTo(0.02f));

            Assert.That(HitStopJson.Parse("{\"strengths\": []}", _source).Strengths, Is.Empty);
            Assert.That(HitStopJson.Parse("{\"reason\": \" impact \"}", _source).Reason, Is.EqualTo("impact"));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(HitStopJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(HitStopJson.StrengthItemNames, Is.EqualTo(_expectedStrengthItemNames));
            Assert.That(HitStopJson.ResourcePath, Is.EqualTo("Tuning/hit-stop"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var noId = Reject("{\"strengths\": [{\"seconds\": 0.1, \"scale\": 0.1}]}");
            var noSeconds = Reject("{\"strengths\": [{\"id\": \"light\", \"scale\": 0.1}]}");
            var noScale = Reject("{\"strengths\": [{\"id\": \"light\", \"seconds\": 0.1}]}");
            var zeroSeconds = Reject("{\"strengths\": [{\"id\": \"light\", \"seconds\": 0, \"scale\": 0.1}]}");
            var negativeSeconds = Reject("{\"strengths\": [{\"id\": \"light\", \"seconds\": -1, \"scale\": 0.1}]}");
            var zeroScale = Reject("{\"strengths\": [{\"id\": \"light\", \"seconds\": 0.1, \"scale\": 0}]}");
            var fastScale = Reject("{\"strengths\": [{\"id\": \"light\", \"seconds\": 0.1, \"scale\": 1.5}]}");
            var textScale = Reject("{\"strengths\": [{\"id\": \"light\", \"seconds\": 0.1, \"scale\": \"slow\"}]}");
            var twice = Reject("{\"strengths\": [{\"id\": \"light\", \"seconds\": 0.1, \"scale\": 0.1}, {\"id\": \"light\", \"seconds\": 0.2, \"scale\": 0.1}]}");
            var unknown = Reject("{\"strengths\": [{\"id\": \"light\", \"seconds\": 0.1, \"scale\": 0.1, \"speed\": 2}]}");
            var blankReason = Reject("{\"reason\": \" \"}");
            var numberReason = Reject("{\"reason\": 3}");
            var notAList = Reject("{\"strengths\": {}}");
            var unknownTop = Reject("{\"strength\": []}");

            Assert.That(noId.Item, Is.EqualTo("strengths[0].id"));
            Assert.That(noSeconds.Item, Is.EqualTo("strengths[0].seconds"));
            Assert.That(noScale.Item, Is.EqualTo("strengths[0].scale"));
            Assert.That(zeroSeconds.Item, Is.EqualTo("strengths[0].seconds"));
            Assert.That(zeroSeconds.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(negativeSeconds.Item, Is.EqualTo("strengths[0].seconds"));
            Assert.That(zeroScale.Item, Is.EqualTo("strengths[0].scale"));
            Assert.That(zeroScale.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(fastScale.Item, Is.EqualTo("strengths[0].scale"));
            Assert.That(textScale.Item, Is.EqualTo("strengths[0].scale"));
            Assert.That(twice.Item, Is.EqualTo("strengths"));
            Assert.That(unknown.Item, Is.EqualTo("strengths[0].speed"));
            Assert.That(blankReason.Item, Is.EqualTo("reason"));
            Assert.That(numberReason.Item, Is.EqualTo("reason"));
            Assert.That(notAList.Item, Is.EqualTo("strengths"));
            Assert.That(unknownTop.Item, Is.EqualTo("strength"));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => HitStopJson.Parse("{\"strengths\": [", _source));
            Assert.Throws<TuningJsonException>(() => HitStopJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => HitStopJson.Parse(null, _source));
        }

        [Test]
        public void TheSpecRefusesBadValues()
        {
            Assert.Throws<ArgumentException>(() => new HitStopStrength(null, 0.1f, 0.1f));
            Assert.Throws<ArgumentException>(() => new HitStopStrength(" ", 0.1f, 0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HitStopStrength("light", float.NaN, 0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HitStopStrength("light", float.PositiveInfinity, 0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HitStopStrength("light", 0.1f, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HitStopStrength("light", 0.1f, -0.1f));
            Assert.Throws<ArgumentException>(() => new HitStopSpec(string.Empty));
            Assert.Throws<ArgumentException>(() => new HitStopSpec(strengths: new HitStopStrength[] { null }));
            Assert.Throws<ArgumentException>(() => new HitStopSpec(strengths: new[]
            {
                new HitStopStrength("light", 0.1f, 0.1f),
                new HitStopStrength("light", 0.2f, 0.2f),
            }));
        }

        private static string[] IdsOf(HitStopSpec spec)
        {
            var ids = new string[spec.Strengths.Count];
            for (var i = 0; i < ids.Length; i++)
            {
                ids[i] = spec.Strengths[i].Id;
            }

            return ids;
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => HitStopJson.Parse(json, _source));
        }
    }
}
