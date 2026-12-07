using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class LobbySearchJsonTests
    {
        private static readonly string[] _expectedItemNames =
        {
            "quickMatchIntervalSeconds",
            "quickMatchTimeoutSeconds",
            "joinCodeTimeoutSeconds",
            "serverBrowserTimeoutSeconds",
            "maxSearchResults",
            "maxBrowserResults",
            "serverPingTimeoutSeconds",
        };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = LobbySearchJson.Parse(
                "{\"quickMatchIntervalSeconds\": 2, \"quickMatchTimeoutSeconds\": 60, \"joinCodeTimeoutSeconds\": 10.5, \"serverBrowserTimeoutSeconds\": 20,"
                + " \"maxSearchResults\": 10, \"maxBrowserResults\": 150, \"serverPingTimeoutSeconds\": 3.5}",
                "lobby-search.json");

            Assert.That(spec.QuickMatchIntervalSeconds, Is.EqualTo(2f));
            Assert.That(spec.QuickMatchTimeoutSeconds, Is.EqualTo(60f));
            Assert.That(spec.JoinCodeTimeoutSeconds, Is.EqualTo(10.5f));
            Assert.That(spec.ServerBrowserTimeoutSeconds, Is.EqualTo(20f));
            Assert.That(spec.MaxSearchResults, Is.EqualTo(10));
            Assert.That(spec.MaxBrowserResults, Is.EqualTo(150));
            Assert.That(spec.ServerPingTimeoutSeconds, Is.EqualTo(3.5f));
        }

        [Test]
        public void TheDefaultsKeepTheCurrentSearchValues()
        {
            var empty = LobbySearchJson.Parse("{}", "lobby-search.json");

            Assert.That(empty.QuickMatchIntervalSeconds, Is.EqualTo(5f));
            Assert.That(empty.QuickMatchTimeoutSeconds, Is.EqualTo(30f));
            Assert.That(empty.JoinCodeTimeoutSeconds, Is.EqualTo(15f));
            Assert.That(empty.ServerBrowserTimeoutSeconds, Is.EqualTo(15f));
            Assert.That(LobbySearchSpec.Default.QuickMatchIntervalSeconds, Is.EqualTo(5f));
            Assert.That(LobbySearchSpec.Default.QuickMatchTimeoutSeconds, Is.EqualTo(30f));
            Assert.That(LobbySearchSpec.Default.JoinCodeTimeoutSeconds, Is.EqualTo(15f));
            Assert.That(LobbySearchSpec.Default.ServerBrowserTimeoutSeconds, Is.EqualTo(15f));
            Assert.That(empty.MaxSearchResults, Is.EqualTo(25));
            Assert.That(empty.MaxBrowserResults, Is.EqualTo(100));
            Assert.That(empty.ServerPingTimeoutSeconds, Is.EqualTo(2f));
            Assert.That(LobbySearchSpec.Default.MaxSearchResults, Is.EqualTo(25));
            Assert.That(LobbySearchSpec.Default.MaxBrowserResults, Is.EqualTo(100));
            Assert.That(LobbySearchSpec.Default.ServerPingTimeoutSeconds, Is.EqualTo(2f));
        }

        [Test]
        public void LeftOutItemsUseTheGivenDefaults()
        {
            var kit = new LobbySearchSpec(3f, 45f, 20f, 25f, 12, 80, 4f);

            var onlyJoinCode = LobbySearchJson.Parse("{\"joinCodeTimeoutSeconds\": 8}", "lobby-search.json", kit);

            Assert.That(onlyJoinCode.QuickMatchIntervalSeconds, Is.EqualTo(3f));
            Assert.That(onlyJoinCode.QuickMatchTimeoutSeconds, Is.EqualTo(45f));
            Assert.That(onlyJoinCode.JoinCodeTimeoutSeconds, Is.EqualTo(8f));
            Assert.That(onlyJoinCode.ServerBrowserTimeoutSeconds, Is.EqualTo(25f));
            Assert.That(onlyJoinCode.MaxSearchResults, Is.EqualTo(12));
            Assert.That(onlyJoinCode.MaxBrowserResults, Is.EqualTo(80));
            Assert.That(onlyJoinCode.ServerPingTimeoutSeconds, Is.EqualTo(4f));
            Assert.Throws<ArgumentNullException>(() => LobbySearchJson.Parse("{}", "lobby-search.json", null));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArgumentsAndThePathIsUnderTuning()
        {
            Assert.That(LobbySearchJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(LobbySearchJson.ResourcePath, Is.EqualTo("Tuning/lobby-search"));
            Assert.That(LobbySearchJson.FileName, Is.EqualTo("lobby-search.json"));
        }

        [TestCase("{\"quickMatchIntervalSeconds\": 0}", "quickMatchIntervalSeconds")]
        [TestCase("{\"quickMatchTimeoutSeconds\": -5}", "quickMatchTimeoutSeconds")]
        [TestCase("{\"joinCodeTimeoutSeconds\": 0}", "joinCodeTimeoutSeconds")]
        [TestCase("{\"serverBrowserTimeoutSeconds\": -1}", "serverBrowserTimeoutSeconds")]
        [TestCase("{\"serverBrowserTimeoutSeconds\": \"15\"}", "serverBrowserTimeoutSeconds")]
        [TestCase("{\"maxSearchResults\": 0}", "maxSearchResults")]
        [TestCase("{\"maxSearchResults\": 2.5}", "maxSearchResults")]
        [TestCase("{\"maxBrowserResults\": 201}", "maxBrowserResults")]
        [TestCase("{\"serverPingTimeoutSeconds\": 0}", "serverPingTimeoutSeconds")]
        public void ABadItemIsRejectedByName(string text, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => LobbySearchJson.Parse(text, "lobby-search.json"));

            Assert.That(e.SourceName, Is.EqualTo("lobby-search.json"));
            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.Message, Does.StartWith("lobby search JSON 'lobby-search.json' item '" + item + "' "));
        }

        [Test]
        public void AnUnknownItemIsRejectedWithTheKnownOnes()
        {
            var e = Assert.Throws<TuningJsonException>(() => LobbySearchJson.Parse("{\"timeoutSeconds\": 30}", "lobby-search.json"));

            Assert.That(e.Item, Is.EqualTo("timeoutSeconds"));
            Assert.That(e.Message, Does.StartWith("lobby search JSON 'lobby-search.json': unknown item 'timeoutSeconds' "));
            Assert.That(
                e.Message,
                Does.EndWith(
                    "known items here are quickMatchIntervalSeconds, quickMatchTimeoutSeconds, joinCodeTimeoutSeconds, serverBrowserTimeoutSeconds, "
                    + "maxSearchResults, maxBrowserResults, serverPingTimeoutSeconds"));
        }

        [Test]
        public void BrokenJsonIsRejected()
        {
            var broken = Assert.Throws<TuningJsonException>(() => LobbySearchJson.Parse("{\"joinCodeTimeoutSeconds\": ", "lobby-search.json"));

            Assert.That(broken.Item, Is.Null);
            Assert.Throws<ArgumentNullException>(() => LobbySearchJson.Parse(null, "lobby-search.json"));
        }

        [Test]
        public void WritesEveryItemInTheFileOrder()
        {
            var text = LobbySearchJson.Write(new LobbySearchSpec(5f, 30f, 12.5f, 15f, 25, 100, 1.5f));

            Assert.That(
                text,
                Is.EqualTo(
                    "{\n  \"quickMatchIntervalSeconds\": 5,\n  \"quickMatchTimeoutSeconds\": 30,\n"
                    + "  \"joinCodeTimeoutSeconds\": 12.5,\n  \"serverBrowserTimeoutSeconds\": 15,\n"
                    + "  \"maxSearchResults\": 25,\n  \"maxBrowserResults\": 100,\n  \"serverPingTimeoutSeconds\": 1.5\n}\n"));
            Assert.Throws<ArgumentNullException>(() => LobbySearchJson.Write(null));
        }

        [Test]
        public void WhatIsWrittenReadsBackTheSame()
        {
            var spec = new LobbySearchSpec(0.5f, 90f, 7.25f, 40f, 1, 200, 0.75f);

            var read = LobbySearchJson.Parse(LobbySearchJson.Write(spec), "lobby-search.json", LobbySearchSpec.Default);

            Assert.That(read.QuickMatchIntervalSeconds, Is.EqualTo(0.5f));
            Assert.That(read.QuickMatchTimeoutSeconds, Is.EqualTo(90f));
            Assert.That(read.JoinCodeTimeoutSeconds, Is.EqualTo(7.25f));
            Assert.That(read.ServerBrowserTimeoutSeconds, Is.EqualTo(40f));
            Assert.That(read.MaxSearchResults, Is.EqualTo(1));
            Assert.That(read.MaxBrowserResults, Is.EqualTo(200));
            Assert.That(read.ServerPingTimeoutSeconds, Is.EqualTo(0.75f));
        }

        [Test]
        public void TheSpecRejectsBadValuesByArgumentName()
        {
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => new LobbySearchSpec(quickMatchIntervalSeconds: float.NaN)).ParamName,
                Is.EqualTo("quickMatchIntervalSeconds"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => new LobbySearchSpec(quickMatchTimeoutSeconds: float.PositiveInfinity)).ParamName,
                Is.EqualTo("quickMatchTimeoutSeconds"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => new LobbySearchSpec(joinCodeTimeoutSeconds: 0f)).ParamName,
                Is.EqualTo("joinCodeTimeoutSeconds"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => new LobbySearchSpec(serverBrowserTimeoutSeconds: -1f)).ParamName,
                Is.EqualTo("serverBrowserTimeoutSeconds"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => new LobbySearchSpec(maxSearchResults: 0)).ParamName,
                Is.EqualTo("maxSearchResults"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => new LobbySearchSpec(maxBrowserResults: LobbySearchSpec.MaxLobbySearchResults + 1)).ParamName,
                Is.EqualTo("maxBrowserResults"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => new LobbySearchSpec(serverPingTimeoutSeconds: float.NaN)).ParamName,
                Is.EqualTo("serverPingTimeoutSeconds"));
            Assert.That(new LobbySearchSpec(quickMatchIntervalSeconds: 60f, quickMatchTimeoutSeconds: 30f).QuickMatchIntervalSeconds, Is.EqualTo(60f));
        }
    }
}
