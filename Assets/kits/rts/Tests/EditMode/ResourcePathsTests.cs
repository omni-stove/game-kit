using System;
using NUnit.Framework;
using Rts.Runtime;

namespace Rts.Tests
{
    public sealed class ResourcePathsTests
    {
        [Test]
        public void TheKitFolderIsRts()
        {
            Assert.That(ResourcePaths.Folder, Is.EqualTo("Rts"));
        }

        [Test]
        public void TheContentFilesAreTheJsonShippedInResourcesRts()
        {
            Assert.That(
                new[]
                {
                    ResourcePaths.RulesFile, ResourcePaths.FactionsFile, ResourcePaths.TerrainFile, ResourcePaths.ResourcesFile,
                    ResourcePaths.UnitsFile, ResourcePaths.BuildingsFile, ResourcePaths.MapsFile,
                },
                Is.EqualTo(new[] { "rules", "factions", "terrain", "resources", "units", "buildings", "maps" }));
        }

        [Test]
        public void TheMatchAndScreenFilesAreTheJsonShippedInResourcesRts()
        {
            Assert.That(
                new[]
                {
                    ResourcePaths.MovementFile, ResourcePaths.CombatFile, ResourcePaths.EconomyFile, ResourcePaths.ViewFile,
                    ResourcePaths.InputActionsFile, ResourcePaths.StringsFile,
                },
                Is.EqualTo(new[] { "movement", "combat", "economy", "view", "input", "strings" }));
        }

        [Test]
        public void TheDataSetNamesEveryFileTheBootstrapReads()
        {
            Assert.That(
                ResourcePaths.DataFileNames,
                Is.EqualTo(new[]
                {
                    "rules", "factions", "terrain", "resources", "units", "buildings", "maps",
                    "movement", "combat", "economy", "view", "input", "strings", "ai", "voice",
                    "sounds", "feedback", "touch-controls",
                }));
            Assert.That(ResourcePaths.NewData().Names, Is.EqualTo(ResourcePaths.DataFileNames));
            Assert.That(ResourcePaths.NewData().IsSet(ResourcePaths.RulesFile), Is.False);
        }

        [Test]
        public void AFileOutsideTheSetIsRefused()
        {
            Assert.Throws<ArgumentException>(() => ResourcePaths.NewData().Get("rule"));
        }

        [Test]
        public void AKitFileIsNamedByItsResourcesPath()
        {
            Assert.That(ResourcePaths.SourceName(ResourcePaths.InputActionsFile), Is.EqualTo("Resources/Rts/input.json"));
        }
    }
}
