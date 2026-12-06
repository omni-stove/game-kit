using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Arena.Core.Tests
{
    public sealed class OwnedPartsJsonTests
    {
        private const string _source = "arena-parts";

        private const string _starterSource = "starter.json";

        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly string[] _writtenStarterIds = { "frame.nimble", "legs.glide", "gun.needle", "bomb.lob", "pod.drifter" };

        private const string _allParts =
            "[ \"frame.sturdy\", \"frame.nimble\", \"legs.spring\", \"legs.glide\", \"gun.needle\", \"bomb.lob\", \"pod.drifter\" ]";

        private const string _bastion =
            "{ \"frame\": \"frame.sturdy\", \"legs\": \"legs.spring\", \"gun\": \"gun.needle\", \"bomb\": \"bomb.lob\", \"pod\": \"pod.drifter\" }";

        [Test]
        public void WrittenAndReadBackTheOwnedPartsAndTheLoadoutAreTheSame()
        {
            var owned = Swift();

            var read = OwnedPartsJson.Read(OwnedPartsJson.Write(owned), _source, PartCatalog.Default);

            AssertSame(read, owned);
        }

        [Test]
        public void TheWrittenSaveCarriesTheVersion()
        {
            var text = OwnedPartsJson.Write(OwnedParts.Starter);

            Assert.That(text, Does.Contain("\"version\": 1"));
            Assert.That(OwnedPartsJson.CanRead(text, PartCatalog.Default), Is.True);
        }

        [Test]
        public void SavedThroughTheBundleAndLoadedBackTheOwnedPartsAndTheLoadoutAreTheSame()
        {
            var storage = new MemoryStorage();
            var logs = new List<string>();
            var saves = OwnedPartsJson.OpenSaves(storage, BackupSaveSpec.Default, PartCatalog.Default, logs.Add);
            var owned = Swift();

            OwnedPartsJson.Save(saves, owned);

            Assert.That(storage.Files.ContainsKey(OwnedPartsJson.DefaultSlot), Is.True);
            Assert.That(OwnedPartsJson.TryLoad(saves, PartCatalog.Default, out var loaded), Is.True);
            AssertSame(loaded, owned);
            Assert.That(logs, Is.Empty);
        }

        [Test]
        public void AnotherSlotKeepsItsOwnParts()
        {
            var saves = OwnedPartsJson.OpenSaves(new MemoryStorage(), BackupSaveSpec.Default, PartCatalog.Default, _ => { });

            OwnedPartsJson.Save(saves, OwnedParts.Starter);
            OwnedPartsJson.Save(saves, Swift(), "arena-parts-2");

            Assert.That(OwnedPartsJson.TryLoad(saves, PartCatalog.Default, out var first), Is.True);
            Assert.That(OwnedPartsJson.TryLoad(saves, PartCatalog.Default, out var second, "arena-parts-2"), Is.True);
            AssertSame(first, OwnedParts.Starter);
            AssertSame(second, Swift());
        }

        [Test]
        public void NoSaveLoadsNothing()
        {
            var saves = OwnedPartsJson.OpenSaves(new MemoryStorage(), BackupSaveSpec.Default, PartCatalog.Default, _ => { });

            Assert.That(OwnedPartsJson.TryLoad(saves, PartCatalog.Default, out var owned), Is.False);
            Assert.That(owned, Is.Null);
        }

        [Test]
        public void ABrokenSaveIsLoadedFromThePreviousGeneration()
        {
            var storage = new MemoryStorage();
            var logs = new List<string>();
            var saves = OwnedPartsJson.OpenSaves(storage, BackupSaveSpec.Default, PartCatalog.Default, logs.Add);
            OwnedPartsJson.Save(saves, OwnedParts.Starter);
            OwnedPartsJson.Save(saves, Swift());

            storage.Files[OwnedPartsJson.DefaultSlot] = "{";

            Assert.That(OwnedPartsJson.TryLoad(saves, PartCatalog.Default, out var loaded), Is.True);
            AssertSame(loaded, OwnedParts.Starter);
            Assert.That(logs, Is.Not.Empty);
        }

        [Test]
        public void ASaveWithAPartGoneFromThePartsIsNotLoaded()
        {
            var storage = new MemoryStorage();
            OwnedPartsJson.Save(OwnedPartsJson.OpenSaves(storage, BackupSaveSpec.Default, PartCatalog.Default, _ => { }), Swift());
            var fewer = new PartCatalog(new[]
            {
                PartCatalog.Default.Find(PartCatalog.SturdyFrameId),
                PartCatalog.Default.Find(PartCatalog.SpringLegsId),
                PartCatalog.Default.Find(PartCatalog.NeedleGunId),
                PartCatalog.Default.Find(PartCatalog.LobBombId),
                PartCatalog.Default.Find(PartCatalog.DrifterPodId),
            });
            var saves = OwnedPartsJson.OpenSaves(storage, BackupSaveSpec.Default, fewer, _ => { });

            Assert.That(OwnedPartsJson.TryLoad(saves, fewer, out var owned), Is.False);
            Assert.That(owned, Is.Null);
        }

        [TestCase("{ \"parts\": " + _allParts + ", \"loadout\": " + _bastion + " }", "version")]
        [TestCase("{ \"version\": 2, \"parts\": " + _allParts + ", \"loadout\": " + _bastion + " }", "version")]
        [TestCase("{ \"version\": \"1\", \"parts\": " + _allParts + ", \"loadout\": " + _bastion + " }", "version")]
        [TestCase("{ \"version\": 1, \"loadout\": " + _bastion + " }", "parts")]
        [TestCase("{ \"version\": 1, \"parts\": " + _allParts + " }", "loadout")]
        [TestCase("{ \"version\": 1, \"parts\": " + _allParts + ", \"loadout\": " + _bastion + ", \"money\": 1 }", "money")]
        [TestCase("{ \"version\": 1, \"parts\": \"frame.sturdy\", \"loadout\": " + _bastion + " }", "parts")]
        [TestCase("{ \"version\": 1, \"parts\": [ \"frame.none\" ], \"loadout\": " + _bastion + " }", "parts[0]")]
        [TestCase("{ \"version\": 1, \"parts\": [ \"\" ], \"loadout\": " + _bastion + " }", "parts[0]")]
        [TestCase("{ \"version\": 1, \"parts\": [ 1 ], \"loadout\": " + _bastion + " }", "parts[0]")]
        [TestCase("{ \"version\": 1, \"parts\": [ \"frame.sturdy\", \"frame.sturdy\" ], \"loadout\": " + _bastion + " }", "parts[1]")]
        [TestCase("{ \"version\": 1, \"parts\": [ \"frame.sturdy\", \"legs.spring\", \"gun.needle\", \"bomb.lob\", \"pod.drifter\" ], "
            + "\"loadout\": { \"frame\": \"frame.sturdy\", \"legs\": \"legs.glide\", \"gun\": \"gun.needle\", \"bomb\": \"bomb.lob\", \"pod\": \"pod.drifter\" } }",
            "loadout.legs")]
        [TestCase("{ \"version\": 1, \"parts\": " + _allParts
            + ", \"loadout\": { \"frame\": \"frame.sturdy\", \"legs\": \"legs.spring\", \"gun\": \"gun.needle\", \"bomb\": \"bomb.lob\" } }",
            "loadout.pod")]
        [TestCase("{ \"version\": 1, \"parts\": " + _allParts
            + ", \"loadout\": { \"frame\": \"frame.sturdy\", \"legs\": \"legs.spring\", \"gun\": \"bomb.lob\", \"bomb\": \"bomb.lob\", \"pod\": \"pod.drifter\" } }",
            "loadout.gun")]
        [TestCase("{ \"version\": 1, \"parts\": " + _allParts + ", \"loadout\": { \"arm\": \"x\" } }", "loadout.arm")]
        public void ASaveThatDoesNotFitNamesTheItem(string json, string item)
        {
            var e = Assert.Throws<FormatException>(() => OwnedPartsJson.Read(json, _source, PartCatalog.Default));

            Assert.That(e.InnerException, Is.InstanceOf<ServerDataJsonException>());
            Assert.That(((ServerDataJsonException)e.InnerException).Item, Is.EqualTo(item));
            Assert.That(e.Message, Does.Contain(_source));
            Assert.That(OwnedPartsJson.CanRead(json, PartCatalog.Default), Is.False);
        }

        [TestCase("{")]
        [TestCase("[]")]
        [TestCase("")]
        public void ASaveThatIsNotAnObjectIsRefused(string json)
        {
            Assert.Throws<FormatException>(() => OwnedPartsJson.Read(json, _source, PartCatalog.Default));
            Assert.That(OwnedPartsJson.CanRead(json, PartCatalog.Default), Is.False);
        }

        [Test]
        public void MissingArgumentsAreRefused()
        {
            var saves = OwnedPartsJson.OpenSaves(new MemoryStorage(), BackupSaveSpec.Default, PartCatalog.Default, _ => { });

            Assert.Throws<ArgumentNullException>(() => OwnedPartsJson.Write(null));
            Assert.Throws<ArgumentNullException>(() => OwnedPartsJson.Read(null, _source, PartCatalog.Default));
            Assert.Throws<ArgumentNullException>(() => OwnedPartsJson.Read("{}", _source, null));
            Assert.Throws<ArgumentNullException>(() => OwnedPartsJson.ParseStarter("{}", _starterSource, null));
            Assert.Throws<ArgumentNullException>(() => OwnedPartsJson.OpenSaves(new MemoryStorage(), BackupSaveSpec.Default, null, _ => { }));
            Assert.Throws<ArgumentNullException>(() => OwnedPartsJson.Save(null, OwnedParts.Starter));
            Assert.Throws<ArgumentNullException>(() => OwnedPartsJson.Save(saves, null));
            Assert.Throws<ArgumentNullException>(() => OwnedPartsJson.TryLoad(null, PartCatalog.Default, out _));
            Assert.Throws<ArgumentNullException>(() => OwnedPartsJson.TryLoad(saves, null, out _));
            Assert.Throws<ArgumentException>(() => OwnedPartsJson.Save(saves, OwnedParts.Starter, "arena.parts"));
            Assert.That(OwnedPartsJson.CanRead(null, PartCatalog.Default), Is.False);
        }

        [Test]
        public void AStarterLeftEmptyIsTheBuiltInStarter()
        {
            var starter = OwnedPartsJson.ParseStarter("{}", _starterSource, PartCatalog.Default);

            AssertSame(starter, OwnedParts.Starter);
        }

        [Test]
        public void AWrittenStarterIsRead()
        {
            var json = "{ \"parts\": [ \"frame.nimble\", \"legs.glide\", \"gun.needle\", \"bomb.lob\", \"pod.drifter\" ], "
                + "\"loadout\": { \"frame\": \"frame.nimble\", \"legs\": \"legs.glide\", \"gun\": \"gun.needle\", \"bomb\": \"bomb.lob\", \"pod\": \"pod.drifter\" } }";

            var starter = OwnedPartsJson.ParseStarter(json, _starterSource, PartCatalog.Default);

            Assert.That(starter.PartIds, Is.EqualTo(_writtenStarterIds));
            Assert.That(starter.Loadout.Frame, Is.EqualTo(PartCatalog.NimbleFrameId));
            Assert.That(starter.Loadout.Legs, Is.EqualTo(PartCatalog.GlideLegsId));
        }

        [Test]
        public void AStarterWithOnlyMorePartsKeepsTheBuiltInLoadout()
        {
            var starter = OwnedPartsJson.ParseStarter("{ \"parts\": " + _allParts + " }", _starterSource, PartCatalog.Default);

            Assert.That(starter.PartIds, Has.Count.EqualTo(7));
            Assert.That(starter.Loadout.Legs, Is.EqualTo(OwnedParts.Starter.Loadout.Legs));
        }

        [TestCase("{ \"version\": 1 }", "version")]
        [TestCase("{ \"parts\": [ \"frame.none\" ] }", "parts[0]")]
        [TestCase("{ \"parts\": [ \"frame.sturdy\", \"frame.sturdy\" ] }", "parts[1]")]
        [TestCase("{ \"loadout\": { \"frame\": \"frame.sturdy\", \"legs\": \"legs.glide\", \"gun\": \"gun.needle\", \"bomb\": \"bomb.lob\", \"pod\": \"pod.drifter\" } }",
            "loadout.legs")]
        [TestCase("{ \"loadout\": { \"frame\": \"frame.sturdy\" } }", "loadout.legs")]
        [TestCase("{ \"loadout\": 1 }", "loadout")]
        public void AStarterThatDoesNotFitNamesTheItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => OwnedPartsJson.ParseStarter(json, _starterSource, PartCatalog.Default));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_starterSource));
        }

        [Test]
        public void TheBuiltInStarterNeedsTheBuiltInParts()
        {
            var e = Assert.Throws<TuningJsonException>(
                () => OwnedPartsJson.ParseStarter("{}", _starterSource, new PartCatalog(Array.Empty<PartSpec>())));

            Assert.That(e.Item, Is.Null);
            Assert.That(e.Message, Does.Contain("write parts"));
        }

        [Test]
        public void WrittenPartsWithoutTheBuiltInLoadoutAskForTheLoadout()
        {
            var json = "{ \"parts\": [ \"frame.nimble\", \"legs.glide\", \"gun.needle\", \"bomb.lob\", \"pod.drifter\" ] }";

            var e = Assert.Throws<TuningJsonException>(() => OwnedPartsJson.ParseStarter(json, _starterSource, PartCatalog.Default));

            Assert.That(e.Item, Is.Null);
            Assert.That(e.Message, Does.Contain("write loadout"));
        }

        private static OwnedParts Swift()
        {
            return new OwnedParts(
                new[] { PartCatalog.GlideLegsId, PartCatalog.NimbleFrameId, PartCatalog.NeedleGunId, PartCatalog.LobBombId, PartCatalog.DrifterPodId, PartCatalog.SturdyFrameId },
                new Loadout(PartCatalog.NimbleFrameId, PartCatalog.GlideLegsId, PartCatalog.NeedleGunId, PartCatalog.LobBombId, PartCatalog.DrifterPodId));
        }

        private static void AssertSame(OwnedParts actual, OwnedParts expected)
        {
            Assert.That(actual.PartIds, Is.EqualTo(expected.PartIds));
            foreach (var slot in PartSlots.All)
            {
                Assert.That(actual.Loadout.IdOf(slot), Is.EqualTo(expected.Loadout.IdOf(slot)), slot.ToString());
            }
        }
    }
}
