using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class EquipmentSaveTests
    {
        [Test]
        public void WritesTheSlotsAndItemIds()
        {
            var json = EquipmentSave.ToJson(new[]
            {
                new EquippedItem("head", EquipmentTests.HelmId),
                new EquippedItem("ringLeft", EquipmentTests.RingId),
            });

            Assert.That(json, Is.EqualTo(
                "{\"version\":1,\"equipped\":[{\"slotId\":\"head\",\"itemId\":\"" + EquipmentTests.HelmId + "\"},"
                + "{\"slotId\":\"ringLeft\",\"itemId\":\"" + EquipmentTests.RingId + "\"}]}"));
            Assert.That(EquipmentSave.ToJson(Array.Empty<EquippedItem>()), Is.EqualTo("{\"version\":1,\"equipped\":[]}"));
        }

        [Test]
        public void SavingAndRestoringGivesTheSameEquipment()
        {
            var equipment = EquipmentTests.Make();
            equipment.Inventory.Add(EquipmentTests.MailId, 1);
            equipment.Inventory.Add(EquipmentTests.RingId, 2);
            equipment.TryEquip(EquipmentTests.MailId, "body");
            equipment.TryEquip(EquipmentTests.RingId, "ringRight");
            equipment.TryEquip(EquipmentTests.RingId, "ringLeft");

            var saved = EquipmentSave.FromJson(EquipmentSave.ToJson(equipment.Equipped), out var problem);
            var restored = EquipmentTests.Make();
            var changes = 0;
            restored.Changed += () => changes++;
            var refused = restored.Restore(saved);

            Assert.That(problem, Is.Null);
            Assert.That(refused, Is.Empty);
            Assert.That(changes, Is.EqualTo(1));
            Assert.That(restored.Equipped, Is.EqualTo(equipment.Equipped));
            Assert.That(restored.Equipped.Count, Is.EqualTo(3));
            Assert.That(restored.Stats.Value("armor"), Is.EqualTo(equipment.Stats.Value("armor")));
            Assert.That(restored.Stats.Value("speed"), Is.EqualTo(equipment.Stats.Value("speed")));
            Assert.That(restored.Stats.Value("attack"), Is.EqualTo(14f));

            // 所持品は所持品の保存から戻るので、装備を戻しても所持品は増えも減りもしない
            Assert.That(restored.Inventory.Stacks, Is.Empty);
        }

        [Test]
        public void ASaveOfTheCurrentVersionIsWrittenBackToTheSameText()
        {
            var saved = "{\"version\":1,\"equipped\":[{\"slotId\":\"head\",\"itemId\":\"" + EquipmentTests.HelmId + "\"},"
                + "{\"slotId\":\"ringLeft\",\"itemId\":\"" + EquipmentTests.RingId + "\"}]}";

            var loaded = EquipmentSave.FromJson(saved, out var problem);

            Assert.That(problem, Is.Null);
            Assert.That(EquipmentSave.ToJson(loaded), Is.EqualTo(saved));
        }

        [Test]
        public void RestoringReplacesWhatWasEquipped()
        {
            var equipment = EquipmentTests.Make();
            equipment.Inventory.Add(EquipmentTests.HelmId, 1);
            equipment.TryEquip(EquipmentTests.HelmId, "head");

            equipment.Restore(new[] { new EquippedItem("ringLeft", EquipmentTests.RingId) });

            Assert.That(equipment.IsEmpty("head"), Is.True);
            Assert.That(equipment.Stats.HasSource("equipment:head"), Is.False);
            Assert.That(equipment.Stats.Value("armor"), Is.EqualTo(0f));
            Assert.That(equipment.Stats.Value("attack"), Is.EqualTo(12f));
        }

        [Test]
        public void RestoringHandsBackWhatNoLongerFits()
        {
            var equipment = EquipmentTests.Make();
            var unknownSlot = new EquippedItem("feet", EquipmentTests.HelmId);
            var wrongSlot = new EquippedItem("body", EquipmentTests.HelmId);
            var notEquipment = new EquippedItem("head", EquipmentTests.PotionId);
            var second = new EquippedItem("head", EquipmentTests.CapId);

            var refused = equipment.Restore(new[]
            {
                unknownSlot,
                wrongSlot,
                notEquipment,
                new EquippedItem("head", EquipmentTests.HelmId),
                second,
            });

            Assert.That(refused, Is.EqualTo(new[] { unknownSlot, wrongSlot, notEquipment, second }));
            Assert.That(equipment.Equipped, Is.EqualTo(new[] { new EquippedItem("head", EquipmentTests.HelmId) }));
            Assert.That(equipment.Stats.Value("armor"), Is.EqualTo(3f));
            Assert.Throws<ArgumentNullException>(() => equipment.Restore(null));
        }

        [Test]
        public void ABrokenSaveIsRefusedWithItsProblem()
        {
            var helm = "\"itemId\":\"" + EquipmentTests.HelmId + "\"";

            AssertRefused(null, "the saved equipment is empty");
            AssertRefused(" ", "the saved equipment is empty");
            AssertRefused("[]", "the saved equipment is not a JSON object");
            AssertRefused("{\"equipped\":[]}", "the saved equipment has an unknown version: the save has no integer 'version'");
            AssertRefused("{\"version\":\"1\",\"equipped\":[]}", "the saved equipment has an unknown version: the save has no integer 'version'");
            AssertRefused(
                "{\"version\":2,\"equipped\":[]}", "the saved equipment has an unknown version: version 2 is newer than the current version 1");
            AssertRefused(
                "{\"version\":0,\"equipped\":[]}", "the saved equipment has an unknown version: version 0 is older than the oldest readable version 1");
            AssertRefused("{\"version\":1}", "the saved equipment has no equipped list");
            AssertRefused("{\"version\":1,\"equipped\":[1]}", "entry 0 of the saved equipment is not a JSON object");
            AssertRefused("{\"version\":1,\"equipped\":[{" + helm + "}]}", "entry 0 of the saved equipment has no slot id");
            AssertRefused("{\"version\":1,\"equipped\":[{\"slotId\":\"head\"}]}", "entry 0 of the saved equipment has no item id");
            AssertRefused(
                "{\"version\":1,\"equipped\":[{\"slotId\":\"head\"," + helm + "},{\"slotId\":\"head\"," + helm + "}]}",
                "the saved equipment fills the slot 'head' twice");

            var badId = EquipmentSave.FromJson("{\"version\":1,\"equipped\":[{\"slotId\":\"head\",\"itemId\":\"helm\"}]}", out var problem);
            Assert.That(badId, Is.Null);
            Assert.That(problem, Does.StartWith("entry 0 of the saved equipment: "));

            var notJson = EquipmentSave.FromJson("{", out problem);
            Assert.That(notJson, Is.Null);
            Assert.That(problem, Does.StartWith("the saved equipment is not valid JSON: "));

            Assert.Throws<ArgumentNullException>(() => EquipmentSave.ToJson(null));
            Assert.Throws<ArgumentException>(() => EquipmentSave.ToJson(new EquippedItem[] { null }));
        }

        private static void AssertRefused(string text, string expected)
        {
            var entries = EquipmentSave.FromJson(text, out var problem);

            Assert.That(entries, Is.Null, text);
            Assert.That(problem, Is.EqualTo(expected), text);
        }
    }
}
