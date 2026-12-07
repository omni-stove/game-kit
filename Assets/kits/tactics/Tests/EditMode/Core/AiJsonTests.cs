using System;
using GameKit.Core;
using NUnit.Framework;

namespace Tactics.Core.Tests
{
    public sealed class AiJsonTests
    {
        private const string _source = "ai.json";

        [Test]
        public void EachEntryBecomesOneProfileInTheOrderWritten()
        {
            var catalog = AiJson.Parse(
                "{ \"profiles\": [ { \"id\": \"hunter\", \"killWeight\": 25 }, { \"id\": \"guard\", \"approachWeight\": 0.1, \"waitUntilInRange\": true } ] }",
                _source);

            Assert.That(catalog.Profiles, Has.Count.EqualTo(2));
            Assert.That(catalog.Profiles[0].Id, Is.EqualTo("hunter"));
            Assert.That(catalog.Profiles[0].KillWeight, Is.EqualTo(25f));
            Assert.That(catalog.Profiles[1].Id, Is.EqualTo("guard"));
            Assert.That(catalog.Profiles[1].ApproachWeight, Is.EqualTo(0.1f));
            Assert.That(catalog.Profiles[1].WaitUntilInRange, Is.True);
        }

        [Test]
        public void ZeroWeightsAndATrimmedIdAreAccepted()
        {
            var catalog = AiJson.Parse(
                "{ \"profiles\": [ { \"id\": \" idle \", \"damageWeight\": 0, \"killWeight\": 0, \"dangerWeight\": 0, \"approachWeight\": 0, \"waitUntilInRange\": false } ] }",
                _source);

            var idle = catalog.Find("idle");
            Assert.That(idle.DamageWeight, Is.EqualTo(0f));
            Assert.That(idle.KillWeight, Is.EqualTo(0f));
            Assert.That(idle.DangerWeight, Is.EqualTo(0f));
            Assert.That(idle.ApproachWeight, Is.EqualTo(0f));
            Assert.That(idle.WaitUntilInRange, Is.False);
        }

        [TestCase("{ \"profiles\": [ { \"id\": \"  \" } ] }", "profiles[0].id")]
        [TestCase("{ \"profiles\": [ { \"id\": \"a\" }, { \"id\": \" a\" } ] }", "profiles[1].id")]
        [TestCase("{ \"profiles\": [ { \"id\": \"a\", \"damageWeight\": -0.01 } ] }", "profiles[0].damageWeight")]
        [TestCase("{ \"profiles\": [ { \"id\": \"a\", \"killWeight\": \"high\" } ] }", "profiles[0].killWeight")]
        [TestCase("{ \"profiles\": [ { \"id\": \"a\", \"aggression\": 1 } ] }", "profiles[0].aggression")]
        [TestCase("{ \"profiles\": \"aggressive\" }", "profiles")]
        public void AnEntryJustPastItsLimitIsRefusedAtItsItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => AiJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void ARepeatedIdIsNamedInTheMessage()
        {
            var e = Assert.Throws<TuningJsonException>(() => AiJson.Parse("{ \"profiles\": [ { \"id\": \"a\" }, { \"id\": \"a\" } ] }", _source));

            Assert.That(e.Message, Does.Contain("id 'a' is used by more than one ai profile"));
        }

        [TestCase("{")]
        [TestCase("{ \"profiles\": [ ")]
        [TestCase("[]")]
        public void TextThatIsNotAJsonObjectIsRefused(string json)
        {
            var e = Assert.Throws<TuningJsonException>(() => AiJson.Parse(json, _source));

            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void NoTextIsTheCallersMistake()
        {
            Assert.Throws<ArgumentNullException>(() => AiJson.Parse(null, _source));
        }
    }
}
