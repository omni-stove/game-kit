using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using Shooter.Core;
using Shooter.Runtime;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shooter.Tests.EditMode
{
    public sealed class CampaignSaveFilesTests
    {
        private const string RifleId = "6c1f3b2a-8d4e-4f7a-9b0c-2e5d7a1f4c83";

        [TestCase("campaign-Campaign01", true, false, false)]
        [TestCase("campaign-Campaign01.info", false, true, false)]
        [TestCase("campaign-Campaign01.world", false, false, true)]
        [TestCase("campaign-Campaign01-backup1", false, false, false)]
        [TestCase("campaign-Campaign01.world-backup2", false, false, false)]
        [TestCase("campaign-Campaign01-backup1.info", false, false, false)]
        [TestCase("profile", false, false, false)]
        [TestCase("profile.info", false, false, false)]
        [TestCase(null, false, false, false)]
        public void TheSlotsOfACampaignSaveAreToldApart(string slot, bool body, bool info, bool world)
        {
            Assert.That(CampaignSaveFiles.IsBodySlot(slot), Is.EqualTo(body));
            Assert.That(CampaignSaveFiles.IsInfoSlot(slot), Is.EqualTo(info));
            Assert.That(CampaignSaveFiles.IsWorldStateSlot(slot), Is.EqualTo(world));
        }

        [Test]
        public void OnlyACampaignSaveCountsAsReadableForTheBackups()
        {
            var save = new CampaignSave<CampaignLoadout>(
                "Campaign01",
                "start",
                100,
                new[] { new ObjectiveProgress("reach", ObjectiveState.Active, 0) },
                new CampaignLoadout(new[] { new WeaponAmmo(RifleId, 10, 20) }, RifleId));

            Assert.That(CampaignSaveFiles.CanReadBody(save.ToJson()), Is.True);
            Assert.That(CampaignSaveFiles.CanReadBody("{ broken"), Is.False);
            Assert.That(CampaignSaveFiles.CanReadBody("{\"version\":999}"), Is.False);
            Assert.That(CampaignSaveFiles.CanReadBody(null), Is.False);
        }

        [Test]
        public void TheMenuAndTheRunnerShareOneBundleOverTheGivenStorage()
        {
            var storage = new MemoryStorage();
            var bundle = CampaignSaveFiles.Open(storage);

            Assert.That(bundle.Inner, Is.SameAs(storage));
            Assert.That(bundle.Spec.Generations, Is.EqualTo(CampaignSaveFiles.LoadedBackupSpec.Generations));
            Assert.Throws<ArgumentNullException>(() => CampaignSaveFiles.Open(null));
        }

        [Test]
        public void TheBundledBackupFileHoldsTheDefaults()
        {
            var asset = Resources.Load<TextAsset>(BackupSaveJson.ResourcePath);
            Assert.That(asset, Is.Not.Null, "the kit ships Resources/Tuning/save-backup.json");

            var spec = BackupSaveJson.Parse(asset.text, "Resources/Tuning/save-backup.json");

            Assert.That(spec.Generations, Is.EqualTo(BackupSaveSpec.DefaultGenerations));
            Assert.That(CampaignSaveFiles.LoadBackupSpec().Generations, Is.EqualTo(BackupSaveSpec.DefaultGenerations));
        }

        [Test]
        public void ABrokenBackupFileFallsBackToTheDefaults()
        {
            LogAssert.Expect(LogType.Error, new Regex(@"^\[Save\] .*generations.*; using the built-in defaults$"));

            var spec = CampaignSaveFiles.ReadBackupSpec("{\"generations\": 0}", "save-backup");

            Assert.That(spec.Generations, Is.EqualTo(BackupSaveSpec.DefaultGenerations));
            Assert.That(CampaignSaveFiles.ReadBackupSpec(null, "missing").Generations, Is.EqualTo(BackupSaveSpec.DefaultGenerations));
        }

        [Test]
        public void TheMissionReadsItsAutosavePolicy()
        {
            var definition = ScriptableObject.CreateInstance<MissionDefinition>();
            try
            {
                definition.name = "Mission";
                Assert.That(definition.HasAutosave, Is.False);
                Assert.That(definition.ReadAutosave(), Is.Null);

                definition.Autosave = "{\"intervalSeconds\": 90, \"minGapSeconds\": 20, \"blockingReasons\": [\"combat\", \"cutscene\"]}";
                var spec = definition.ReadAutosave();

                Assert.That(spec.IntervalSeconds, Is.EqualTo(90f));
                Assert.That(spec.MinGapSeconds, Is.EqualTo(20f));
                Assert.That(spec.BlockingReasons, Is.EqualTo(new[] { CampaignRunner.CombatReason, CampaignRunner.CutsceneReason }));

                definition.Autosave = "{\"intervalSeconds\": \"soon\"}";
                var error = Assert.Throws<MissionDefinitionException>(() => definition.ReadAutosave());
                Assert.That(error.Message, Does.StartWith("mission 'Mission' has an invalid autosave: "));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(definition);
            }
        }

        private sealed class MemoryStorage : ISaveStorage
        {
            private readonly Dictionary<string, string> _slots = new Dictionary<string, string>(StringComparer.Ordinal);

            public bool TryRead(string slot, out string text) => _slots.TryGetValue(slot, out text);

            public void Write(string slot, string text) => _slots[slot] = text;

            public void Delete(string slot) => _slots.Remove(slot);
        }
    }
}
