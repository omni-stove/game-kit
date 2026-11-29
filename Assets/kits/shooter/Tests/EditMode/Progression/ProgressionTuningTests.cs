using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using Shooter.Core;
using Shooter.Runtime;
using UnityEngine;

namespace Shooter.Tests.EditMode
{
    public sealed class ProgressionTuningTests
    {
        [Test]
        public void TheKitShipsTheDefaultsInResources()
        {
            var asset = Resources.Load<TextAsset>("Tuning/progression");
            Assert.That(asset, Is.Not.Null, "the kit ships Resources/Tuning/progression.json");

            var spec = ProgressionJson.Parse(asset.text, "Resources/Tuning/progression.json");

            Assert.That(spec.KillXp, Is.EqualTo(ProgressionSpec.DefaultKillXp));
            Assert.That(spec.KillTags.Count, Is.EqualTo(1));
            Assert.That(spec.KillTags[0].Tag, Is.EqualTo(KillTags.Headshot));
            Assert.That(spec.KillTags[0].Xp, Is.EqualTo(50));
            Assert.That(spec.AssistXp, Is.EqualTo(ProgressionSpec.DefaultAssistXp));
            Assert.That(spec.MatchXp, Is.EqualTo(ProgressionSpec.DefaultMatchXp));
            Assert.That(spec.WinXp, Is.EqualTo(ProgressionSpec.DefaultWinXp));
            Assert.That(spec.Levels, Is.EqualTo(ProgressionSpec.Default.Levels));
            Assert.That(spec.Unlocks.Count, Is.EqualTo(6));
        }

        [Test]
        public void TheAchievementFileHoldsTheCoreDefaultsAndTheShooterMarksman()
        {
            var asset = Resources.Load<TextAsset>(AchievementJson.ResourcePath);
            Assert.That(asset, Is.Not.Null, "the kit ships Resources/" + AchievementJson.ResourcePath + ".json");

            var spec = AchievementJson.Parse(asset.text, AchievementJson.ResourcePath);

            Assert.That(spec.Achievements.Count, Is.EqualTo(AchievementSpec.DefaultAchievements.Count + 1));
            foreach (var expected in AchievementSpec.DefaultAchievements)
            {
                var achievement = spec.Find(expected.Id);
                Assert.That(achievement, Is.Not.Null, expected.Id);
                Assert.That(achievement.DisplayNameKey, Is.EqualTo(expected.DisplayNameKey));
                Assert.That(achievement.DescriptionKey, Is.EqualTo(expected.DescriptionKey));
                Assert.That(achievement.Stat, Is.EqualTo(expected.Stat));
                Assert.That(achievement.Target, Is.EqualTo(expected.Target));
                Assert.That(achievement.Hidden, Is.EqualTo(expected.Hidden));
            }

            var marksman = spec.Find("marksman");
            Assert.That(marksman.Stat, Is.EqualTo(ShooterStats.Headshots));
            Assert.That(marksman.Target, Is.EqualTo(50));
            Assert.That(marksman.DisplayNameKey, Is.EqualTo("achievement.marksman"));
        }

        [Test]
        public void TheKillStatFileHoldsTheDefaultMeleeWeapons()
        {
            var asset = Resources.Load<TextAsset>(KillStatJson.ResourcePath);
            Assert.That(asset, Is.Not.Null, "the kit ships Resources/" + KillStatJson.ResourcePath + ".json");

            var spec = KillStatJson.Parse(asset.text, KillStatJson.ResourcePath);

            Assert.That(spec.MeleeWeaponIds, Is.EqualTo(KillStatSpec.DefaultMeleeWeaponIds));
            Assert.That(KitTuning.KillStatsResourcePath, Is.EqualTo("Tuning/kill-stats"));
        }

        [Test]
        public void TheKitTuningPathsAreTheOnesTheProgressionReads()
        {
            Assert.That(KitTuning.AchievementsResourcePath, Is.EqualTo(AchievementJson.ResourcePath));
            Assert.That(KitTuning.AchievementsResourcePath, Is.EqualTo("Tuning/achievements"));
            Assert.That(ProgressionRecorder.ResourcePath, Is.EqualTo(KitTuning.ProgressionResourcePath));
            Assert.That(KitTuning.ProgressionResourcePath, Is.EqualTo("Tuning/progression"));
        }

        [Test]
        public void TheCosmeticCatalogIsReadByTheKitAndUsedByTheLocker()
        {
            var locker = new CosmeticLocker(new ProgressionRecorder(new MemorySaveStorage(), ProgressionSpec.Default, new OfflineParticipants()));

            Assert.That(locker.Catalog.Items.Count, Is.EqualTo(CosmeticLooks.LoadCatalog().Items.Count));
        }

        [Test]
        public void EveryShippedUnlockIsAWeaponOrAnAttachmentOfTheShippedInventory()
        {
            var inventory = InventoryJson.Parse(
                Resources.Load<TextAsset>(KitTuning.InventoryResourcePath).text, "Resources/Tuning/inventory.json");
            var spec = ProgressionJson.Parse(Resources.Load<TextAsset>("Tuning/progression").text, "Resources/Tuning/progression.json");
            var known = new HashSet<string>();
            var starting = new HashSet<string>();
            var weaponIdOfItem = new Dictionary<string, string>();
            foreach (var item in inventory.Items)
            {
                if (item.IsWeapon())
                {
                    known.Add(item.WeaponId());
                    weaponIdOfItem[item.Id] = item.WeaponId();
                }

                if (item.IsAttachment())
                {
                    known.Add(item.Id);
                }
            }

            foreach (var entry in inventory.Starting)
            {
                starting.Add(entry.ItemId);
                if (weaponIdOfItem.TryGetValue(entry.ItemId, out var weaponId))
                {
                    starting.Add(weaponId);
                }
            }

            foreach (var unlock in spec.Unlocks)
            {
                Assert.That(known, Does.Contain(unlock.Id), unlock.ToString());
                Assert.That(starting, Does.Not.Contain(unlock.Id), "a starting item is never locked: " + unlock);
            }
        }
    }
}
