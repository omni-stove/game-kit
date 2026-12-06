using System.Collections.Generic;
using Arena.Core;
using Arena.Runtime;
using GameKit.Runtime;
using NUnit.Framework;

namespace Arena.Tests
{
    public sealed class ArenaSignalsTests
    {
        [SetUp]
        public void SetUp()
        {
            ArenaSignals.ResetAll();
        }

        [TearDown]
        public void TearDown()
        {
            ArenaSignals.ResetAll();
        }

        [Test]
        public void TheLocalRobotIsACoreSignalThatStartsEmpty()
        {
            Assert.That(ArenaSignals.LocalRobot, Is.InstanceOf<GameSignal<RobotStats>>());
            Assert.That(ArenaSignals.LocalRobot.HasValue, Is.False);
            Assert.That(ArenaSignals.Loadout, Is.InstanceOf<GameSignal<LoadoutEditor>>());
            Assert.That(ArenaSignals.Loadout.HasValue, Is.False);
        }

        [Test]
        public void ResetAllEmptiesTheSignalsAndDropsTheSubscribers()
        {
            var created = ArenaSignals.Create<string>("ArenaTest");
            var heard = new List<RobotStats>();
            ArenaSignals.LocalRobot.Changed += heard.Add;
            var stats = RobotStatsComposer.Compose(RobotCatalog.Default.Find(RobotCatalog.BastionId).Loadout, PartCatalog.Default);
            ArenaSignals.LocalRobot.Publish(stats);
            ArenaSignals.Loadout.Publish(new LoadoutEditor(OwnedParts.Starter, PartCatalog.Default));
            created.Publish("value");

            ArenaSignals.ResetAll();
            ArenaSignals.LocalRobot.Publish(stats);

            Assert.That(heard, Has.Count.EqualTo(1));
            Assert.That(created.HasValue, Is.False);
            Assert.That(ArenaSignals.Loadout.HasValue, Is.False);
        }
    }
}
