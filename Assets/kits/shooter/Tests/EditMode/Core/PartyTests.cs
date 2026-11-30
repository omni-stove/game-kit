using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shooter.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class PartyTests
    {
        [Test]
        public void TheKitDefaultKeepsTheExistingPartyValues()
        {
            Assert.That(Party.Default.MaxMembers, Is.EqualTo(4));
            Assert.That(Party.Default.PollIntervalSeconds, Is.EqualTo(1f));
            Assert.That(Party.Default.BucketPrefix, Is.EqualTo("shooter-party:"));
            Assert.That(Party.Default.BucketPrefix, Is.EqualTo(Party.BucketPrefix));
            Assert.That(PartyLobby.BucketId(Party.Default, "0.3.0"), Is.EqualTo("shooter-party:0.3.0"));
            Assert.That(
                PartyLobby.BucketId(Party.Default, "0.3.0"),
                Is.Not.EqualTo(ServerLobby.BucketId(ShooterServerLobby.Default, "0.3.0")),
                "parties and servers do not share a bucket");
        }

        [Test]
        public void LeftOutItemsUseTheKitValuesNotTheCoreOnes()
        {
            var empty = Party.Parse("{}", "party.json");
            var bigger = Party.Parse("{\"maxMembers\": 6}", "party.json");

            Assert.That(empty.BucketPrefix, Is.EqualTo("shooter-party:"));
            Assert.That(bigger.MaxMembers, Is.EqualTo(6));
            Assert.That(bigger.BucketPrefix, Is.EqualTo("shooter-party:"));
            Assert.That(Party.Default.BucketPrefix, Is.Not.EqualTo(PartySpec.DefaultBucketPrefix));
        }
    }
}
