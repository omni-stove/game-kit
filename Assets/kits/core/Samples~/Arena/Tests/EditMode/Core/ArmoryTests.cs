using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Samples.Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ArmoryTests
    {
        private const string _source = "parts.json";
        private const string _chipId = "3c9a8e51-2b7d-4f06-a1e4-7d5b0c2f9a61";
        private const string _cannonId = "0b7e4c2a-5d1f-4e8a-9c36-2f8a1d0e7b51";

        private const string _gunPart = "{ \"id\": \"6f1d2a10-9c3e-4b7a-8e21-0a5c7d3b9e05\", \"slots\": [\"gun\"], \"shot\": { \"kind\": \"straight\" } }";
        private const string _gunSlot = "{ \"id\": \"gun\" }";

        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly string[] _slotIds = { "frame", "legs", "gun", "bomb", "pod" };
        private static readonly string[] _fireSlotIds = { "gun", "bomb", "pod" };
        private static readonly string[] _frames = { Armory.SturdyFrameId, Armory.NimbleFrameId };
        private static readonly string[] _chipSlot = { "chip" };
        private static readonly string[] _frameSlot = { Armory.FrameSlotId };
        private static readonly string[] _gunOnly = { Armory.GunSlotId };
        private static readonly string[] _gunTwice = { Armory.GunSlotId, Armory.GunSlotId };
        private static readonly string[] _unknownFireSlot = { "arm" };
        private static readonly string[] _frameAsFireSlot = { Armory.GunSlotId, Armory.FrameSlotId };
        private static readonly string[] _nineSlots = { "s0", "s1", "s2", "s3", "s4", "s5", "s6", "s7", "s8" };

        [Test]
        public void TheDefaultTableHasTheFiveSlotsAndShootsFromThreeOfThem()
        {
            var armory = Armory.Default;

            Assert.That(Ids(armory.Slots), Is.EqualTo(_slotIds));
            Assert.That(armory.FireSlots, Is.EqualTo(_fireSlotIds));
            Assert.That(armory.FireIndexOf(Armory.BombSlotId), Is.EqualTo(1));
            Assert.That(armory.FireIndexOf(Armory.FrameSlotId), Is.EqualTo(-1));
            Assert.That(armory.FireIndexOf(null), Is.EqualTo(-1));
            Assert.That(armory.ItemsFor(Armory.FrameSlotId), Is.EqualTo(_frames));
            Assert.That(armory.ItemsFor("arm"), Is.Empty);
            Assert.That(armory.ShotOf(Armory.NeedleGunId).Kind, Is.EqualTo(ShotKind.Straight));
            Assert.That(armory.ShotOf(Armory.SturdyFrameId), Is.Null);
            Assert.That(armory.ShotOf("gun.none"), Is.Null);
            Assert.That(armory.Contains(Armory.GlideLegsId), Is.True);
            Assert.That(armory.Contains("legs.glide"), Is.False, "parts are looked up by their id, not by a name");
            Assert.That(armory.FindItem(Armory.GlideLegsId).NameKey, Is.EqualTo("arena.part.legs.glide"));
            Assert.That(armory.HasSlot(Armory.PodSlotId), Is.True);
            Assert.That(armory.Equipment.SourcePrefix, Is.EqualTo(Armory.DefaultSourcePrefix));
        }

        [Test]
        public void AnyEquippedListThatFitsIsBuildableAndEmptySlotsAreAllowed()
        {
            var armory = Armory.Default;

            Assert.That(armory.ProblemOf(Holdings.Starter.Equipped, out var index), Is.Null);
            Assert.That(index, Is.EqualTo(-1));
            Assert.That(armory.ProblemOf(Array.Empty<EquippedItem>(), out _), Is.Null);
        }

        [Test]
        public void AnEquippedListThatDoesNotFitNamesTheBadEntry()
        {
            var armory = Armory.Default;
            var gun = new EquippedItem(Armory.GunSlotId, Armory.NeedleGunId);

            Assert.That(armory.ProblemOf(new[] { gun, new EquippedItem("arm", Armory.NeedleGunId) }, out var unknownSlot), Does.Contain("'arm'"));
            Assert.That(unknownSlot, Is.EqualTo(1));
            Assert.That(armory.ProblemOf(new[] { new EquippedItem(Armory.FrameSlotId, "00000000-0000-4000-8000-000000000000") }, out _), Does.Contain("no part"));
            Assert.That(armory.ProblemOf(new[] { new EquippedItem(Armory.FrameSlotId, Armory.NeedleGunId) }, out _), Does.Contain("cannot go in the frame slot"));
            Assert.That(armory.ProblemOf(new[] { gun, gun }, out var twice), Does.Contain("filled twice"));
            Assert.That(twice, Is.EqualTo(1));
            Assert.That(armory.ProblemOf(new EquippedItem[] { null }, out _), Is.Not.Null);
            Assert.Throws<ArgumentNullException>(() => armory.ProblemOf(null, out _));
        }

        [Test]
        public void ASlotAddedToTheTableTakesPartsWithModifiersForAnyStat()
        {
            var chip = new TestArmory.Part(
                new ItemSpec(_chipId, "arena.part.chip"),
                new EquipmentItemSpec(_chipId, _chipSlot, new[] { new EquipmentModifierSpec(ArenaStats.JumpCount, StatModifierKind.Flat, 2f) }));
            var armory = TestArmory.WithExtra(new[] { new EquipmentSlotSpec("chip") }, new[] { chip });

            var build = new RobotBuild(armory, ArenaStats.DefaultBaseStats, new[] { new EquippedItem("chip", _chipId) });

            Assert.That(armory.HasSlot("chip"), Is.True);
            Assert.That(armory.FireIndexOf("chip"), Is.EqualTo(-1));
            Assert.That(build.Value(ArenaStats.JumpCount), Is.EqualTo(ArenaStats.DefaultJumpCount + 2f));
            Assert.That(build.CreateSheet().Value(ArenaStats.JumpCount), Is.EqualTo(ArenaStats.DefaultJumpCount + 2f));
        }

        [Test]
        public void ATableThatCannotBeBuiltFromIsRefused()
        {
            var equipment = Armory.Default.Equipment;
            var items = new List<ItemSpec>(Armory.Default.Items.Items);
            var noCannonSlot = new ItemSpec(_cannonId, parts: new IItemPart[] { new ShotPatternPart(new ShotPatternSpec(ShotKind.Straight)) });
            var withLooseItem = new List<ItemSpec>(items) { new ItemSpec(_chipId) };
            var shotOffFireSlots = new List<EquipmentItemSpec>(equipment.Items) { new EquipmentItemSpec(_cannonId, _frameSlot) };

            Assert.Throws<ArgumentNullException>(() => new Armory(null, equipment, Armory.DefaultFireSlots));
            Assert.Throws<ArgumentNullException>(() => new Armory(items, null, Armory.DefaultFireSlots));
            Assert.Throws<ArgumentNullException>(() => new Armory(items, equipment, null));
            Assert.That(Refused(withLooseItem, equipment, Armory.DefaultFireSlots).ParamName, Is.EqualTo("items"), "an item no slot takes");
            Assert.That(Refused(items, new EquipmentSpec(Armory.DefaultSourcePrefix, equipment.Slots, new List<EquipmentItemSpec>(equipment.Items) { new EquipmentItemSpec(_chipId, _gunOnly) }), Armory.DefaultFireSlots).ParamName,
                Is.EqualTo("equipment"), "a slot entry for an item that is not listed");
            Assert.That(Refused(items, equipment, Array.Empty<string>()).ParamName, Is.EqualTo("fireSlots"));
            Assert.That(Refused(items, equipment, _gunTwice).ParamName, Is.EqualTo("fireSlots"));
            Assert.That(Refused(items, equipment, _unknownFireSlot).ParamName, Is.EqualTo("fireSlots"));
            Assert.That(Refused(items, equipment, _frameAsFireSlot).Message, Does.Contain("has no shot"), "the frames would sit in a firing slot without a shot");
            Assert.That(Refused(items, equipment, _gunOnly).Message, Does.Contain("fits no firing slot"), "the bomb and the pod would shoot without a button");
            Assert.That(
                Refused(new List<ItemSpec>(items) { noCannonSlot }, new EquipmentSpec(Armory.DefaultSourcePrefix, equipment.Slots, shotOffFireSlots), Armory.DefaultFireSlots).Message,
                Does.Contain("fits no firing slot"));
            Assert.That(Refused(items, equipment, _nineSlots).Message, Does.Contain("at most " + InputFrame.MaxFireSlots));
        }

        [Test]
        public void TheTableIsReadFromItsJson()
        {
            var armory = ArmoryJson.Parse(
                "{ \"sourcePrefix\": \"gear:\", \"slots\": [ " + _gunSlot + ", { \"id\": \"chip\", \"nameKey\": \"arena.slot.chip\" } ], \"fireSlots\": [\"gun\"], \"items\": [ "
                + _gunPart + ", "
                + "{ \"id\": \"" + _chipId + "\", \"nameKey\": \"arena.part.chip\", \"iconId\": \"part.chip\", \"slots\": [\"chip\"], "
                + "\"modifiers\": [ { \"statId\": \"maxHealth\", \"kind\": \"Flat\", \"value\": 50 } ] } ] }",
                _source);

            Assert.That(armory.Equipment.SourcePrefix, Is.EqualTo("gear:"));
            Assert.That(armory.Slots, Has.Count.EqualTo(2));
            Assert.That(armory.Equipment.FindSlot("chip").NameKey, Is.EqualTo("arena.slot.chip"));
            Assert.That(armory.FireSlots, Is.EqualTo(_gunOnly));
            Assert.That(armory.FindItem(_chipId).IconId, Is.EqualTo("part.chip"));
            Assert.That(armory.Equipment.FindItem(_chipId).Modifiers[0].StatId, Is.EqualTo(ArenaStats.MaxHealth));
            Assert.That(armory.Equipment.FindItem(_chipId).Modifiers[0].Value, Is.EqualTo(50f));
            Assert.That(armory.ShotOf(Armory.NeedleGunId).Speed, Is.EqualTo(ShotPatternSpec.DefaultSpeed));
        }

        [Test]
        public void AnEmptyFileIsTheDefaultTableAndFireSlotsLeftOutAreTheDefaults()
        {
            Assert.That(ArmoryJson.Parse("{}", _source), Is.SameAs(Armory.Default));

            var armory = ArmoryJson.Parse(
                "{ \"slots\": [ " + _gunSlot + ", { \"id\": \"bomb\" }, { \"id\": \"pod\" } ], \"items\": [ " + _gunPart + " ] }", _source);

            Assert.That(armory.FireSlots, Is.EqualTo(_fireSlotIds));
            Assert.That(armory.Equipment.SourcePrefix, Is.EqualTo(Armory.DefaultSourcePrefix));
        }

        [TestCase("{ \"items\": [ " + _gunPart + " ] }", "slots")]
        [TestCase("{ \"slots\": [ " + _gunSlot + " ], \"fireSlots\": [\"gun\"] }", "items")]
        [TestCase("{ \"slots\": [ " + _gunSlot + ", " + _gunSlot + " ], \"fireSlots\": [\"gun\"], \"items\": [ " + _gunPart + " ] }", "slots[1].id")]
        [TestCase("{ \"slots\": [ " + _gunSlot + " ], \"fireSlots\": [\"gun\"], \"items\": [ { \"id\": \"6f1d2a10-9c3e-4b7a-8e21-0a5c7d3b9e05\", \"slots\": [\"arm\"] } ] }", "items[0].slots")]
        [TestCase("{ \"slots\": [ " + _gunSlot + " ], \"fireSlots\": [\"gun\"], \"items\": [ { \"id\": \"6f1d2a10-9c3e-4b7a-8e21-0a5c7d3b9e05\" } ] }", "items[0].slots")]
        [TestCase("{ \"slots\": [ " + _gunSlot + " ], \"fireSlots\": [\"gun\"], \"items\": [ { \"id\": \"gun.needle\", \"slots\": [\"gun\"] } ] }", "items[0].id")]
        [TestCase("{ \"slots\": [ " + _gunSlot + " ], \"fireSlots\": [\"gun\"], \"items\": [ " + _gunPart + ", " + _gunPart + " ] }", "items[1].id")]
        [TestCase("{ \"slots\": [ " + _gunSlot + " ], \"fireSlots\": [\"gun\"], \"items\": [ { \"id\": \"6f1d2a10-9c3e-4b7a-8e21-0a5c7d3b9e05\", \"slots\": [\"gun\"], "
            + "\"modifiers\": [ { \"statId\": \"maxHealth\", \"kind\": \"Plus\", \"value\": 1 } ] } ] }", "items[0].modifiers[0].kind")]
        [TestCase("{ \"slots\": [ " + _gunSlot + " ], \"fireSlots\": [\"gun\"], \"items\": [ { \"id\": \"6f1d2a10-9c3e-4b7a-8e21-0a5c7d3b9e05\", \"slots\": [\"gun\"], "
            + "\"modifiers\": [ { \"statId\": \"maxHealth\", \"kind\": \"Flat\" } ] } ] }", "items[0].modifiers[0].value")]
        [TestCase("{ \"slots\": [ " + _gunSlot + " ], \"fireSlots\": [\"arm\"], \"items\": [ " + _gunPart + " ] }", "fireSlots")]
        [TestCase("{ \"slots\": [ " + _gunSlot + " ], \"fireSlots\": [\"gun\"], \"items\": [ " + _gunPart + " ], \"parts\": [] }", "parts")]
        public void ATableThatDoesNotFitNamesTheItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => ArmoryJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        private static ArgumentException Refused(IEnumerable<ItemSpec> items, EquipmentSpec equipment, IReadOnlyList<string> fireSlots)
        {
            return Assert.Throws<ArgumentException>(() => new Armory(items, equipment, fireSlots));
        }

        private static List<string> Ids(IReadOnlyList<EquipmentSlotSpec> slots)
        {
            var ids = new List<string>();
            foreach (var slot in slots)
            {
                ids.Add(slot.Id);
            }

            return ids;
        }
    }
}
