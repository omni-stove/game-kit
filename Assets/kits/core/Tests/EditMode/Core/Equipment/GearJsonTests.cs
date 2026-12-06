using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class GearJsonTests
    {
        private const string _source = "gear.json";

        private static readonly string[] _expectedItemNames = { "sourcePrefix", "slots", "items" };
        private static readonly string[] _expectedSlotItemNames = { "id", "itemKinds", "nameKey" };
        private static readonly string[] _expectedGearItemNames = { "itemId", "itemKind", "modifiers" };
        private static readonly string[] _expectedModifierItemNames = { "statId", "kind", "value" };
        private static readonly string[] _weaponKinds = { "sword", "axe" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = GearJson.Parse(Document(), _source);

            Assert.That(spec.SourcePrefix, Is.EqualTo("rpg-gear:"));
            Assert.That(spec.Slots.Count, Is.EqualTo(2));
            var weapon = spec.FindSlot("weapon");
            Assert.That(weapon.ItemKinds, Is.EqualTo(_weaponKinds));
            Assert.That(weapon.NameKey, Is.EqualTo("slot.weapon"));
            Assert.That(spec.FindSlot("body").NameKey, Is.Empty);

            var sword = spec.FindItem(GearSlotsTests.SwordId);
            Assert.That(sword.ItemKind, Is.EqualTo("sword"));
            Assert.That(sword.Modifiers.Count, Is.EqualTo(1));
            Assert.That(sword.Modifiers[0].StatId, Is.EqualTo("attack"));
            Assert.That(sword.Modifiers[0].Kind, Is.EqualTo(StatModifierKind.Flat));
            Assert.That(sword.Modifiers[0].Value, Is.EqualTo(10f));
            Assert.That(spec.FindItem(GearSlotsTests.RobeId).Modifiers, Is.Empty);
        }

        [Test]
        public void TheReadSpecEquipsAndRefuses()
        {
            var spec = GearJson.Parse(Document(), _source);
            var stats = new StatSheet(new StatSheetSpec(stats: new[] { new StatSpec("attack", 5f) }));
            var gear = new GearSlots(spec, stats);

            Assert.That(gear.TryEquip(GearSlotsTests.SwordId, "weapon", out _), Is.EqualTo(GearResult.Done));
            Assert.That(stats.Value("attack"), Is.EqualTo(15f));
            Assert.That(stats.HasSource("rpg-gear:weapon"), Is.True);
            Assert.That(gear.TryEquip(GearSlotsTests.RobeId, "weapon", out _), Is.EqualTo(GearResult.WrongKind));
            Assert.That(gear.TryUnequip("weapon", out _), Is.EqualTo(GearResult.Done));
            Assert.That(stats.Value("attack"), Is.EqualTo(5f));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var spec = GearJson.Parse("{}", _source);

            Assert.That(spec.SourcePrefix, Is.EqualTo(GearSpec.DefaultSourcePrefix));
            Assert.That(spec.Slots, Is.Empty);
            Assert.That(spec.Items, Is.Empty);
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(GearJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(GearJson.SlotItemNames, Is.EqualTo(_expectedSlotItemNames));
            Assert.That(GearJson.GearItemNames, Is.EqualTo(_expectedGearItemNames));
            Assert.That(GearJson.ModifierItemNames, Is.EqualTo(_expectedModifierItemNames));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            Assert.That(Reject("{\"slots\": [{\"itemKinds\": [\"sword\"]}]}").Item, Is.EqualTo("slots[0].id"));
            Assert.That(Reject("{\"slots\": [{\"id\": \"weapon\"}]}").Item, Is.EqualTo("slots[0].itemKinds"));
            Assert.That(Reject("{\"slots\": [{\"id\": \"weapon\", \"itemKinds\": []}]}").Item, Is.EqualTo("slots[0].itemKinds"));
            Assert.That(Reject("{\"slots\": [{\"id\": \"weapon\", \"itemKinds\": [\"sword\", \"sword\"]}]}").Item, Is.EqualTo("slots[0].itemKinds"));
            Assert.That(
                Reject("{\"slots\": [{\"id\": \"weapon\", \"itemKinds\": [\"sword\"]}, {\"id\": \"weapon\", \"itemKinds\": [\"axe\"]}]}").Item,
                Is.EqualTo("slots"));
            Assert.That(
                Reject("{\"slots\": [{\"id\": \"weapon\", \"itemKinds\": [\"sword\"]}], \"items\": [{\"itemId\": \"sword\", \"itemKind\": \"sword\"}]}").Item,
                Is.EqualTo("items[0].itemId"));
            Assert.That(
                Reject("{\"slots\": [{\"id\": \"weapon\", \"itemKinds\": [\"sword\"]}], \"items\": [{\"itemId\": \"" + GearSlotsTests.SwordId + "\"}]}").Item,
                Is.EqualTo("items[0].itemKind"));
            Assert.That(
                Reject("{\"slots\": [{\"id\": \"weapon\", \"itemKinds\": [\"sword\"]}], \"items\": [{\"itemId\": \"" + GearSlotsTests.RobeId + "\", \"itemKind\": \"armor\"}]}").Item,
                Is.EqualTo("items"));
            Assert.That(
                Reject("{\"slots\": [{\"id\": \"weapon\", \"itemKinds\": [\"sword\"]}], \"items\": [{\"itemId\": \"" + GearSlotsTests.SwordId
                    + "\", \"itemKind\": \"sword\", \"modifiers\": [{\"statId\": \"attack\", \"kind\": \"Plus\", \"value\": 1}]}]}").Item,
                Is.EqualTo("items[0].modifiers[0].kind"));

            var unknownItem = Reject("{\"equipment\": []}");
            Assert.That(unknownItem.Item, Is.EqualTo("equipment"));
            Assert.That(unknownItem.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void TextThatIsNotAnObjectIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => GearJson.Parse("{", _source));
            Assert.Throws<TuningJsonException>(() => GearJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => GearJson.Parse(null, _source));
        }

        private static string Document()
        {
            return "{\"sourcePrefix\": \"rpg-gear:\","
                + " \"slots\": ["
                + "{\"id\": \"weapon\", \"itemKinds\": [\"sword\", \"axe\"], \"nameKey\": \"slot.weapon\"},"
                + " {\"id\": \"body\", \"itemKinds\": [\"armor\"]}],"
                + " \"items\": ["
                + "{\"itemId\": \"" + GearSlotsTests.SwordId + "\", \"itemKind\": \"sword\", \"modifiers\": [{\"statId\": \"attack\", \"kind\": \"Flat\", \"value\": 10}]},"
                + " {\"itemId\": \"" + GearSlotsTests.RobeId + "\", \"itemKind\": \"armor\"}]}";
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => GearJson.Parse(json, _source));
        }
    }
}
