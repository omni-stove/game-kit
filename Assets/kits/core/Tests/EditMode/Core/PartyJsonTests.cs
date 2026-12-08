using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class PartyJsonTests
    {
        private static readonly string[] _expectedItemNames = { "maxMembers", "pollIntervalSeconds", "bucketPrefix" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = PartyJson.Parse(
                "{\"maxMembers\": 6, \"pollIntervalSeconds\": 2.5, \"bucketPrefix\": \"arena-party:\"}", "party.json");

            Assert.That(spec.MaxMembers, Is.EqualTo(6));
            Assert.That(spec.PollIntervalSeconds, Is.EqualTo(2.5f));
            Assert.That(spec.BucketPrefix, Is.EqualTo("arena-party:"));
        }

        [Test]
        public void TheDefaultsKeepTheCurrentPartyValues()
        {
            var empty = PartyJson.Parse("{}", "party.json");

            Assert.That(empty.MaxMembers, Is.EqualTo(4));
            Assert.That(empty.PollIntervalSeconds, Is.EqualTo(1f));
            Assert.That(empty.BucketPrefix, Is.EqualTo("party:"));
            Assert.That(PartySpec.DefaultMaxMembers, Is.EqualTo(PartyLobby.DefaultMaxMembers));
            Assert.That(PartySpec.DefaultPollIntervalSeconds, Is.EqualTo(PartyLobby.DefaultPollIntervalSeconds));
            Assert.That(PartySpec.Default.BucketPrefix, Is.EqualTo(PartySpec.DefaultBucketPrefix));
        }

        [Test]
        public void LeftOutItemsUseTheGivenDefaults()
        {
            var kit = new PartySpec(8, 3f, "arena-party:");

            var onlyMembers = PartyJson.Parse("{\"maxMembers\": 5}", "party.json", kit);

            Assert.That(onlyMembers.MaxMembers, Is.EqualTo(5));
            Assert.That(onlyMembers.PollIntervalSeconds, Is.EqualTo(3f));
            Assert.That(onlyMembers.BucketPrefix, Is.EqualTo("arena-party:"));
            Assert.Throws<ArgumentNullException>(() => PartyJson.Parse("{}", "party.json", null));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArgumentsAndThePathIsUnderTuning()
        {
            Assert.That(PartyJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(PartyJson.ResourcePath, Is.EqualTo("Tuning/party"));
            Assert.That(PartyJson.FileName, Is.EqualTo("party.json"));
        }

        [TestCase("{\"maxMembers\": 1}", "maxMembers")]
        [TestCase("{\"maxMembers\": 17}", "maxMembers")]
        [TestCase("{\"maxMembers\": \"4\"}", "maxMembers")]
        [TestCase("{\"pollIntervalSeconds\": 0}", "pollIntervalSeconds")]
        [TestCase("{\"pollIntervalSeconds\": -1}", "pollIntervalSeconds")]
        [TestCase("{\"bucketPrefix\": \"\"}", "bucketPrefix")]
        [TestCase("{\"bucketPrefix\": \"Party:\"}", "bucketPrefix")]
        [TestCase("{\"bucketPrefix\": \"a-prefix-that-is-longer-than-32-chars:\"}", "bucketPrefix")]
        public void ABadItemIsRejectedByName(string text, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => PartyJson.Parse(text, "party.json"));

            Assert.That(e.SourceName, Is.EqualTo("party.json"));
            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.Message, Does.StartWith("party JSON 'party.json' item '" + item + "' "));
        }

        [Test]
        public void AnUnknownItemIsRejectedWithTheKnownOnes()
        {
            var e = Assert.Throws<TuningJsonException>(() => PartyJson.Parse("{\"maxPlayers\": 4}", "party.json"));

            Assert.That(e.Item, Is.EqualTo("maxPlayers"));
            Assert.That(e.Message, Does.StartWith("party JSON 'party.json': unknown item 'maxPlayers' "));
            Assert.That(e.Message, Does.EndWith("known items here are maxMembers, pollIntervalSeconds, bucketPrefix"));
        }

        [Test]
        public void BrokenJsonIsRejected()
        {
            var broken = Assert.Throws<TuningJsonException>(() => PartyJson.Parse("{\"maxMembers\": ", "party.json"));

            Assert.That(broken.Item, Is.Null);
            Assert.Throws<ArgumentNullException>(() => PartyJson.Parse(null, "party.json"));
        }

        [Test]
        public void WritesEveryItemInTheFileOrder()
        {
            var text = PartyJson.Write(new PartySpec(6, 0.25f, "arena-party:"));

            Assert.That(
                text,
                Is.EqualTo("{\n  \"maxMembers\": 6,\n  \"pollIntervalSeconds\": 0.25,\n  \"bucketPrefix\": \"arena-party:\"\n}\n"));
            Assert.Throws<ArgumentNullException>(() => PartyJson.Write(null));
        }

        [Test]
        public void WhatIsWrittenReadsBackTheSame()
        {
            var spec = new PartySpec(12, 1.75f, "arena_party.v2:");

            var read = PartyJson.Parse(PartyJson.Write(spec), "party.json", PartySpec.Default);

            Assert.That(read.MaxMembers, Is.EqualTo(12));
            Assert.That(read.PollIntervalSeconds, Is.EqualTo(1.75f));
            Assert.That(read.BucketPrefix, Is.EqualTo("arena_party.v2:"));
        }

        [TestCase(0.1f)]
        [TestCase(1f / 3f)]
        [TestCase(0.3f)]
        [TestCase(16777217f)]
        public void AnyIntervalReadsBackTheSameAsTheFloatText(float interval)
        {
            var text = PartyJson.Write(new PartySpec(4, interval, "party:"));

            Assert.That(text, Does.Contain("\"pollIntervalSeconds\": " + JsonWriter.FloatText(interval) + ",\n"));
            Assert.That(PartyJson.Parse(text, "party.json").PollIntervalSeconds, Is.EqualTo(interval));
        }

        [Test]
        public void TheSpecRejectsBadValuesByArgumentName()
        {
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new PartySpec(maxMembers: 1)).ParamName, Is.EqualTo("maxMembers"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => new PartySpec(pollIntervalSeconds: float.PositiveInfinity)).ParamName,
                Is.EqualTo("pollIntervalSeconds"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => new PartySpec(pollIntervalSeconds: float.NaN)).ParamName,
                Is.EqualTo("pollIntervalSeconds"));
            Assert.That(Assert.Throws<ArgumentException>(() => new PartySpec(bucketPrefix: null)).ParamName, Is.EqualTo("bucketPrefix"));
            Assert.That(new PartySpec(2).MaxMembers, Is.EqualTo(PartyLobby.MinMaxMembers));
            Assert.That(new PartySpec(16).MaxMembers, Is.EqualTo(PartyLobby.MaxMaxMembers));
        }
    }
}
