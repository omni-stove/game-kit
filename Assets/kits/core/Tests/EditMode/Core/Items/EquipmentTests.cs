using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class EquipmentTests
    {
        internal const string HelmId = "1a2b3c4d-5e6f-4a7b-8c9d-0e1f2a3b4c5d";
        internal const string CapId = "2b3c4d5e-6f7a-4b8c-9d0e-1f2a3b4c5d6e";
        internal const string MailId = "3c4d5e6f-7a8b-4c9d-8e1f-2a3b4c5d6e7f";
        internal const string RingId = "4d5e6f7a-8b9c-4d0e-9f1a-3b4c5d6e7f80";
        internal const string PotionId = "5e6f7a8b-9c0d-4e1f-8a2b-4c5d6e7f8091";

        private static readonly string[] _headOnly = { "head" };
        private static readonly string[] _bodyOnly = { "body" };
        private static readonly string[] _headTwice = { "head", "head" };
        private static readonly string[] _bothRings = { "ringLeft", "ringRight" };

        [Test]
        public void EquippingAddsTheModifiersAndUnequippingTakesThemOff()
        {
            var equipment = Make();
            equipment.Inventory.Add(HelmId, 1);

            Assert.That(equipment.TryEquip(HelmId, "head"), Is.EqualTo(EquipmentResult.Done));
            Assert.That(equipment.ItemIn("head"), Is.EqualTo(HelmId));
            Assert.That(equipment.Stats.Value("armor"), Is.EqualTo(3f));
            Assert.That(equipment.Stats.HasSource("equipment:head"), Is.True);
            Assert.That(equipment.Inventory.CountOf(HelmId), Is.EqualTo(0));

            Assert.That(equipment.TryUnequip("head"), Is.EqualTo(EquipmentResult.Done));
            Assert.That(equipment.IsEmpty("head"), Is.True);
            Assert.That(equipment.Stats.Value("armor"), Is.EqualTo(0f));
            Assert.That(equipment.Stats.HasSource("equipment:head"), Is.False);
            Assert.That(equipment.Stats.Modifiers, Is.Empty);
            Assert.That(equipment.Inventory.CountOf(HelmId), Is.EqualTo(1));
        }

        [Test]
        public void EveryModifierOfTheItemIsApplied()
        {
            var equipment = Make();
            equipment.Inventory.Add(MailId, 1);

            equipment.TryEquip(MailId, "body");

            // 防御 0 + 10 = 10、速さ 5 × (1 - 0.2) = 4
            Assert.That(equipment.Stats.Value("armor"), Is.EqualTo(10f));
            Assert.That(equipment.Stats.Value("speed"), Is.EqualTo(4f).Within(1e-5f));
            Assert.That(equipment.Stats.Modifiers.Count, Is.EqualTo(2));

            equipment.TryUnequip("body");

            Assert.That(equipment.Stats.Value("armor"), Is.EqualTo(0f));
            Assert.That(equipment.Stats.Value("speed"), Is.EqualTo(5f));
        }

        [Test]
        public void EquippingIntoAFilledSlotReturnsTheOldItem()
        {
            var equipment = Make();
            equipment.Inventory.Add(HelmId, 1);
            equipment.Inventory.Add(CapId, 1);
            equipment.TryEquip(HelmId, "head");

            Assert.That(equipment.TryEquip(CapId, "head"), Is.EqualTo(EquipmentResult.Done));

            Assert.That(equipment.ItemIn("head"), Is.EqualTo(CapId));
            Assert.That(equipment.Stats.Value("armor"), Is.EqualTo(1f));
            Assert.That(equipment.Inventory.CountOf(HelmId), Is.EqualTo(1));
            Assert.That(equipment.Inventory.CountOf(CapId), Is.EqualTo(0));
        }

        [Test]
        public void TheSameItemInTwoSlotsCountsTwice()
        {
            var equipment = Make();
            equipment.Inventory.Add(RingId, 2);

            equipment.TryEquip(RingId, "ringLeft");
            equipment.TryEquip(RingId, "ringRight");

            // 攻撃 10 + 2 + 2
            Assert.That(equipment.Stats.Value("attack"), Is.EqualTo(14f));

            equipment.TryUnequip("ringLeft");

            Assert.That(equipment.Stats.Value("attack"), Is.EqualTo(12f));
            Assert.That(equipment.Inventory.CountOf(RingId), Is.EqualTo(1));
        }

        [Test]
        public void EquippingIsRefusedWithItsReason()
        {
            var equipment = Make();
            equipment.Inventory.Add(HelmId, 1);
            equipment.Inventory.Add(PotionId, 1);
            var changes = 0;
            equipment.Changed += () => changes++;

            Assert.That(equipment.TryEquip(HelmId, "feet"), Is.EqualTo(EquipmentResult.UnknownSlot));
            Assert.That(equipment.TryEquip(HelmId, null), Is.EqualTo(EquipmentResult.UnknownSlot));
            Assert.That(equipment.TryEquip(PotionId, "head"), Is.EqualTo(EquipmentResult.NotEquipment));
            Assert.That(equipment.TryEquip(HelmId, "body"), Is.EqualTo(EquipmentResult.WrongSlot));
            Assert.That(equipment.TryEquip(MailId, "body"), Is.EqualTo(EquipmentResult.NotCarried));
            Assert.That(equipment.CanEquip(HelmId, "body"), Is.EqualTo(EquipmentResult.WrongSlot));
            Assert.That(equipment.CanEquip(HelmId, "head"), Is.EqualTo(EquipmentResult.Done));

            Assert.That(changes, Is.EqualTo(0));
            Assert.That(equipment.Equipped, Is.Empty);
            Assert.That(equipment.Stats.Modifiers, Is.Empty);
            Assert.That(equipment.Inventory.CountOf(HelmId), Is.EqualTo(1));
            Assert.That(equipment.Inventory.CountOf(PotionId), Is.EqualTo(1));
        }

        [Test]
        public void UnequippingIsRefusedWithItsReason()
        {
            var equipment = Make();

            Assert.That(equipment.TryUnequip("feet"), Is.EqualTo(EquipmentResult.UnknownSlot));
            Assert.That(equipment.TryUnequip("head"), Is.EqualTo(EquipmentResult.SlotEmpty));
        }

        [Test]
        public void UnequippingIntoAFullInventoryIsRefused()
        {
            var equipment = Make(new InventoryRule(maxStacks: 1));
            equipment.Inventory.Add(HelmId, 1);
            equipment.TryEquip(HelmId, "head");
            equipment.Inventory.Add(PotionId, 1);
            var changes = 0;
            equipment.Changed += () => changes++;

            Assert.That(equipment.TryUnequip("head"), Is.EqualTo(EquipmentResult.InventoryFull));

            Assert.That(changes, Is.EqualTo(0));
            Assert.That(equipment.ItemIn("head"), Is.EqualTo(HelmId));
            Assert.That(equipment.Stats.Value("armor"), Is.EqualTo(3f));
            Assert.That(equipment.Inventory.CountOf(HelmId), Is.EqualTo(0));
            Assert.That(equipment.Inventory.CountOf(PotionId), Is.EqualTo(1));
        }

        [Test]
        public void ReplacingIsRefusedWhenTheOldItemDoesNotFit()
        {
            var equipment = Make(new InventoryRule(maxStacks: 1));
            equipment.Inventory.Add(HelmId, 1);
            equipment.TryEquip(HelmId, "head");
            equipment.Inventory.Add(CapId, 2);

            // 帽子を 1 つ取り出しても山が残るので、兜を戻す山を置けない
            Assert.That(equipment.TryEquip(CapId, "head"), Is.EqualTo(EquipmentResult.InventoryFull));
            Assert.That(equipment.ItemIn("head"), Is.EqualTo(HelmId));
            Assert.That(equipment.Inventory.CountOf(CapId), Is.EqualTo(2));
            Assert.That(equipment.Stats.Value("armor"), Is.EqualTo(3f));

            equipment.Inventory.Remove(CapId, 1);

            // 最後の 1 つを取り出せば山が空くので、兜はそこへ戻る
            Assert.That(equipment.TryEquip(CapId, "head"), Is.EqualTo(EquipmentResult.Done));
            Assert.That(equipment.Inventory.CountOf(HelmId), Is.EqualTo(1));
            Assert.That(equipment.Stats.Value("armor"), Is.EqualTo(1f));
        }

        [Test]
        public void SwappingMovesTheItemsAndTheirSources()
        {
            var equipment = Make();
            equipment.Inventory.Add(RingId, 1);
            equipment.Inventory.Add(HelmId, 1);
            equipment.TryEquip(RingId, "ringLeft");
            equipment.TryEquip(HelmId, "head");

            Assert.That(equipment.TrySwap("ringLeft", "ringRight"), Is.EqualTo(EquipmentResult.Done));

            Assert.That(equipment.IsEmpty("ringLeft"), Is.True);
            Assert.That(equipment.ItemIn("ringRight"), Is.EqualTo(RingId));
            Assert.That(equipment.Stats.HasSource("equipment:ringLeft"), Is.False);
            Assert.That(equipment.Stats.HasSource("equipment:ringRight"), Is.True);
            Assert.That(equipment.Stats.Value("attack"), Is.EqualTo(12f));
            Assert.That(equipment.Inventory.CountOf(RingId), Is.EqualTo(0));

            Assert.That(equipment.TrySwap("head", "body"), Is.EqualTo(EquipmentResult.WrongSlot));
            Assert.That(equipment.TrySwap("head", "feet"), Is.EqualTo(EquipmentResult.UnknownSlot));
            Assert.That(equipment.TrySwap("body", "ringLeft"), Is.EqualTo(EquipmentResult.SlotEmpty));
            Assert.That(equipment.ItemIn("head"), Is.EqualTo(HelmId));
        }

        [Test]
        public void EquippedListsTheSlotsInSpecOrder()
        {
            var equipment = Make();
            equipment.Inventory.Add(RingId, 1);
            equipment.Inventory.Add(HelmId, 1);
            equipment.TryEquip(RingId, "ringRight");
            equipment.TryEquip(HelmId, "head");

            Assert.That(equipment.Equipped, Is.EqualTo(new[] { new EquippedItem("head", HelmId), new EquippedItem("ringRight", RingId) }));
        }

        [Test]
        public void EquippingRaisesChangedOnce()
        {
            var equipment = Make();
            equipment.Inventory.Add(HelmId, 1);
            var changes = 0;
            equipment.Changed += () => changes++;

            equipment.TryEquip(HelmId, "head");
            equipment.TryUnequip("head");

            Assert.That(changes, Is.EqualTo(2));
        }

        [Test]
        public void TheSourcePrefixComesFromTheSpec()
        {
            var spec = new EquipmentSpec("gear/", Spec().Slots, Spec().Items);
            var equipment = new Equipment(spec, new StatSheet(Stats()), new Inventory(Catalog(InventoryRule.Default)));
            equipment.Inventory.Add(HelmId, 1);

            equipment.TryEquip(HelmId, "head");

            Assert.That(equipment.Stats.HasSource("gear/head"), Is.True);
            Assert.That(spec.SourceIdOf("head"), Is.EqualTo("gear/head"));
        }

        [Test]
        public void AnItemOutsideTheCatalogOrAnUnknownStatIsRefused()
        {
            var stats = new StatSheet(Stats());
            var inventory = new Inventory(Catalog(InventoryRule.Default));
            var outside = new EquipmentSpec(slots: Spec().Slots, items: new[]
            {
                new EquipmentItemSpec("99999999-9999-4999-8999-999999999999", _headOnly),
            });
            var unknownStat = new EquipmentSpec(slots: Spec().Slots, items: new[]
            {
                new EquipmentItemSpec(HelmId, _headOnly, new[] { new EquipmentModifierSpec("luck", StatModifierKind.Flat, 1f) }),
            });

            Assert.Throws<ArgumentException>(() => new Equipment(outside, stats, inventory));
            Assert.Throws<ArgumentException>(() => new Equipment(unknownStat, stats, inventory));
            Assert.Throws<ArgumentNullException>(() => new Equipment(null, stats, inventory));
            Assert.Throws<ArgumentNullException>(() => new Equipment(Spec(), null, inventory));
            Assert.Throws<ArgumentNullException>(() => new Equipment(Spec(), stats, null));
        }

        [Test]
        public void TheSpecRefusesBadSlotsAndItems()
        {
            var head = new[] { new EquipmentSlotSpec("head") };

            Assert.Throws<ArgumentException>(() => new EquipmentSpec(slots: new[] { new EquipmentSlotSpec("head"), new EquipmentSlotSpec(" head ") }));
            Assert.Throws<ArgumentException>(() => new EquipmentSpec(slots: head, items: new[] { new EquipmentItemSpec(HelmId, _bodyOnly) }));
            Assert.Throws<ArgumentException>(() => new EquipmentSpec(
                slots: head, items: new[] { new EquipmentItemSpec(HelmId, _headOnly), new EquipmentItemSpec(HelmId, _headOnly) }));
            Assert.Throws<ArgumentException>(() => new EquipmentItemSpec(HelmId, Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() => new EquipmentItemSpec(HelmId, _headTwice));
            Assert.Throws<ArgumentException>(() => new EquipmentItemSpec("Helm", _headOnly));
            Assert.Throws<ArgumentException>(() => new EquipmentItemSpec(HelmId, _headOnly, new[]
            {
                new EquipmentModifierSpec("armor", StatModifierKind.Flat, 1f),
                new EquipmentModifierSpec("armor", StatModifierKind.Flat, 2f),
            }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EquipmentModifierSpec("armor", StatModifierKind.Flat, float.NaN));
            Assert.Throws<ArgumentException>(() => new EquipmentSlotSpec(" "));
            Assert.Throws<ArgumentException>(() => EquipmentSpec.Default.SourceIdOf("head"));
        }

        internal static Equipment Make(InventoryRule rule = null)
        {
            return new Equipment(Spec(), new StatSheet(Stats()), new Inventory(Catalog(rule ?? InventoryRule.Default)));
        }

        internal static StatSheetSpec Stats()
        {
            return new StatSheetSpec(stats: new[]
            {
                new StatSpec("attack", 10f),
                new StatSpec("armor", 0f),
                new StatSpec("speed", 5f),
            });
        }

        internal static ItemCatalog Catalog(InventoryRule rule)
        {
            return new ItemCatalog(
                new[]
                {
                    new ItemSpec(HelmId),
                    new ItemSpec(CapId, maxStack: 2),
                    new ItemSpec(MailId),
                    new ItemSpec(RingId, maxStack: 2),
                    new ItemSpec(PotionId),
                },
                rule);
        }

        internal static EquipmentSpec Spec()
        {
            return new EquipmentSpec(
                slots: new[]
                {
                    new EquipmentSlotSpec("head", "slot.head"),
                    new EquipmentSlotSpec("body", "slot.body"),
                    new EquipmentSlotSpec("ringLeft", "slot.ringLeft"),
                    new EquipmentSlotSpec("ringRight", "slot.ringRight"),
                },
                items: new[]
                {
                    new EquipmentItemSpec(HelmId, _headOnly, new[] { new EquipmentModifierSpec("armor", StatModifierKind.Flat, 3f) }),
                    new EquipmentItemSpec(CapId, _headOnly, new[] { new EquipmentModifierSpec("armor", StatModifierKind.Flat, 1f) }),
                    new EquipmentItemSpec(MailId, _bodyOnly, new[]
                    {
                        new EquipmentModifierSpec("armor", StatModifierKind.Flat, 10f),
                        new EquipmentModifierSpec("speed", StatModifierKind.PercentAdd, -0.2f),
                    }),
                    new EquipmentItemSpec(RingId, _bothRings, new[] { new EquipmentModifierSpec("attack", StatModifierKind.Flat, 2f) }),
                });
        }
    }
}
