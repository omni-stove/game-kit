using System;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests
{
    public sealed class RobotsJsonTests
    {
        private const string _source = "robots.json";

        private const string _nimble = "6f1d2a10-9c3e-4b7a-8e21-0a5c7d3b9e02";
        private const string _spring = "6f1d2a10-9c3e-4b7a-8e21-0a5c7d3b9e03";
        private const string _needle = "6f1d2a10-9c3e-4b7a-8e21-0a5c7d3b9e05";
        private const string _lob = "6f1d2a10-9c3e-4b7a-8e21-0a5c7d3b9e06";
        private const string _unknown = "00000000-0000-4000-8000-000000000000";

        private const string _fullEquipped =
            "\"equipped\": [ { \"slotId\": \"frame\", \"itemId\": \"" + _nimble + "\" }, { \"slotId\": \"legs\", \"itemId\": \"" + _spring + "\" }, "
            + "{ \"slotId\": \"gun\", \"itemId\": \"" + _needle + "\" }, { \"slotId\": \"bomb\", \"itemId\": \"" + _lob + "\" } ]";

        [Test]
        public void EveryItemOfARobotIsRead()
        {
            var catalog = RobotsJson.Parse(
                "{ \"robots\": [ { \"id\": \"robot.a\", \"nameKey\": \"key.robot.a\", " + _fullEquipped + ", \"behaviorId\": \"skirmisher\" } ] }",
                _source,
                Armory.Default);

            var robot = catalog.Find("robot.a");
            Assert.That(catalog.Robots, Has.Count.EqualTo(1));
            Assert.That(robot.NameKey, Is.EqualTo("key.robot.a"));
            Assert.That(robot.BehaviorId, Is.EqualTo(LockOnBrain.SkirmisherId));
            Assert.That(robot.Equipped, Has.Count.EqualTo(4));
            Assert.That(robot.Equipped[0].SlotId, Is.EqualTo(Armory.FrameSlotId));
            Assert.That(robot.Equipped[0].ItemId, Is.EqualTo(Armory.NimbleFrameId));
            Assert.That(robot.Equipped[3].ItemId, Is.EqualTo(Armory.LobBombId));

            var build = new RobotBuild(Armory.Default, ArenaStats.DefaultBaseStats, robot.Equipped);
            Assert.That(build.Value(ArenaStats.JumpCount), Is.EqualTo(3f), "2 and the spring legs' 1");
            Assert.That(build.ItemIn(Armory.PodSlotId), Is.Null, "a slot left out is empty");
            Assert.That(build.ShotIn(Armory.PodSlotId), Is.Null);
        }

        [Test]
        public void ARobotWithoutABehaviorIdUsesTheDefaultTree()
        {
            var catalog = RobotsJson.Parse("{ \"robots\": [ { \"id\": \"robot.a\", " + _fullEquipped + ", \"behaviorId\": \"  \" } ] }", _source, Armory.Default);

            Assert.That(catalog.Find("robot.a").BehaviorId, Is.EqualTo(LockOnBrain.DefaultTreeId));
            Assert.That(RobotsJson.Parse("{}", _source, Armory.Default).Find(RobotCatalog.SwiftId).BehaviorId, Is.EqualTo(LockOnBrain.SkirmisherId));
        }

        [Test]
        public void ARobotMayLeaveEverySlotEmpty()
        {
            var catalog = RobotsJson.Parse("{ \"robots\": [ { \"id\": \"robot.a\", \"equipped\": [] } ] }", _source, Armory.Default);

            Assert.That(catalog.Find("robot.a").Equipped, Is.Empty);
        }

        [Test]
        public void RobotsLeftOutAreTheDefaultsAndAnEmptyListIsNoRobots()
        {
            var defaults = RobotsJson.Parse("{}", _source, Armory.Default);

            Assert.That(defaults.Robots, Has.Count.EqualTo(RobotCatalog.Default.Robots.Count));
            Assert.That(defaults.Robots[0].Id, Is.EqualTo(RobotCatalog.BastionId));
            Assert.That(defaults.Robots[1].Id, Is.EqualTo(RobotCatalog.SwiftId));
            Assert.That(RobotsJson.Parse("{ \"robots\": [] }", _source, Armory.Default).Robots, Is.Empty);
        }

        [Test]
        public void TheBuiltInRobotsNeedTheBuiltInParts()
        {
            var noParts = new Armory(
                Array.Empty<ItemSpec>(), new EquipmentSpec(Armory.DefaultSourcePrefix, Armory.Default.Slots, Array.Empty<EquipmentItemSpec>()), Armory.DefaultFireSlots);

            var e = Assert.Throws<TuningJsonException>(() => RobotsJson.Parse("{}", _source, noParts));

            Assert.That(e.Item, Is.Null);
            Assert.That(e.Message, Does.Contain("robot.bastion"));
        }

        [Test]
        public void ThePartsAreRequired()
        {
            Assert.Throws<ArgumentNullException>(() => RobotsJson.Parse("{}", _source, null));
        }

        [TestCase("{ \"robots\": [ { \"id\": \"a\", \"equipped\": [ { \"slotId\": \"frame\", \"itemId\": \"" + _unknown + "\" } ] } ] }", "robots[0].equipped[0]")]
        [TestCase("{ \"robots\": [ { \"id\": \"a\", \"equipped\": [ { \"slotId\": \"gun\", \"itemId\": \"" + _needle + "\" }, { \"slotId\": \"gun\", \"itemId\": \"" + _lob + "\" } ] } ] }",
            "robots[0].equipped[1]")]
        [TestCase("{ \"robots\": [ { \"id\": \"a\", \"equipped\": [ { \"slotId\": \"frame\", \"itemId\": \"" + _needle + "\" } ] } ] }", "robots[0].equipped[0]")]
        [TestCase("{ \"robots\": [ { \"id\": \"a\", \"equipped\": [ { \"slotId\": \"arm\", \"itemId\": \"" + _needle + "\" } ] } ] }", "robots[0].equipped[0]")]
        [TestCase("{ \"robots\": [ { \"id\": \"a\", \"equipped\": [ { \"itemId\": \"" + _needle + "\" } ] } ] }", "robots[0].equipped[0].slotId")]
        [TestCase("{ \"robots\": [ { \"id\": \"a\", \"equipped\": [ { \"slotId\": \"gun\", \"itemId\": 1 } ] } ] }", "robots[0].equipped[0].itemId")]
        [TestCase("{ \"robots\": [ { \"id\": \"a\", \"equipped\": [ { \"slotId\": \"gun\", \"itemId\": \"" + _needle + "\", \"count\": 1 } ] } ] }", "robots[0].equipped[0].count")]
        [TestCase("{ \"robots\": [ { \"id\": \"a\", \"equipped\": {} } ] }", "robots[0].equipped")]
        [TestCase("{ \"robots\": [ { \"id\": \"a\", \"equipped\": [], \"behaviorId\": 1 } ] }", "robots[0].behaviorId")]
        [TestCase("{ \"robots\": [ { \"id\": \"a\" } ] }", "robots[0].equipped")]
        [TestCase("{ \"robots\": [ { \"id\": \"a\", \"loadout\": {} } ] }", "robots[0].loadout")]
        [TestCase("{ \"robots\": [ { \"nameKey\": \"k\" } ] }", "robots[0].id")]
        [TestCase("{ \"robots\": [ { \"id\": \"\", \"equipped\": [] } ] }", "robots[0].id")]
        [TestCase("{ \"robots\": [ { \"id\": \"a\", \"name\": \"A\" } ] }", "robots[0].name")]
        [TestCase("{ \"robots\": 1 }", "robots")]
        [TestCase("{ \"parts\": [] }", "parts")]
        public void RobotsThatDoNotFitNameTheItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => RobotsJson.Parse(json, _source, Armory.Default));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void ARobotIdUsedTwiceNamesTheSecond()
        {
            var json = "{ \"robots\": [ { \"id\": \"a\", " + _fullEquipped + " }, { \"id\": \"a\", " + _fullEquipped + " } ] }";

            var e = Assert.Throws<TuningJsonException>(() => RobotsJson.Parse(json, _source, Armory.Default));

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
