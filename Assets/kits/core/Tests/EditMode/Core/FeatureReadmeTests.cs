using System.IO;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // README の装備・クラフト・属性・部位・図鑑・探索・ウェーブ・ロックオン・分隊の手順が名指しするファイル・項目・口が、コードに実在するかだけを見る。
    public sealed class FeatureReadmeTests
    {
        [Test]
        public void TheEquipmentStepsNameWhatExists()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`Resources/" + EquipmentJson.ResourcePath + ".json`"));
            Assert.That(readme, Does.Contain("`Resources/" + StatSheetJson.ResourcePath + ".json`"));
            Assert.That(readme, Does.Contain("\"" + EquipmentJson.SlotsItem + "\""));
            Assert.That(readme, Does.Contain("\"" + EquipmentJson.ItemIdItem + "\""));
            Assert.That(readme, Does.Contain("\"" + EquipmentJson.ModifiersItem + "\""));
            Assert.That(readme, Does.Contain("`" + EquipmentJson.StatIdItem + "`"));
            Assert.That(readme, Does.Contain("`" + EquipmentJson.KindItem + "`"));
            foreach (var kind in new[] { StatModifierKind.Flat, StatModifierKind.PercentAdd, StatModifierKind.Multiply })
            {
                Assert.That(readme, Does.Contain("`" + kind + "`"));
            }

            Assert.That(readme, Does.Contain("`gamekit " + typeof(Equipment).FullName + "`"));
            Assert.That(readme, Does.Contain("`gamekit " + typeof(EquipmentSave).FullName + "`"));
        }

        [Test]
        public void TheCraftingStepsNameWhatExists()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`Resources/" + RecipeJson.ResourcePath + ".json`"));
            Assert.That(readme, Does.Contain("`" + RecipeJson.SecondsItem + "`"));
            Assert.That(readme, Does.Contain("`" + RecipeJson.StationIdItem + "`"));
            Assert.That(readme, Does.Contain("\"" + RecipeJson.MaterialsItem + "\""));
            Assert.That(readme, Does.Contain("\"" + RecipeJson.OutputItemIdItem + "\""));
            Assert.That(readme, Does.Contain("`gamekit " + typeof(Crafting).FullName + "`"));
        }

        [Test]
        public void TheDamageTypeStepsNameWhatExists()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`Resources/" + DamageTypeJson.ResourcePath + ".json`"));
            Assert.That(readme, Does.Contain("\"" + DamageTypeJson.DamageTypesItem + "\""));
            Assert.That(readme, Does.Contain("\"" + DamageTypeJson.DefaultDamageTypeItem + "\""));
            Assert.That(readme, Does.Contain("`" + DamageResistanceJson.ResistancesItem + "`"));
            Assert.That(readme, Does.Contain("`" + DamageResistanceJson.StatIdItem + "`"));
            foreach (var rounding in new[] { DamageRounding.Nearest, DamageRounding.Floor, DamageRounding.Ceiling })
            {
                Assert.That(readme, Does.Contain("`" + rounding + "`"));
            }

            Assert.That(readme, Does.Contain("`" + DamageResistanceKind.Multiplier + "`"));
            Assert.That(readme, Does.Contain("`" + DamageResistanceKind.Reduction + "`"));
            Assert.That(readme, Does.Contain("`gamekit " + typeof(DamageCalculator).FullName + "`"));
        }

        [Test]
        public void TheDamagePartStepsNameWhatExists()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`" + DamagePartJson.PartsItem + "`"));
            Assert.That(readme, Does.Contain("\"" + DamagePartJson.PartsItem + "\""));
            Assert.That(readme, Does.Contain("`" + DamagePartJson.MultiplierItem + "`"));
            Assert.That(readme, Does.Contain("`" + DamagePartJson.DurabilityItem + "`"));
            Assert.That(readme, Does.Contain("`" + DamagePartJson.BrokenMultiplierItem + "`"));
            Assert.That(readme, Does.Contain("`gamekit " + typeof(DamagePartTracker).FullName + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(DamagePartTracker.Restore) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(DamagePartTracker.Hit) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(DamagePartTracker.Broken) + "`"));
        }

        [Test]
        public void TheCodexStepsNameWhatExists()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`Resources/" + CodexJson.ResourcePath + ".json`"));
            Assert.That(readme, Does.Contain("\"" + CodexJson.StagesItem + "\""));
            Assert.That(readme, Does.Contain("\"" + CodexJson.EntriesItem + "\""));
            Assert.That(readme, Does.Contain("`" + CodexJson.CompleteStageItem + "`"));
            Assert.That(readme, Does.Contain("`gamekit " + typeof(CodexTracker).FullName + "`"));
            Assert.That(readme, Does.Contain("`gamekit " + typeof(CodexRecord).FullName + "`"));
        }

        [Test]
        public void TheExplorationStepsNameWhatExists()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`Resources/" + MapRevealJson.ResourcePath + ".json`"));
            Assert.That(readme, Does.Contain("`Resources/" + FastTravelJson.ResourcePath + ".json`"));
            Assert.That(readme, Does.Contain("\"" + MapRevealJson.CellSizeItem + "\""));
            Assert.That(readme, Does.Contain("\"" + FastTravelJson.DiscoverRadiusItem + "\""));
            Assert.That(readme, Does.Contain("`\"" + FastTravelJson.DiscoveredAtStartItem + "\": true`"));
            Assert.That(readme, Does.Contain("`gamekit " + typeof(MapReveal).FullName + "`"));
            Assert.That(readme, Does.Contain("`gamekit " + typeof(FastTravelPoints).FullName + "`"));
        }

        [Test]
        public void TheWaveLockOnAndSquadStepsNameWhatExists()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`gamekit " + typeof(WaveSchedule).FullName + "`"));
            Assert.That(readme, Does.Contain("`gamekit " + typeof(WaveLog).FullName + "`"));
            Assert.That(readme, Does.Contain("`gamekit " + typeof(WaveRespawn).FullName + "`"));
            Assert.That(readme, Does.Contain("`gamekit " + typeof(LockOnSettings).FullName + "`"));
            Assert.That(readme, Does.Contain("`gamekit " + typeof(LockOnAcquisition).FullName + "`"));
            Assert.That(readme, Does.Contain("`gamekit " + typeof(SquadOrderJson).FullName + "`"));
            Assert.That(readme, Does.Contain("`gamekit " + typeof(SquadOrderButton).FullName + "`"));
            Assert.That(readme, Does.Contain("`gamekit " + typeof(SquadOrderRecipients).FullName + "`"));
            Assert.That(readme, Does.Contain("`gamekit " + typeof(SquadOrderLog).FullName + "`"));
            Assert.That(readme, Does.Contain("`" + SquadOrderGesture.Tap + "`"));
            Assert.That(readme, Does.Contain("`" + SquadOrderGesture.Hold + "`"));
            foreach (var item in SquadOrderJson.ItemNames)
            {
                if (item != SquadOrderJson.EnemyAimToleranceDegreesItem)
                {
                    Assert.That(readme, Does.Contain("\"" + item + "\""), item);
                }
            }
        }

        private static string ReadReadme()
        {
            for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory != null; directory = directory.Parent)
            {
                var path = Path.Combine(directory.FullName, "Assets", "kits", "core", "README.md");
                if (File.Exists(path))
                {
                    return File.ReadAllText(path);
                }
            }

            Assert.Ignore("Assets/kits/core/README.md exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
