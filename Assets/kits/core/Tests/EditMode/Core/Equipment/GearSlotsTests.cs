using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class GearSlotsTests
    {
        internal const string SwordId = "6a1b2c3d-4e5f-4a6b-8c7d-9e0f1a2b3c4d";
        internal const string AxeId = "7b2c3d4e-5f6a-4b7c-9d8e-0f1a2b3c4d5e";
        internal const string RobeId = "8c3d4e5f-6a7b-4c8d-8e9f-1a2b3c4d5e6f";
        internal const string RingId = "9d4e5f6a-7b8c-4d9e-9f0a-2b3c4d5e6f70";
        internal const string UnlistedId = "0e5f6a7b-8c9d-4e0f-8a1b-3c4d5e6f7081";

        private static readonly string[] _weaponKinds = { "sword", "axe" };
        private static readonly string[] _armorKinds = { "armor" };
        private static readonly string[] _accessoryKinds = { "ring" };
        private static readonly EquippedItem[] _nullEntry = { null };

        [Test]
        public void EquippingChangesTheStatsAndUnequippingRestoresThem()
        {
            var gear = Make();

            Assert.That(gear.TryEquip(SwordId, "weapon", out var replaced), Is.EqualTo(GearResult.Done));
            Assert.That(replaced, Is.Null);
            Assert.That(gear.ItemIn("weapon"), Is.EqualTo(SwordId));
            Assert.That(gear.Stats.Value("attack"), Is.EqualTo(15f));
            Assert.That(gear.Stats.HasSource("gear:weapon"), Is.True);

            Assert.That(gear.TryUnequip("weapon", out var removed), Is.EqualTo(GearResult.Done));
            Assert.That(removed, Is.EqualTo(SwordId));
            Assert.That(gear.IsEmpty("weapon"), Is.True);
            Assert.That(gear.Stats.Value("attack"), Is.EqualTo(5f));
            Assert.That(gear.Stats.Modifiers, Is.Empty);
        }

        [Test]
        public void EveryModifierOfTheItemIsAppliedAndRemoved()
        {
            var gear = Make();

            gear.TryEquip(RobeId, "body", out _);

            // 防御 2 + 6 = 8、速さ 10 × (1 - 0.2) = 8
            Assert.That(gear.Stats.Value("defense"), Is.EqualTo(8f));
            Assert.That(gear.Stats.Value("speed"), Is.EqualTo(8f).Within(1e-5f));

            gear.TryUnequip("body", out _);

            Assert.That(gear.Stats.Value("defense"), Is.EqualTo(2f));
            Assert.That(gear.Stats.Value("speed"), Is.EqualTo(10f));
        }

        [Test]
        public void EquippingIntoAFilledSlotSwapsTheModifiersAndReturnsTheOldItem()
        {
            var gear = Make();
            gear.TryEquip(SwordId, "weapon", out _);

            Assert.That(gear.TryEquip(AxeId, "weapon", out var replaced), Is.EqualTo(GearResult.Done));

            Assert.That(replaced, Is.EqualTo(SwordId));
            Assert.That(gear.ItemIn("weapon"), Is.EqualTo(AxeId));
            Assert.That(gear.Stats.Value("attack"), Is.EqualTo(7.5f));
        }

        [Test]
        public void AnItemOfAKindTheSlotDoesNotTakeIsRefused()
        {
            var gear = Make();
            var changed = 0;
            gear.Changed += () => changed++;

            Assert.That(gear.CanEquip(RobeId, "weapon"), Is.EqualTo(GearResult.WrongKind));
            Assert.That(gear.TryEquip(RobeId, "weapon", out var replaced), Is.EqualTo(GearResult.WrongKind));
            Assert.That(replaced, Is.Null);
            Assert.That(gear.IsEmpty("weapon"), Is.True);
            Assert.That(gear.Stats.Modifiers, Is.Empty);
            Assert.That(changed, Is.EqualTo(0));
        }

        [Test]
        public void UnknownSlotsAndItemsAreRefusedWithTheirReason()
        {
            var gear = Make();

            Assert.That(gear.TryEquip(SwordId, "tail", out _), Is.EqualTo(GearResult.UnknownSlot));
            Assert.That(gear.TryEquip(UnlistedId, "weapon", out _), Is.EqualTo(GearResult.UnknownItem));
            Assert.That(gear.TryEquip(null, "weapon", out _), Is.EqualTo(GearResult.UnknownItem));
            Assert.That(gear.TryEquip(SwordId, null, out _), Is.EqualTo(GearResult.UnknownSlot));
            Assert.That(gear.TryUnequip("tail", out _), Is.EqualTo(GearResult.UnknownSlot));
            Assert.That(gear.TryUnequip("weapon", out var removed), Is.EqualTo(GearResult.SlotEmpty));
            Assert.That(removed, Is.Null);
        }

        [Test]
        public void TheSameItemInTwoSlotsCountsTwice()
        {
            var gear = Make();

            gear.TryEquip(RingId, "leftHand", out _);
            gear.TryEquip(RingId, "rightHand", out _);

            Assert.That(gear.Stats.Value("speed"), Is.EqualTo(12f));
            gear.TryUnequip("leftHand", out _);
            Assert.That(gear.Stats.Value("speed"), Is.EqualTo(11f));
        }

        [Test]
        public void EquippingTheSameItemAgainChangesNothing()
        {
            var gear = Make();
            gear.TryEquip(SwordId, "weapon", out _);
            var changed = 0;
            gear.Changed += () => changed++;

            Assert.That(gear.TryEquip(SwordId, "weapon", out var replaced), Is.EqualTo(GearResult.Done));

            Assert.That(replaced, Is.EqualTo(SwordId));
            Assert.That(changed, Is.EqualTo(0));
            Assert.That(gear.Stats.Value("attack"), Is.EqualTo(15f));
        }

        [Test]
        public void EquippedIsListedInTheSlotOrder()
        {
            var gear = Make();
            gear.TryEquip(RingId, "rightHand", out _);
            gear.TryEquip(SwordId, "weapon", out _);

            var expected = new List<EquippedItem> { new EquippedItem("weapon", SwordId), new EquippedItem("rightHand", RingId) };
            Assert.That(gear.Equipped, Is.EqualTo(expected));
        }

        [Test]
        public void RestorePutsBackWhatStillFitsAndReturnsTheRest()
        {
            var gear = Make();
            gear.TryEquip(AxeId, "weapon", out _);

            var refused = gear.Restore(new List<EquippedItem>
            {
                new EquippedItem("body", RobeId),
                new EquippedItem("weapon", RobeId),
                new EquippedItem("tail", RingId),
                new EquippedItem("leftHand", UnlistedId),
                new EquippedItem("body", RobeId),
            });

            Assert.That(gear.ItemIn("body"), Is.EqualTo(RobeId));
            Assert.That(gear.IsEmpty("weapon"), Is.True);
            Assert.That(gear.Stats.Value("attack"), Is.EqualTo(5f));
            Assert.That(gear.Stats.Value("defense"), Is.EqualTo(8f));
            Assert.That(refused.Count, Is.EqualTo(4));
            Assert.Throws<ArgumentNullException>(() => gear.Restore(null));
            Assert.Throws<ArgumentException>(() => gear.Restore(_nullEntry));
            Assert.That(gear.ItemIn("body"), Is.EqualTo(RobeId));
        }

        [Test]
        public void BadSpecsAreRefused()
        {
            var stats = Stats();
            var unknownStat = new GearSpec(
                slots: new[] { new GearSlotSpec("weapon", _weaponKinds) },
                items: new[] { new GearItemSpec(SwordId, "sword", new[] { new EquipmentModifierSpec("luck", StatModifierKind.Flat, 1f) }) });

            Assert.Throws<ArgumentException>(() => new GearSlots(unknownStat, stats));
            Assert.Throws<ArgumentNullException>(() => new GearSlots(null, stats));
            Assert.Throws<ArgumentNullException>(() => new GearSlots(GearSpec.Default, null));

            var noSlotTakesIt = Assert.Throws<ArgumentException>(() => new GearSpec(
                slots: new[] { new GearSlotSpec("weapon", _weaponKinds) },
                items: new[] { new GearItemSpec(RobeId, "armor") }));
            Assert.That(noSlotTakesIt.ParamName, Is.EqualTo("items"));

            Assert.That(Assert.Catch<ArgumentException>(() => new GearSlotSpec("weapon", Array.Empty<string>())).ParamName, Is.EqualTo("itemKinds"));
            Assert.That(Assert.Catch<ArgumentException>(() => new GearItemSpec("sword", "sword")).ParamName, Is.EqualTo("itemId"));
            Assert.That(Assert.Catch<ArgumentException>(() => new GearItemSpec(SwordId, " ")).ParamName, Is.EqualTo("itemKind"));
            Assert.That(
                Assert.Catch<ArgumentException>(() => new GearItemSpec(SwordId, "sword", new[]
                {
                    new EquipmentModifierSpec("attack", StatModifierKind.Flat, 1f),
                    new EquipmentModifierSpec("attack", StatModifierKind.Flat, 2f),
                })).ParamName,
                Is.EqualTo("modifiers"));
        }

        [Test]
        public void APreviewSwapsTheSlotOnACopyOfTheStats()
        {
            var gear = Make();
            gear.TryEquip(SwordId, "weapon", out _);
            gear.Stats.Apply(new StatModifier("attack", "blessing", StatModifierKind.Flat, 1f));
            var changed = 0;
            gear.Changed += () => changed++;
            gear.Stats.Changed += () => changed++;

            Assert.That(gear.TryPreview(AxeId, "weapon", out var preview), Is.EqualTo(GearResult.Done));

            // 斧は剣の +10 を外して (5 + 1) × 1.5 = 9
            Assert.That(preview.Value("attack"), Is.EqualTo(9f).Within(1e-5f));
            Assert.That(preview, Is.Not.SameAs(gear.Stats));
            Assert.That(gear.ItemIn("weapon"), Is.EqualTo(SwordId));
            Assert.That(gear.Stats.Value("attack"), Is.EqualTo(16f));
            Assert.That(changed, Is.EqualTo(0));
        }

        [Test]
        public void APreviewOfNoItemShowsTheSlotEmptied()
        {
            var gear = Make();
            gear.TryEquip(RobeId, "body", out _);

            Assert.That(gear.TryPreview(null, "body", out var emptied), Is.EqualTo(GearResult.Done));
            Assert.That(emptied.Value("defense"), Is.EqualTo(2f));
            Assert.That(emptied.Value("speed"), Is.EqualTo(10f));

            Assert.That(gear.TryPreview(null, "weapon", out var alreadyEmpty), Is.EqualTo(GearResult.Done), "an empty slot previews as itself");
            Assert.That(alreadyEmpty.Value("defense"), Is.EqualTo(8f));
            Assert.That(gear.ItemIn("body"), Is.EqualTo(RobeId));
        }

        [Test]
        public void APreviewIsRefusedForTheSameReasonsAsEquipping()
        {
            var gear = Make();

            Assert.That(gear.TryPreview(SwordId, "tail", out var preview), Is.EqualTo(GearResult.UnknownSlot));
            Assert.That(preview, Is.Null);
            Assert.That(gear.TryPreview(null, null, out preview), Is.EqualTo(GearResult.UnknownSlot));
            Assert.That(preview, Is.Null);
            Assert.That(gear.TryPreview(UnlistedId, "weapon", out preview), Is.EqualTo(GearResult.UnknownItem));
            Assert.That(preview, Is.Null);
            Assert.That(gear.TryPreview(RobeId, "weapon", out preview), Is.EqualTo(GearResult.WrongKind));
            Assert.That(preview, Is.Null);
        }

        private static GearSlots Make()
        {
            return new GearSlots(Spec(), Stats());
        }

        private static StatSheet Stats()
        {
            return new StatSheet(new StatSheetSpec(stats: new[]
            {
                new StatSpec("attack", 5f),
                new StatSpec("defense", 2f),
                new StatSpec("speed", 10f),
            }));
        }

        private static GearSpec Spec()
        {
            return new GearSpec(
                slots: new[]
                {
                    new GearSlotSpec("weapon", _weaponKinds),
                    new GearSlotSpec("body", _armorKinds),
                    new GearSlotSpec("leftHand", _accessoryKinds),
                    new GearSlotSpec("rightHand", _accessoryKinds),
                },
                items: new[]
                {
                    new GearItemSpec(SwordId, "sword", new[] { new EquipmentModifierSpec("attack", StatModifierKind.Flat, 10f) }),
                    new GearItemSpec(AxeId, "axe", new[] { new EquipmentModifierSpec("attack", StatModifierKind.Multiply, 1.5f) }),
                    new GearItemSpec(RobeId, "armor", new[]
                    {
                        new EquipmentModifierSpec("defense", StatModifierKind.Flat, 6f),
                        new EquipmentModifierSpec("speed", StatModifierKind.PercentAdd, -0.2f),
                    }),
                    new GearItemSpec(RingId, "ring", new[] { new EquipmentModifierSpec("speed", StatModifierKind.Flat, 1f) }),
                });
        }
    }
}
