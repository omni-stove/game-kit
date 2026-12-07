using System;
using GameKit.Core;
using NUnit.Framework;

namespace Arena.Core.Tests
{
    public sealed class RobotsJsonTests
    {
        private const string _source = "robots.json";

        private const string _fullLoadout =
            "\"loadout\": { \"frame\": \"frame.nimble\", \"legs\": \"legs.spring\", \"gun\": \"gun.needle\", \"bomb\": \"bomb.lob\", \"pod\": \"pod.drifter\" }";

        [Test]
        public void EveryItemOfARobotIsRead()
        {
            var catalog = RobotsJson.Parse(
                "{ \"robots\": [ { \"id\": \"robot.a\", \"nameKey\": \"key.robot.a\", " + _fullLoadout + ", \"behaviorId\": \"skirmisher\" } ] }",
                _source,
                PartCatalog.Default);

            var robot = catalog.Find("robot.a");
            Assert.That(catalog.Robots, Has.Count.EqualTo(1));
            Assert.That(robot.NameKey, Is.EqualTo("key.robot.a"));
            Assert.That(robot.BehaviorId, Is.EqualTo(LockOnBrain.SkirmisherId));
            Assert.That(robot.Loadout.Frame, Is.EqualTo(PartCatalog.NimbleFrameId));
            Assert.That(robot.Loadout.Legs, Is.EqualTo(PartCatalog.SpringLegsId));
            Assert.That(robot.Loadout.Gun, Is.EqualTo(PartCatalog.NeedleGunId));
            Assert.That(robot.Loadout.Bomb, Is.EqualTo(PartCatalog.LobBombId));
            Assert.That(robot.Loadout.Pod, Is.EqualTo(PartCatalog.DrifterPodId));
            Assert.That(RobotStatsComposer.Compose(robot.Loadout, PartCatalog.Default).JumpCount, Is.EqualTo(3));
        }

        [Test]
        public void ARobotWithoutABehaviorIdUsesTheDefaultTree()
        {
            var catalog = RobotsJson.Parse("{ \"robots\": [ { \"id\": \"robot.a\", " + _fullLoadout + ", \"behaviorId\": \"  \" } ] }", _source, PartCatalog.Default);

            Assert.That(catalog.Find("robot.a").BehaviorId, Is.EqualTo(LockOnBrain.DefaultTreeId));
            Assert.That(RobotsJson.Parse("{}", _source, PartCatalog.Default).Find(RobotCatalog.SwiftId).BehaviorId, Is.EqualTo(LockOnBrain.SkirmisherId));
        }

        [Test]
        public void RobotsLeftOutAreTheDefaultsAndAnEmptyListIsNoRobots()
        {
            var defaults = RobotsJson.Parse("{}", _source, PartCatalog.Default);

            Assert.That(defaults.Robots, Has.Count.EqualTo(RobotCatalog.Default.Robots.Count));
            Assert.That(defaults.Robots[0].Id, Is.EqualTo(RobotCatalog.BastionId));
            Assert.That(defaults.Robots[1].Id, Is.EqualTo(RobotCatalog.SwiftId));
            Assert.That(RobotsJson.Parse("{ \"robots\": [] }", _source, PartCatalog.Default).Robots, Is.Empty);
        }

        [Test]
        public void TheBuiltInRobotsNeedTheBuiltInParts()
        {
            var e = Assert.Throws<TuningJsonException>(() => RobotsJson.Parse("{}", _source, new PartCatalog(Array.Empty<PartSpec>())));

            Assert.That(e.Item, Is.Null);
            Assert.That(e.Message, Does.Contain("robot.bastion"));
        }

        [Test]
        public void ThePartsAreRequired()
        {
            Assert.Throws<ArgumentNullException>(() => RobotsJson.Parse("{}", _source, null));
        }

        [TestCase("{ \"robots\": [ { \"id\": \"a\", \"loadout\": { \"legs\": \"legs.spring\", \"gun\": \"gun.needle\", \"bomb\": \"bomb.lob\", \"pod\": \"pod.drifter\" } } ] }",
            "robots[0].loadout.frame")]
        [TestCase("{ \"robots\": [ { \"id\": \"a\", \"loadout\": { \"frame\": \"frame.none\", \"legs\": \"legs.spring\", \"gun\": \"gun.needle\", \"bomb\": \"bomb.lob\", \"pod\": \"pod.drifter\" } } ] }",
            "robots[0].loadout.frame")]
        [TestCase("{ \"robots\": [ { \"id\": \"a\", \"loadout\": { \"frame\": \"frame.sturdy\", \"legs\": \"legs.spring\", \"gun\": \"bomb.lob\", \"bomb\": \"bomb.lob\", \"pod\": \"pod.drifter\" } } ] }",
            "robots[0].loadout.gun")]
        [TestCase("{ \"robots\": [ { \"id\": \"a\", \"loadout\": { \"frame\": \"frame.sturdy\", \"legs\": \"legs.spring\", \"gun\": \"gun.needle\", \"bomb\": \"bomb.lob\" } } ] }",
            "robots[0].loadout.pod")]
        [TestCase("{ \"robots\": [ { \"id\": \"a\", \"loadout\": { \"arm\": \"x\" } } ] }", "robots[0].loadout.arm")]
        [TestCase("{ \"robots\": [ { \"id\": \"a\", \"loadout\": {}, \"behaviorId\": 1 } ] }", "robots[0].behaviorId")]
        [TestCase("{ \"robots\": [ { \"id\": \"a\", \"loadout\": { \"frame\": 1 } } ] }", "robots[0].loadout.frame")]
        [TestCase("{ \"robots\": [ { \"id\": \"a\" } ] }", "robots[0].loadout")]
        [TestCase("{ \"robots\": [ { \"nameKey\": \"k\" } ] }", "robots[0].id")]
        [TestCase("{ \"robots\": [ { \"id\": \"\", \"loadout\": {} } ] }", "robots[0].id")]
        [TestCase("{ \"robots\": [ { \"id\": \"a\", \"name\": \"A\" } ] }", "robots[0].name")]
        [TestCase("{ \"robots\": 1 }", "robots")]
        [TestCase("{ \"parts\": [] }", "parts")]
        public void RobotsThatDoNotFitNameTheItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => RobotsJson.Parse(json, _source, PartCatalog.Default));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void ARobotIdUsedTwiceNamesTheSecond()
        {
            var json = "{ \"robots\": [ { \"id\": \"a\", " + _fullLoadout + " }, { \"id\": \"a\", " + _fullLoadout + " } ] }";

            var e = Assert.Throws<TuningJsonException>(() => RobotsJson.Parse(json, _source, PartCatalog.Default));

            Assert.That(e.Item, Is.EqualTo("robots[1].id"));
            Assert.That(e.Message, Does.Contain("id 'a' is used by more than one robot"));
        }

        [Test]
        public void TheCatalogKeepsTheOrderAndRefusesNullsAndRepeatedIds()
        {
            var bastion = RobotCatalog.Default.Find(RobotCatalog.BastionId);
            var swift = RobotCatalog.Default.Find(RobotCatalog.SwiftId);

            Assert.That(new RobotCatalog(new[] { swift, bastion }).Robots, Is.EqualTo(new[] { swift, bastion }));
            Assert.That(new RobotCatalog(Array.Empty<RobotSpec>()).Robots, Is.Empty);
            Assert.Throws<ArgumentNullException>(() => new RobotCatalog(null));
            Assert.Throws<ArgumentException>(() => new RobotCatalog(new[] { bastion, null }));
            Assert.Throws<ArgumentException>(() => new RobotCatalog(new[] { bastion, bastion }));
        }

        [Test]
        public void RobotsAreFoundById()
        {
            var catalog = RobotCatalog.Default;

            Assert.That(catalog.Contains(RobotCatalog.SwiftId), Is.True);
            Assert.That(catalog.Contains("robot.none"), Is.False);
            Assert.That(catalog.Find(RobotCatalog.SwiftId).NameKey, Is.EqualTo("arena.robot.swift"));
            Assert.Throws<ArgumentOutOfRangeException>(() => catalog.Find("robot.none"));
        }
    }
}
