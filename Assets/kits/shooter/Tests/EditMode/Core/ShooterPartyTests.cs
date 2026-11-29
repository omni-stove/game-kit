using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shooter.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ShooterPartyTests
    {
        [Test]
        public void TheKitDefaultKeepsTheExistingPartyValues()
        {
            Assert.That(ShooterParty.Default.MaxMembers, Is.EqualTo(4));
            Assert.That(ShooterParty.Default.PollIntervalSeconds, Is.EqualTo(1f));
            Assert.That(ShooterParty.Default.BucketPrefix, Is.EqualTo("shooter-party:"));
            Assert.That(ShooterParty.Default.BucketPrefix, Is.EqualTo(ShooterParty.BucketPrefix));
            Assert.That(PartyLobby.BucketId(ShooterParty.Default, "0.3.0"), Is.EqualTo("shooter-party:0.3.0"));
            Assert.That(
                PartyLobby.BucketId(ShooterParty.Default, "0.3.0"),
                Is.Not.EqualTo(ServerLobby.BucketId(ShooterServerLobby.Default, "0.3.0")),
                "parties and servers do not share a bucket");
        }

        [Test]
        public void LeftOutItemsUseTheKitValuesNotTheCoreOnes()
        {
            var empty = ShooterParty.Parse("{}", "party.json");
            var bigger = ShooterParty.Parse("{\"maxMembers\": 6}", "party.json");

            Assert.That(empty.BucketPrefix, Is.EqualTo("shooter-party:"));
            Assert.That(bigger.MaxMembers, Is.EqualTo(6));
            Assert.That(bigger.BucketPrefix, Is.EqualTo("shooter-party:"));
            Assert.That(ShooterParty.Default.BucketPrefix, Is.Not.EqualTo(PartySpec.DefaultBucketPrefix));
        }
    }
}
