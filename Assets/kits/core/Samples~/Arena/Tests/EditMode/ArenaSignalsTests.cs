using System.Collections.Generic;
using GameKit.Samples.Arena.Core;
using GameKit.Samples.Arena.Runtime;
using GameKit.Runtime;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Tests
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
            Assert.That(ArenaSignals.LocalRobot, Is.InstanceOf<GameSignal<RobotBuild>>());
            Assert.That(ArenaSignals.LocalRobot.HasValue, Is.False);
            Assert.That(ArenaSignals.Loadout, Is.InstanceOf<GameSignal<Career>>());
            Assert.That(ArenaSignals.Loadout.HasValue, Is.False);
        }

        [Test]
        public void ResetAllEmptiesTheSignalsAndDropsTheSubscribers()
        {
            var created = ArenaSignals.Create<string>("ArenaTest");
            var heard = new List<RobotBuild>();
            ArenaSignals.LocalRobot.Changed += heard.Add;
            var build = Content.Default.BuildOf(RobotCatalog.BastionId);
            ArenaSignals.LocalRobot.Publish(build);
            ArenaSignals.Loadout.Publish(new Career(Content.Default, ArenaTournament.Default, Holdings.Starter));
            created.Publish("value");

            ArenaSignals.ResetAll();
            ArenaSignals.LocalRobot.Publish(build);

            Assert.That(heard, Has.Count.EqualTo(1));
            Assert.That(created.HasValue, Is.False);
            Assert.That(ArenaSignals.Loadout.HasValue, Is.False);
        }
    }
}
