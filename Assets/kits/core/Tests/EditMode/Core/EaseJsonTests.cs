using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class EaseJsonTests
    {
        private const string _source = "ease.json";
        private const string _tag = "[Test]";

        private static readonly string[] _expectedItemNames = { "backOvershoot", "elasticPeriod" };
        private static readonly string[] _curveItem = { "curve" };
        private static readonly string[] _introItem = { "intro" };
        private static readonly string[] _unknownWobble = { "[Test] 'intro.curve' has the unknown key 'wobble'; using 'linear'" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = EaseJson.Parse("{\"backOvershoot\": 2.5, \"elasticPeriod\": 0.45}", _source);

            Assert.That(spec.BackOvershoot, Is.EqualTo(2.5f));
            Assert.That(spec.ElasticPeriod, Is.EqualTo(0.45f));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var spec = EaseJson.Parse("{}", _source);

            Assert.That(spec.BackOvershoot, Is.EqualTo(1.70158f));
            Assert.That(spec.ElasticPeriod, Is.EqualTo(0.3f));
            Assert.That(EaseJson.Parse("{\"backOvershoot\": 0}", _source).BackOvershoot, Is.EqualTo(0f));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(EaseJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(EaseJson.ResourcePath, Is.EqualTo("Tuning/ease"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            Assert.That(Reject("{\"backOvershoot\": -1}").Item, Is.EqualTo("backOvershoot"));
            Assert.That(Reject("{\"backOvershoot\": \"big\"}").Item, Is.EqualTo("backOvershoot"));
            Assert.That(Reject("{\"elasticPeriod\": 0}").Item, Is.EqualTo("elasticPeriod"));
            Assert.That(Reject("{\"elasticPeriod\": null}").Item, Is.EqualTo("elasticPeriod"));
            Assert.That(Reject("{\"overshoot\": 2}").Item, Is.EqualTo("overshoot"));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => EaseJson.Parse("{\"backOvershoot\": ", _source));
            Assert.Throws<TuningJsonException>(() => EaseJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => EaseJson.Parse(null, _source));
        }

        [TestCase("linear", EaseKind.Linear)]
        [TestCase("easeInQuad", EaseKind.EaseInQuad)]
        [TestCase("easeOutQuad", EaseKind.EaseOutQuad)]
        [TestCase("easeInOutQuad", EaseKind.EaseInOutQuad)]
        [TestCase("easeInCubic", EaseKind.EaseInCubic)]
        [TestCase("easeOutCubic", EaseKind.EaseOutCubic)]
        [TestCase("easeInOutCubic", EaseKind.EaseInOutCubic)]
        [TestCase("easeOutBack", EaseKind.EaseOutBack)]
        [TestCase("easeOutElastic", EaseKind.EaseOutElastic)]
        [TestCase("easeOutBounce", EaseKind.EaseOutBounce)]
        public void EachKeyNamesOneKind(string key, EaseKind kind)
        {
            var problems = new List<string>();

            Assert.That(EaseJson.ReadKind(key, "curve", _tag, problems), Is.EqualTo(kind));
            Assert.That(EaseJson.Key(kind), Is.EqualTo(key));
            Assert.That(problems, Is.Empty);
        }

        [Test]
        public void EveryKindHasAKey()
        {
            // Unity の .NET には Enum.GetValues<TEnum>() が無いので、dotnet でだけ出る CA2263 を止める
#pragma warning disable CA2263
            var kinds = (EaseKind[])Enum.GetValues(typeof(EaseKind));
#pragma warning restore CA2263

            Assert.That(EaseJson.Keys.Count, Is.EqualTo(kinds.Length));
            Assert.That(EaseJson.Keys, Is.Unique);
            foreach (var kind in kinds)
            {
                Assert.That(EaseJson.TryKind(EaseJson.Key(kind), out var read), Is.True, kind.ToString());
                Assert.That(read, Is.EqualTo(kind));
            }
        }

        [TestCase("bounce")]
        [TestCase("EaseOutBack")]
        [TestCase(" easeOutBack")]
        [TestCase("")]
        [TestCase("7")]
        public void AnUnknownKeyIsLoggedAndFallsBackToLinear(string key)
        {
            var problems = new List<string>();

            Assert.That(EaseJson.ReadKind(key, "curve", _tag, problems), Is.EqualTo(EaseKind.Linear));
            Assert.That(problems, Is.EqualTo(new[] { "[Test] 'curve' has the unknown key '" + key + "'; using 'linear'" }));
            Assert.That(EaseJson.TryKind(key, out var kind), Is.False);
            Assert.That(kind, Is.EqualTo(EaseKind.Linear));
        }

        [Test]
        public void ReadsTheKindFromAnItemOfOtherData()
        {
            var problems = new List<string>();

            Assert.That(EaseJson.ReadKind(Fields("{\"curve\": \"easeOutBounce\"}"), "curve", EaseKind.EaseOutQuad, _tag, problems), Is.EqualTo(EaseKind.EaseOutBounce));
            Assert.That(EaseJson.ReadKind(Fields("{}"), "curve", EaseKind.EaseOutQuad, _tag, problems), Is.EqualTo(EaseKind.EaseOutQuad));
            Assert.That(problems, Is.Empty);
        }

        [Test]
        public void AnUnknownKeyInAnItemNamesItsPath()
        {
            var problems = new List<string>();
            var root = Fields("{\"intro\": {\"curve\": \"wobble\"}}", _introItem);
            var intro = root.Object("intro", _curveItem);

            Assert.That(EaseJson.ReadKind(intro, "curve", EaseKind.EaseOutQuad, _tag, problems), Is.EqualTo(EaseKind.Linear));
            Assert.That(problems, Is.EqualTo(_unknownWobble));
        }

        [Test]
        public void AnItemThatIsNotTextIsRefused()
        {
            var problems = new List<string>();

            var number = Assert.Throws<ServerDataJsonException>(() => EaseJson.ReadKind(Fields("{\"curve\": 3}"), "curve", EaseKind.Linear, _tag, problems));
            Assert.Throws<ServerDataJsonException>(() => EaseJson.ReadKind(Fields("{\"curve\": null}"), "curve", EaseKind.Linear, _tag, problems));

            Assert.That(number.Item, Is.EqualTo("curve"));
            Assert.That(problems, Is.Empty);
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            var problems = new List<string>();

            Assert.Throws<ArgumentNullException>(() => EaseJson.ReadKind(null, "curve", _tag, problems));
            Assert.Throws<ArgumentNullException>(() => EaseJson.ReadKind("linear", null, _tag, problems));
            Assert.Throws<ArgumentNullException>(() => EaseJson.ReadKind("linear", "curve", null, problems));
            Assert.Throws<ArgumentNullException>(() => EaseJson.ReadKind("linear", "curve", _tag, null));
            Assert.Throws<ArgumentNullException>(() => EaseJson.ReadKind(null, "curve", EaseKind.Linear, _tag, problems));
            Assert.Throws<ArgumentOutOfRangeException>(() => EaseJson.ReadKind(Fields("{}"), "curve", (EaseKind)99, _tag, problems));
            Assert.Throws<ArgumentOutOfRangeException>(() => EaseJson.Key((EaseKind)99));
        }

        private static ServerDataJson.Fields Fields(string json)
        {
            return Fields(json, _curveItem);
        }

        private static ServerDataJson.Fields Fields(string json, IReadOnlyList<string> known)
        {
            var node = ServerDataJson.ParseDocument(json, _source, "test JSON");
            return new ServerDataJson.Fields(_source, "test JSON", node, string.Empty, known);
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => EaseJson.Parse(json, _source));
        }
    }
}
