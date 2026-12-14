using System;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shooter.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class NetClientJsonTests
    {
        private static readonly string[] _expectedItemNames = { "chatCapacity", "netStatsIntervalSeconds", "predictedEndDistance" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = NetClientJson.Parse(
                "{\"chatCapacity\": 7, \"netStatsIntervalSeconds\": 0.25, \"predictedEndDistance\": 3}", "net-client.json");

            Assert.That(spec.ChatCapacity, Is.EqualTo(7));
            Assert.That(spec.NetStatsIntervalSeconds, Is.EqualTo(0.25f));
            Assert.That(spec.PredictedEndDistance, Is.EqualTo(3f));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var empty = NetClientJson.Parse("{}", "net-client.json");

            Assert.That(empty.ChatCapacity, Is.EqualTo(50));
            Assert.That(empty.NetStatsIntervalSeconds, Is.EqualTo(1f));
            Assert.That(NetClientSpec.Default.ChatCapacity, Is.EqualTo(NetClientSpec.DefaultChatCapacity));
            Assert.That(NetClientSpec.Default.NetStatsIntervalSeconds, Is.EqualTo(NetClientSpec.DefaultNetStatsIntervalSeconds));
            Assert.That(empty.PredictedEndDistance, Is.EqualTo(5f));
            Assert.That(NetClientSpec.Default.PredictedEndDistance, Is.EqualTo(NetClientSpec.DefaultPredictedEndDistance));
        }

        [Test]
        public void AnEmptyChatOrAStoppedIntervalNamesItsItem()
        {
            var noLines = Assert.Throws<TuningJsonException>(() => NetClientJson.Parse("{\"chatCapacity\": 0}", "net-client.json"));
            var stopped = Assert.Throws<TuningJsonException>(() => NetClientJson.Parse("{\"netStatsIntervalSeconds\": 0}", "net-client.json"));

            Assert.That(noLines.Item, Is.EqualTo("chatCapacity"));
            Assert.That(noLines.Message, Does.StartWith("net client JSON 'net-client.json' item 'chatCapacity' is invalid: "));
            Assert.That(stopped.Item, Is.EqualTo("netStatsIntervalSeconds"));
            var noReach = Assert.Throws<TuningJsonException>(() => NetClientJson.Parse("{\"predictedEndDistance\": 0}", "net-client.json"));
            Assert.That(noReach.Item, Is.EqualTo("predictedEndDistance"));
            Assert.Throws<ArgumentOutOfRangeException>(() => new NetClientSpec(chatCapacity: 0));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(NetClientJson.ItemNames, Is.EqualTo(_expectedItemNames));
        }

        [Test]
        public void AnUnknownItemOrBrokenJsonIsRejected()
        {
            var unknown = Assert.Throws<TuningJsonException>(() => NetClientJson.Parse("{\"chatLines\": 2}", "net-client.json"));
            var broken = Assert.Throws<TuningJsonException>(() => NetClientJson.Parse("{\"chatCapacity\": ", "net-client.json"));

            Assert.That(unknown.Item, Is.EqualTo("chatLines"));
            Assert.That(broken.Item, Is.Null);
        }
    }
}
