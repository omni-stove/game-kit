using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea RunsArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(RunSpec),
                typeof(RunJson),
                typeof(RunMapSpec),
                typeof(RunRoomKind),
                typeof(RunMap),
                typeof(RunRoom),
                typeof(RunRewardSpec),
                typeof(RunRewardCandidate),
                typeof(RunRewardPick),
                typeof(RunUnlock),
                typeof(RunUnlockSet),
                typeof(RunState),
                typeof(RunRefusal),
                typeof(RunSave),
                typeof(RunMetaProgress),
                typeof(RunUnlockRefusal),
                typeof(RunMetaSave),
            },
            new[]
            {
                typeof(RunSpec),
                typeof(RunJson),
                typeof(RunMapSpec),
                typeof(RunRoomKind),
                typeof(RunMap),
                typeof(RunRoom),
                typeof(RunRewardSpec),
                typeof(RunRewardCandidate),
                typeof(RunRewardPick),
                typeof(RunUnlock),
                typeof(RunUnlockSet),
                typeof(RunState),
                typeof(RunSave),
                typeof(RunMetaProgress),
                typeof(RunMetaSave),
            });

        [Test]
        public void RunSpecKeepsTheKitDefaults()
        {
            Assert.That(RunMapSpec.DefaultLayerCount, Is.EqualTo(8));
            Assert.That(RunMapSpec.DefaultMinRooms, Is.EqualTo(2));
            Assert.That(RunMapSpec.DefaultMaxRooms, Is.EqualTo(4));
            Assert.That(RunMapSpec.DefaultMaxLinks, Is.EqualTo(2));
            Assert.That(RunMapSpec.DefaultStartKind, Is.EqualTo("start"));
            Assert.That(RunMapSpec.DefaultEndKind, Is.EqualTo("end"));
            Assert.That(RunMapSpec.DefaultRoomKind, Is.EqualTo("room"));
            Assert.That(RunRoomKind.DefaultWeight, Is.EqualTo(1.0));
            Assert.That(RunRewardSpec.DefaultOfferCount, Is.EqualTo(3));
            Assert.That(RunRewardCandidate.DefaultWeight, Is.EqualTo(1.0));
            Assert.That(RunRewardCandidate.DefaultMaxCount, Is.EqualTo(1));
            Assert.That(RunUnlock.DefaultCost, Is.Zero);
            Assert.That(RunJson.ResourcePath, Is.EqualTo("Tuning/run"));
            Assert.That(RunSave.Version, Is.EqualTo(1));
            Assert.That(RunMetaSave.Version, Is.EqualTo(1));
        }
    }
}
