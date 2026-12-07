using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ReplayJsonTests
    {
        private static readonly string[] _expectedItemNames = { "freeSpeed", "maxReplays", "killCamSpeed" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = ReplayJson.Parse("{\"freeSpeed\": 12.5, \"maxReplays\": 2, \"killCamSpeed\": 0.5}", "replay.json");

            Assert.That(spec.FreeSpeed, Is.EqualTo(12.5f));
            Assert.That(spec.MaxReplays, Is.EqualTo(2));
            Assert.That(spec.KillCamSpeed, Is.EqualTo(0.5f));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var empty = ReplayJson.Parse("{}", "replay.json");

            Assert.That(empty.FreeSpeed, Is.EqualTo(6f));
            Assert.That(empty.MaxReplays, Is.EqualTo(20));
            Assert.That(empty.KillCamSpeed, Is.EqualTo(1f));
            Assert.That(ReplaySpec.Default.FreeSpeed, Is.EqualTo(ReplaySpec.DefaultFreeSpeed));
            Assert.That(ReplaySpec.Default.MaxReplays, Is.EqualTo(ReplaySpec.DefaultMaxReplays));
            Assert.That(ReplaySpec.Default.KillCamSpeed, Is.EqualTo(ReplaySpec.DefaultKillCamSpeed));
        }

        [Test]
        public void AKillCamThatDoesNotMoveNamesItsItem()
        {
            var zero = Assert.Throws<TuningJsonException>(() => ReplayJson.Parse("{\"killCamSpeed\": 0}", "replay.json"));
            var negative = Assert.Throws<TuningJsonException>(() => ReplayJson.Parse("{\"killCamSpeed\": -1}", "replay.json"));

            Assert.That(zero.Item, Is.EqualTo("killCamSpeed"));
            Assert.That(zero.Message, Does.StartWith("replay JSON 'replay.json' item 'killCamSpeed' is invalid: "));
            Assert.That(negative.Item, Is.EqualTo("killCamSpeed"));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ReplaySpec(killCamSpeed: 0f));
        }

        [Test]
        public void OneReplayIsTheFewestToKeepAndZeroNamesItsItem()
        {
            var one = ReplayJson.Parse("{\"maxReplays\": 1}", "replay.json");
            var zero = Assert.Throws<TuningJsonException>(() => ReplayJson.Parse("{\"maxReplays\": 0}", "replay.json"));
            var fraction = Assert.Throws<TuningJsonException>(() => ReplayJson.Parse("{\"maxReplays\": 2.5}", "replay.json"));

            Assert.That(one.MaxReplays, Is.EqualTo(1));
            Assert.That(zero.Item, Is.EqualTo("maxReplays"));
            Assert.That(zero.Message, Does.StartWith("replay JSON 'replay.json' item 'maxReplays' is invalid: "));
            Assert.That(zero.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(fraction.Item, Is.EqualTo("maxReplays"));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ReplaySpec(maxReplays: 0));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(ReplayJson.ItemNames, Is.EqualTo(_expectedItemNames));
        }

        [Test]
        public void ZeroStopsTheCameraButANegativeSpeedNamesItsItem()
        {
            var still = ReplayJson.Parse("{\"freeSpeed\": 0}", "replay.json");
            var negative = Assert.Throws<TuningJsonException>(() => ReplayJson.Parse("{\"freeSpeed\": -1}", "replay.json"));

            Assert.That(still.FreeSpeed, Is.EqualTo(0f));
            Assert.That(negative.SourceName, Is.EqualTo("replay.json"));
            Assert.That(negative.Item, Is.EqualTo("freeSpeed"));
            Assert.That(negative.Message, Does.StartWith("replay JSON 'replay.json' item 'freeSpeed' is invalid: "));
            Assert.That(negative.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void AnUnknownItemAWrongTypeOrBrokenJsonIsRejected()
        {
            var unknown = Assert.Throws<TuningJsonException>(() => ReplayJson.Parse("{\"speed\": 2}", "replay.json"));
            var wrongType = Assert.Throws<TuningJsonException>(() => ReplayJson.Parse("{\"freeSpeed\": \"fast\"}", "replay.json"));
            var broken = Assert.Throws<TuningJsonException>(() => ReplayJson.Parse("{\"freeSpeed\": ", "replay.json"));

            Assert.That(unknown.Item, Is.EqualTo("speed"));
            Assert.That(unknown.Message, Does.Contain("freeSpeed"), "lists the known items");
            Assert.That(wrongType.Item, Is.EqualTo("freeSpeed"));
            Assert.That(broken.Item, Is.Null);
            Assert.Throws<ArgumentNullException>(() => ReplayJson.Parse(null, "replay.json"));
        }
    }
}
