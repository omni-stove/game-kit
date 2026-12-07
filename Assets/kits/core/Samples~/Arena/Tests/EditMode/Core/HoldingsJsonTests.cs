using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Samples.Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class HoldingsJsonTests
    {
        private const string _saveSource = "arena-parts";
        private const string _starterSource = "starter.json";
        private const string _nimble = "6f1d2a10-9c3e-4b7a-8e21-0a5c7d3b9e02";
        private const string _sturdy = "6f1d2a10-9c3e-4b7a-8e21-0a5c7d3b9e01";
        private const string _needle = "6f1d2a10-9c3e-4b7a-8e21-0a5c7d3b9e05";
        private const string _unknown = "00000000-0000-4000-8000-000000000000";
        private const string _noneEquipped = "{ \"version\": 1, \"equipped\": [] }";
        private const string _nimbleFrame = "{ \"version\": 1, \"equipped\": [ { \"slotId\": \"frame\", \"itemId\": \"" + _nimble + "\" } ] }";

        [Test]
        public void WrittenAndReadBackTheHoldingsAreTheSame()
        {
            var owned = Holdings.Starter.WithItem(Armory.GlideLegsId).Equip(Armory.FrameSlotId, Armory.NimbleFrameId);

            var text = HoldingsJson.Write(owned);
            var read = HoldingsJson.Read(text, _saveSource, Armory.Default);

            Assert.That(read.SameAs(owned), Is.True);
            Assert.That(read.Carried, Is.EqualTo(owned.Carried));
            Assert.That(text, Does.Contain("\"version\": 3"));
            Assert.That(text, Does.Contain("\"equipment\": " + EquipmentSave.ToJson(owned.Equipped)));
            Assert.That(HoldingsJson.CanRead(text, Armory.Default), Is.True);
        }

        [Test]
        public void TheEquippedPartsAreSavedAsTheCoreEquipmentSave()
        {
            var owned = Holdings.Starter.Equip(Armory.FrameSlotId, Armory.NimbleFrameId);
            var root = ServerDataJson.ParseDocument(HoldingsJson.Write(owned), _saveSource, "test");
            var equipment = root.Members.Find(m => m.Key == HoldingsJson.EquipmentItem).Value;
            Assert.That(equipment, Is.Not.Null);

            var equipped = EquipmentSave.FromJson(JsonWriter.NodeText(equipment), out var problem);

            Assert.That(problem, Is.Null);
            Assert.That(equipped, Has.Count.EqualTo(owned.Equipped.Count));
            for (var i = 0; i < owned.Equipped.Count; i++)
            {
                Assert.That(equipped[i].SlotId, Is.EqualTo(owned.Equipped[i].SlotId));
                Assert.That(equipped[i].ItemId, Is.EqualTo(owned.Equipped[i].ItemId));
            }
        }

        [Test]
        public void ASaveOfTheSecondVersionIsStillReadAndWrittenBackInTheCurrentOne()
        {
            var old = "{ \"version\": 2, \"items\": [\"" + _sturdy + "\"], \"equipped\": [ { \"slotId\": \"frame\", \"itemId\": \"" + _nimble + "\" } ] }";

            var read = HoldingsJson.Read(old, _saveSource, Armory.Default);

            Assert.That(read.Carried, Is.EqualTo(new[] { _sturdy }));
            Assert.That(read.ItemIn(Armory.FrameSlotId), Is.EqualTo(_nimble));
            Assert.That(HoldingsJson.CanRead(old, Armory.Default), Is.True);
            var again = HoldingsJson.Read(HoldingsJson.Write(read), _saveSource, Armory.Default);
            Assert.That(again.SameAs(read), Is.True);
            Assert.That(HoldingsJson.Write(read), Does.Contain("\"version\": 3"));
        }

        [Test]
        public void SavedThroughTheBundleAndLoadedBackTheHoldingsAreTheSame()
        {
            var storage = new MemoryStorage();
            var logs = new List<string>();
            var saves = HoldingsJson.OpenSaves(storage, BackupSaveSpec.Default, Armory.Default, logs.Add);

            HoldingsJson.Save(saves, Holdings.Starter);

            Assert.That(storage.Files.ContainsKey(HoldingsJson.DefaultSlot), Is.True);
            Assert.That(HoldingsJson.TryLoad(saves, Armory.Default, out var loaded), Is.True);
            Assert.That(loaded.SameAs(Holdings.Starter), Is.True);
            Assert.That(logs, Is.Empty);
            Assert.That(HoldingsJson.TryLoad(HoldingsJson.OpenSaves(new MemoryStorage(), BackupSaveSpec.Default, Armory.Default, _ => { }), Armory.Default, out var none), Is.False);
            Assert.That(none, Is.Null);
        }

        [Test]
        public void ASaveOfTheFirstVersionIsNotRead()
        {
            var old = "{ \"version\": 1, \"parts\": [\"frame.nimble\"], \"loadout\": { \"frame\": \"frame.nimble\" } }";

            var e = Assert.Throws<FormatException>(() => HoldingsJson.Read(old, _saveSource, Armory.Default));

            Assert.That(((ServerDataJsonException)e.InnerException).Item, Is.EqualTo("version"));
            Assert.That(HoldingsJson.CanRead(old, Armory.Default), Is.False);
        }

        [TestCase("{ \"items\": [], \"equipment\": " + _noneEquipped + " }", "version")]
        [TestCase("{ \"version\": 4, \"items\": [], \"equipment\": " + _noneEquipped + " }", "version")]
        [TestCase("{ \"version\": 3, \"equipment\": " + _noneEquipped + " }", "items")]
        [TestCase("{ \"version\": 3, \"items\": [] }", "equipment")]
        [TestCase("{ \"version\": 3, \"items\": [], \"equipped\": [] }", "equipped")]
        [TestCase("{ \"version\": 3, \"items\": [], \"equipment\": [] }", "equipment")]
        [TestCase("{ \"version\": 3, \"items\": [], \"equipment\": { \"version\": 2, \"equipped\": [] } }", "equipment")]
        [TestCase("{ \"version\": 3, \"items\": [], \"equipment\": { \"version\": 1, \"equipped\": [], \"money\": 1 } }", "equipment.money")]
        [TestCase("{ \"version\": 3, \"items\": [], \"equipment\": { \"version\": 1, \"equipped\": [ { \"slotId\": \"frame\" } ] } }", "equipment")]
        [TestCase("{ \"version\": 3, \"items\": [\"" + _unknown + "\"], \"equipment\": " + _noneEquipped + " }", "items[0]")]
        [TestCase("{ \"version\": 3, \"items\": [\"" + _nimble + "\"], \"equipment\": " + _nimbleFrame + " }", "items")]
        [TestCase(
            "{ \"version\": 3, \"items\": [], \"equipment\": { \"version\": 1, \"equipped\": [ { \"slotId\": \"legs\", \"itemId\": \"" + _nimble + "\" } ] } }",
            "equipment.equipped[0]")]
        [TestCase("{ \"version\": 3, \"items\": [], \"equipment\": " + _noneEquipped + ", \"money\": 1 }", "money")]
        [TestCase("{ \"items\": [], \"equipped\": [] }", "version")]
        [TestCase("{ \"version\": 2, \"equipped\": [] }", "items")]
        [TestCase("{ \"version\": 2, \"items\": [] }", "equipped")]
        [TestCase("{ \"version\": 2, \"items\": [\"" + _unknown + "\"], \"equipped\": [] }", "items[0]")]
        [TestCase("{ \"version\": 2, \"items\": [\"" + _nimble + "\", \"" + _nimble + "\"], \"equipped\": [] }", "items")]
        [TestCase("{ \"version\": 2, \"items\": [\"" + _nimble + "\"], \"equipped\": [ { \"slotId\": \"frame\", \"itemId\": \"" + _nimble + "\" } ] }", "items")]
        [TestCase("{ \"version\": 2, \"items\": [], \"equipped\": [ { \"slotId\": \"legs\", \"itemId\": \"" + _nimble + "\" } ] }", "equipped[0]")]
        [TestCase("{ \"version\": 2, \"items\": [], \"equipped\": [ { \"slotId\": \"frame\" } ] }", "equipped[0].itemId")]
        [TestCase("{ \"version\": 2, \"items\": [], \"equipped\": [], \"money\": 1 }", "money")]
        public void ASaveThatDoesNotFitNamesTheItem(string json, string item)
        {
            var e = Assert.Throws<FormatException>(() => HoldingsJson.Read(json, _saveSource, Armory.Default));

            Assert.That(e.InnerException, Is.InstanceOf<ServerDataJsonException>());
            Assert.That(((ServerDataJsonException)e.InnerException).Item, Is.EqualTo(item));
            Assert.That(HoldingsJson.CanRead(json, Armory.Default), Is.False);
        }

        [TestCase("{")]
        [TestCase("[]")]
        [TestCase("")]
        public void ASaveThatIsNotAnObjectIsRefused(string json)
        {
            Assert.Throws<FormatException>(() => HoldingsJson.Read(json, _saveSource, Armory.Default));
            Assert.That(HoldingsJson.CanRead(json, Armory.Default), Is.False);
        }

        [Test]
        public void ASaveHoldingAPartTheTableNoLongerHasFallsBackToTheGenerationBefore()
        {
            var storage = new MemoryStorage();
            var logs = new List<string>();
            var saves = HoldingsJson.OpenSaves(storage, BackupSaveSpec.Default, Armory.Default, logs.Add);
            HoldingsJson.Save(saves, Holdings.Starter);
            HoldingsJson.Save(saves, Holdings.Starter.WithItem(Armory.GlideLegsId));

            storage.Files[HoldingsJson.DefaultSlot] = storage.Files[HoldingsJson.DefaultSlot].Replace(Armory.GlideLegsId, _unknown);

            Assert.That(HoldingsJson.TryLoad(saves, Armory.Default, out var loaded), Is.True);
            Assert.That(loaded.SameAs(Holdings.Starter), Is.True);
            Assert.That(logs, Is.Not.Empty);
        }

        [Test]
        public void TheStarterIsReadAndItemsLeftOutAreTheBuiltIn()
        {
            var written = HoldingsJson.ParseStarter(
                "{ \"items\": [\"" + _sturdy + "\"], \"equipped\": [ { \"slotId\": \"frame\", \"itemId\": \"" + _nimble + "\" } ] }", _starterSource, Armory.Default);
            var leftOut = HoldingsJson.ParseStarter("{}", _starterSource, Armory.Default);
            var onlyItems = HoldingsJson.ParseStarter("{ \"items\": [] }", _starterSource, Armory.Default);

            Assert.That(written.ItemIn(Armory.FrameSlotId), Is.EqualTo(Armory.NimbleFrameId));
            Assert.That(written.Equipped, Has.Count.EqualTo(1));
            Assert.That(leftOut.SameAs(Holdings.Starter), Is.True);
            Assert.That(onlyItems.Carried, Is.Empty);
            Assert.That(onlyItems.Equipped, Is.EqualTo(Holdings.Starter.Equipped));
        }

        [Test]
        public void TheBuiltInStarterThatDoesNotFitTheTableAsksForBothItems()
        {
            var gunOnly = ArmoryJson.Parse(
                "{ \"slots\": [ { \"id\": \"gun\" } ], \"fireSlots\": [\"gun\"], \"items\": [ { \"id\": \"" + _needle + "\", \"slots\": [\"gun\"], \"shot\": { \"kind\": \"straight\" } } ] }",
                "parts.json");

            var e = Assert.Throws<TuningJsonException>(() => HoldingsJson.ParseStarter("{}", _starterSource, gunOnly));

            Assert.That(e.Item, Is.Null);
            Assert.That(e.Message, Does.Contain("write items and equipped"));
            Assert.That(
                HoldingsJson.ParseStarter("{ \"items\": [], \"equipped\": [ { \"slotId\": \"gun\", \"itemId\": \"" + _needle + "\" } ] }", _starterSource, gunOnly).ItemIn("gun"),
                Is.EqualTo(_needle));
        }

        [TestCase("{ \"items\": [\"" + _unknown + "\"] }", "items[0]")]
        [TestCase("{ \"items\": 1 }", "items")]
        [TestCase("{ \"equipped\": [ { \"slotId\": \"arm\", \"itemId\": \"" + _nimble + "\" } ] }", "equipped[0]")]
        [TestCase("{ \"items\": [\"" + _nimble + "\"], \"equipped\": [ { \"slotId\": \"frame\", \"itemId\": \"" + _nimble + "\" } ] }", "items")]
        [TestCase("{ \"parts\": [] }", "parts")]
        public void AStarterThatDoesNotFitNamesTheItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => HoldingsJson.ParseStarter(json, _starterSource, Armory.Default));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_starterSource));
        }

        [Test]
        public void MissingArgumentsAreRefused()
        {
            var saves = HoldingsJson.OpenSaves(new MemoryStorage(), BackupSaveSpec.Default, Armory.Default, _ => { });

            Assert.Throws<ArgumentNullException>(() => HoldingsJson.Write(null));
            Assert.Throws<ArgumentNullException>(() => HoldingsJson.Read(null, _saveSource, Armory.Default));
            Assert.Throws<ArgumentNullException>(() => HoldingsJson.Read("{}", _saveSource, null));
            Assert.Throws<ArgumentNullException>(() => HoldingsJson.ParseStarter("{}", _starterSource, null));
            Assert.Throws<ArgumentNullException>(() => HoldingsJson.OpenSaves(new MemoryStorage(), BackupSaveSpec.Default, null, _ => { }));
            Assert.Throws<ArgumentNullException>(() => HoldingsJson.Save(null, Holdings.Starter));
            Assert.Throws<ArgumentNullException>(() => HoldingsJson.TryLoad(null, Armory.Default, out _));
            Assert.Throws<ArgumentNullException>(() => HoldingsJson.TryLoad(saves, null, out _));
            Assert.That(HoldingsJson.CanRead(null, Armory.Default), Is.False);
        }
    }
}
