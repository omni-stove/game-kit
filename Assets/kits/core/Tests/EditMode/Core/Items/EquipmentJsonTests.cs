using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class EquipmentJsonTests
    {
        private const string _source = "equipment.json";

        private static readonly string[] _expectedItemNames = { "sourcePrefix", "slots", "items" };
        private static readonly string[] _expectedSlotItemNames = { "id", "nameKey" };
        private static readonly string[] _expectedEquipmentItemNames = { "itemId", "slots", "modifiers" };
        private static readonly string[] _expectedModifierItemNames = { "statId", "kind", "value" };
        private static readonly string[] _headOnly = { "head" };
        private static readonly string[] _bothRings = { "ringLeft", "ringRight" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = EquipmentJson.Parse(
                "{\"sourcePrefix\": \"gear/\","
                + " \"slots\": [{\"id\": \"head\", \"nameKey\": \"slot.head\"}, {\"id\": \"ringLeft\"}, {\"id\": \"ringRight\"}],"
                + " \"items\": [{\"itemId\": \"" + EquipmentTests.HelmId + "\", \"slots\": [\"head\"],"
                + " \"modifiers\": [{\"statId\": \"armor\", \"kind\": \"Flat\", \"value\": 3},"
                + " {\"statId\": \"speed\", \"kind\": \"PercentAdd\", \"value\": -0.25}]},"
                + " {\"itemId\": \"" + EquipmentTests.RingId + "\", \"slots\": [\"ringLeft\", \"ringRight\"]}]}",
                _source);

            Assert.That(spec.SourcePrefix, Is.EqualTo("gear/"));
            Assert.That(spec.Slots.Count, Is.EqualTo(3));
            Assert.That(spec.FindSlot("head").NameKey, Is.EqualTo("slot.head"));
            Assert.That(spec.FindSlot("ringLeft").NameKey, Is.EqualTo(string.Empty));
            Assert.That(spec.Items.Count, Is.EqualTo(2));

            var helm = spec.FindItem(EquipmentTests.HelmId);
            Assert.That(helm.Slots, Is.EqualTo(_headOnly));
            Assert.That(helm.Modifiers.Count, Is.EqualTo(2));
            Assert.That(helm.Modifiers[0].StatId, Is.EqualTo("armor"));
            Assert.That(helm.Modifiers[0].Kind, Is.EqualTo(StatModifierKind.Flat));
            Assert.That(helm.Modifiers[0].Value, Is.EqualTo(3f));
            Assert.That(helm.Modifiers[1].StatId, Is.EqualTo("speed"));
            Assert.That(helm.Modifiers[1].Kind, Is.EqualTo(StatModifierKind.PercentAdd));
            Assert.That(helm.Modifiers[1].Value, Is.EqualTo(-0.25f));

            var ring = spec.FindItem(EquipmentTests.RingId);
            Assert.That(ring.Slots, Is.EqualTo(_bothRings));
            Assert.That(ring.Modifiers, Is.Empty);
            Assert.That(ring.Fits("ringRight"), Is.True);
            Assert.That(ring.Fits("head"), Is.False);
            Assert.That(spec.FindItem(EquipmentTests.PotionId), Is.Null);
        }

        [Test]
        public void TheReadSpecDrivesEquipment()
        {
            var spec = EquipmentJson.Parse(
                "{\"slots\": [{\"id\": \"head\"}],"
                + " \"items\": [{\"itemId\": \"" + EquipmentTests.HelmId + "\", \"slots\": [\"head\"],"
                + " \"modifiers\": [{\"statId\": \"attack\", \"kind\": \"Multiply\", \"value\": 1.5}]}]}",
                _source);
            var equipment = new Equipment(spec, new StatSheet(EquipmentTests.Stats()), new Inventory(EquipmentTests.Catalog(InventoryRule.Default)));
            equipment.Inventory.Add(EquipmentTests.HelmId, 1);

            equipment.TryEquip(EquipmentTests.HelmId, "head");

            // 攻撃 10 × 1.5
            Assert.That(equipment.Stats.Value("attack"), Is.EqualTo(15f));
            Assert.That(equipment.Stats.HasSource("equipment:head"), Is.True);
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var empty = EquipmentJson.Parse("{}", _source);

            Assert.That(empty.SourcePrefix, Is.EqualTo(EquipmentSpec.DefaultSourcePrefix));
            Assert.That(empty.SourcePrefix, Is.EqualTo("equipment:"));
            Assert.That(empty.Slots, Is.Empty);
            Assert.That(empty.Items, Is.Empty);
            Assert.That(EquipmentJson.Parse("{\"slots\": [], \"items\": []}", _source).Slots, Is.Empty);
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(EquipmentJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(EquipmentJson.SlotItemNames, Is.EqualTo(_expectedSlotItemNames));
            Assert.That(EquipmentJson.EquipmentItemNames, Is.EqualTo(_expectedEquipmentItemNames));
            Assert.That(EquipmentJson.ModifierItemNames, Is.EqualTo(_expectedModifierItemNames));
            Assert.That(EquipmentJson.ResourcePath, Is.EqualTo("Tuning/equipment"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var helm = "\"itemId\": \"" + EquipmentTests.HelmId + "\"";
            var slotTwice = Reject("{\"slots\": [{\"id\": \"head\"}, {\"id\": \"head\"}]}");
            var noSlotId = Reject("{\"slots\": [{\"nameKey\": \"slot.head\"}]}");
            var unknownSlot = Reject("{\"slots\": [{\"id\": \"head\"}], \"items\": [{" + helm + ", \"slots\": [\"body\"]}]}");
            var noSlots = Reject("{\"slots\": [{\"id\": \"head\"}], \"items\": [{" + helm + "}]}");
            var emptySlots = Reject("{\"slots\": [{\"id\": \"head\"}], \"items\": [{" + helm + ", \"slots\": []}]}");
            var slotNotText = Reject("{\"slots\": [{\"id\": \"head\"}], \"items\": [{" + helm + ", \"slots\": [1]}]}");
            var badItemId = Reject("{\"slots\": [{\"id\": \"head\"}], \"items\": [{\"itemId\": \"helm\", \"slots\": [\"head\"]}]}");
            var itemTwice = Reject(
                "{\"slots\": [{\"id\": \"head\"}], \"items\": [{" + helm + ", \"slots\": [\"head\"]}, {" + helm + ", \"slots\": [\"head\"]}]}");
            var unknownKind = Reject("{\"slots\": [{\"id\": \"head\"}], \"items\": [{" + helm + ", \"slots\": [\"head\"],"
                + " \"modifiers\": [{\"statId\": \"armor\", \"kind\": \"Divide\", \"value\": 1}]}]}");
            var noValue = Reject("{\"slots\": [{\"id\": \"head\"}], \"items\": [{" + helm + ", \"slots\": [\"head\"],"
                + " \"modifiers\": [{\"statId\": \"armor\", \"kind\": \"Flat\"}]}]}");
            var modifierTwice = Reject("{\"slots\": [{\"id\": \"head\"}], \"items\": [{" + helm + ", \"slots\": [\"head\"],"
                + " \"modifiers\": [{\"statId\": \"armor\", \"kind\": \"Flat\", \"value\": 1}, {\"statId\": \"armor\", \"kind\": \"Flat\", \"value\": 2}]}]}");
            var unknownItem = Reject("{\"loadouts\": []}");

            Assert.That(slotTwice.Item, Is.EqualTo("slots"));
            Assert.That(slotTwice.InnerException, Is.InstanceOf<ArgumentException>());
            Assert.That(noSlotId.Item, Is.EqualTo("slots[0].id"));
            Assert.That(unknownSlot.Item, Is.EqualTo("items"));
            Assert.That(noSlots.Item, Is.EqualTo("items[0].slots"));
            Assert.That(emptySlots.Item, Is.EqualTo("items[0].slots"));
            Assert.That(slotNotText.Item, Is.EqualTo("items[0].slots[0]"));
            Assert.That(badItemId.Item, Is.EqualTo("items[0].itemId"));
            Assert.That(itemTwice.Item, Is.EqualTo("items"));
            Assert.That(unknownKind.Item, Is.EqualTo("items[0].modifiers[0].kind"));
            Assert.That(noValue.Item, Is.EqualTo("items[0].modifiers[0].value"));
            Assert.That(modifierTwice.Item, Is.EqualTo("items[0].modifiers"));
            Assert.That(unknownItem.Item, Is.EqualTo("loadouts"));
            Assert.That(unknownItem.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void TextThatIsNotAnObjectIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => EquipmentJson.Parse("{", _source));
            Assert.Throws<TuningJsonException>(() => EquipmentJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => EquipmentJson.Parse(null, _source));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => EquipmentJson.Parse(json, _source));
        }
    }
}
