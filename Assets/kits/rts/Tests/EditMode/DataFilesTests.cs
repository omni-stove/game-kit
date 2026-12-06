using System.Collections.Generic;
using NUnit.Framework;
using Rts.Core;
using Rts.Runtime;
using UnityEngine;

namespace Rts.Tests
{
    public sealed class DataFilesTests
    {
        [Test]
        public void TheKitFilesAreFoundInResourcesRts()
        {
            var kit = DataFiles.Kit;

            foreach (var file in new[]
            {
                kit.Rules, kit.Factions, kit.Terrain, kit.Resources, kit.Units, kit.Buildings, kit.Maps,
                kit.Movement, kit.Combat, kit.Economy, kit.View, kit.InputActions,
            })
            {
                Assert.That(file, Is.Not.Null);
            }
        }

        [Test]
        public void TheKitFilesFillOnlyTheEmptySlots()
        {
            var own = new TextAsset("{}") { name = "own-view" };
            try
            {
                var data = new DataFiles(view: own).WithKitFiles();

                Assert.That(data.View, Is.SameAs(own));
                Assert.That(data.Maps, Is.SameAs(DataFiles.Kit.Maps));
            }
            finally
            {
                Object.DestroyImmediate(own);
            }
        }

        [Test]
        public void TheShippedFilesLoadWithoutProblems()
        {
            var problems = new List<string>();
            var data = DataFiles.Kit;

            var content = Bootstrap.LoadContent(data, problems);
            StandardMatch.ReadMovement(Bootstrap.Source(data.Movement, ResourcePaths.MovementFile), problems);
            StandardMatch.ReadCombat(Bootstrap.Source(data.Combat, ResourcePaths.CombatFile), content, problems);
            EconomyJson.Read(Bootstrap.Source(data.Economy, ResourcePaths.EconomyFile), content, problems);
            ViewJson.Read(Bootstrap.Source(data.View, ResourcePaths.ViewFile), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Maps[0].Id, Is.EqualTo(MapSpec.DefaultId));
        }

        [Test]
        public void AMissingFileIsNamedByItsResourcesPath()
        {
            Assert.That(Bootstrap.Source(null, ResourcePaths.ViewFile).Name, Is.EqualTo("Resources/Rts/view.json"));
            Assert.That(Bootstrap.Source(null, ResourcePaths.ViewFile).Found, Is.False);
        }
    }
}
