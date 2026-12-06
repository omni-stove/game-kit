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

        [TestCase("MyGame", "rules", "MyGame/rules")]
        [TestCase(" MyGame/Rts/ ", "units", "MyGame/Rts/units")]
        [TestCase(@"MyGame\Rts", "map", "MyGame/Rts/map")]
        public void PathInPutsTheFileUnderTheFolder(string folder, string file, string expected)
        {
            Assert.That(ResourcePaths.PathIn(folder, file), Is.EqualTo(expected));
        }

        [TestCase(null, "rules")]
        [TestCase(" ", "rules")]
        [TestCase("MyGame", null)]
        [TestCase("MyGame", "")]
        public void PathInRefusesAnEmptyFolderOrFile(string folder, string file)
        {
            Assert.Throws<ArgumentException>(() => ResourcePaths.PathIn(folder, file));
        }
    }
}
