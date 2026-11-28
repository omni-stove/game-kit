using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CampaignSaveLookupTests
    {
        private static readonly string[] _rifle = { "rifle" };

        [Test]
        public void ReadsTheMissionSlot()
        {
            var storage = new Storage();
            storage.Slots[CampaignSaveSlots.For("Campaign02")] = Save("Campaign02", "area-a").ToJson();

            Assert.That(CampaignSaveLookup.TryReadResumable(storage, "Campaign02", TestSavePart.Format, out var save, out var problem), Is.True);

            Assert.That(save.CheckpointId, Is.EqualTo("area-a"));
            Assert.That(save.Part.Items, Is.EqualTo(_rifle));
            Assert.That(problem, Is.Null);
        }

        [Test]
        public void ReadsASaveOfThePreviousVersion()
        {
            var storage = new Storage();
            storage.Slots[CampaignSaveSlots.For("Campaign01")] =
                "{\"version\":2,\"missionId\":\"Campaign01\",\"checkpointId\":\"start\",\"health\":100,\"items\":[\"rifle\"],"
                + "\"objectives\":[{\"id\":\"reach\",\"state\":\"active\",\"count\":0}]}";

            Assert.That(CampaignSaveLookup.TryReadResumable(storage, "Campaign01", TestSavePart.Format, out var save, out var problem), Is.True);

            Assert.That(save.CheckpointId, Is.EqualTo("start"));
            Assert.That(save.Part.ReadVersion, Is.EqualTo(2));
            Assert.That(problem, Is.Null);
        }

        [Test]
        public void NoSaveIsNotAProblem()
        {
            Assert.That(CampaignSaveLookup.TryReadResumable(new Storage(), "Campaign02", TestSavePart.Format, out var save, out var problem), Is.False);

            Assert.That(save, Is.Null);
            Assert.That(problem, Is.Null);
        }

        [Test]
        public void TheOldSharedSlotIsNotRead()
        {
            var storage = new Storage();
            storage.Slots["campaign"] = Save("Campaign01", "start").ToJson();

            Assert.That(CampaignSaveLookup.TryReadResumable(storage, "Campaign01", TestSavePart.Format, out var save, out var problem), Is.False);
            Assert.That(save, Is.Null);
            Assert.That(problem, Is.Null);
        }

        [Test]
        public void BrokenOrForeignSavesCannotBeResumed()
        {
            var storage = new Storage();
            storage.Slots[CampaignSaveSlots.For("Campaign01")] = "{ not json";
            storage.Slots[CampaignSaveSlots.For("Campaign02")] = Save("Campaign01", "start").ToJson();

            Assert.That(CampaignSaveLookup.TryReadResumable(storage, "Campaign01", TestSavePart.Format, out var broken, out var brokenProblem), Is.False);
            Assert.That(broken, Is.Null);
            Assert.That(brokenProblem, Does.Contain("broken"));

            Assert.That(CampaignSaveLookup.TryReadResumable(storage, "Campaign02", TestSavePart.Format, out _, out var foreignProblem), Is.False);
            Assert.That(foreignProblem, Does.Contain("Campaign01"));
        }

        [Test]
        public void ASaveWhosePartIsBrokenCannotBeResumed()
        {
            var storage = new Storage();
            storage.Slots[CampaignSaveSlots.For("Campaign01")] = Save("Campaign01", "start").ToJson().Replace("\"items\"", "\"weapons\"", StringComparison.Ordinal);

            Assert.That(CampaignSaveLookup.TryReadResumable(storage, "Campaign01", TestSavePart.Format, out var save, out var problem), Is.False);
            Assert.That(save, Is.Null);
            Assert.That(problem, Does.Contain("broken"));
        }

        [Test]
        public void DeleteRemovesOnlyTheMissionSlot()
        {
            var storage = new Storage();
            storage.Slots[CampaignSaveSlots.For("Campaign01")] = "a";
            storage.Slots[CampaignSaveSlots.For("Campaign02")] = "b";

            CampaignSaveLookup.Delete(storage, "Campaign02");
            Assert.That(storage.Slots.Keys, Is.EquivalentTo(new[] { CampaignSaveSlots.For("Campaign01") }));

            CampaignSaveLookup.Delete(storage, "Campaign01");
            Assert.That(storage.Slots, Is.Empty);

            Assert.DoesNotThrow(() => CampaignSaveLookup.Delete(storage, "Campaign01"), "deleting nothing is fine");
        }

        [Test]
        public void DeleteFailuresAreThrown()
        {
            var storage = new Storage { FailDeletes = true };

            Assert.Throws<IOException>(() => CampaignSaveLookup.Delete(storage, "Campaign01"));
        }

        [Test]
        public void RejectsBadArguments()
        {
            Assert.Throws<ArgumentNullException>(() => CampaignSaveLookup.TryReadResumable(null, "Campaign01", TestSavePart.Format, out _, out _));
            Assert.Throws<ArgumentNullException>(() => CampaignSaveLookup.TryReadResumable<TestSavePart>(new Storage(), "Campaign01", null, out _, out _));
            Assert.Throws<ArgumentException>(() => CampaignSaveLookup.TryReadResumable(new Storage(), "../x", TestSavePart.Format, out _, out _));
            Assert.Throws<ArgumentNullException>(() => CampaignSaveLookup.Delete(null, "Campaign01"));
            Assert.Throws<ArgumentException>(() => CampaignSaveLookup.Delete(new Storage(), ""));
        }

        private static CampaignSave<TestSavePart> Save(string missionId, string checkpointId)
        {
            return new CampaignSave<TestSavePart>(
                missionId,
                checkpointId,
                100,
                new[] { new ObjectiveProgress("reach", ObjectiveState.Active, 0) },
                TestSavePart.Of("rifle"));
        }

        private sealed class Storage : ISaveStorage
        {
            public readonly Dictionary<string, string> Slots = new Dictionary<string, string>(StringComparer.Ordinal);

            public bool FailDeletes { get; set; }

            public bool TryRead(string slot, out string text)
            {
                return Slots.TryGetValue(slot, out text);
            }

            public void Write(string slot, string text)
            {
                Slots[slot] = text;
            }

            public void Delete(string slot)
            {
                if (FailDeletes)
                {
                    throw new IOException("disk is read-only");
                }

                Slots.Remove(slot);
            }
        }
    }
}
