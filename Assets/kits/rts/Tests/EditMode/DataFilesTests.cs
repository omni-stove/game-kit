using System.Collections.Generic;
using System.Linq;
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
                kit.Movement, kit.Combat, kit.Economy, kit.View, kit.InputActions, kit.Strings, kit.Ai, kit.Voice,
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
            var ai = AiJson.Read(Bootstrap.Source(data.Ai, ResourcePaths.AiFile), content, problems);
            var voice = RtsVoiceJson.Read(Bootstrap.Source(data.Voice, ResourcePaths.VoiceFile), content, problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Maps.Select(m => m.Id), Is.EqualTo(new[] { MapSpec.DefaultId, MapSpec.FrontierId }));
            Assert.That(ai.Difficulties.Contains(ai.DefaultDifficulty), Is.True);
            Assert.That(voice.Languages, Is.Not.Empty);
        }

        [Test]
        public void TheAiAndVoiceSlotsAreFilledOnlyWhenEmpty()
        {
            var ownAi = new TextAsset("{}") { name = "own-ai" };
            var ownVoice = new TextAsset("{}") { name = "own-voice" };
            try
            {
                var data = new DataFiles(ai: ownAi, voice: ownVoice).WithKitFiles();
                var kit = new DataFiles().WithKitFiles();

                Assert.That(data.Ai, Is.SameAs(ownAi));
                Assert.That(data.Voice, Is.SameAs(ownVoice));
                Assert.That(kit.Ai, Is.SameAs(DataFiles.Kit.Ai));
                Assert.That(kit.Voice, Is.SameAs(DataFiles.Kit.Voice));
                Assert.That(kit.Strings, Is.SameAs(DataFiles.Kit.Strings));
            }
            finally
            {
                Object.DestroyImmediate(ownAi);
                Object.DestroyImmediate(ownVoice);
            }
        }

        [Test]
        public void AMissingFileIsNamedByItsResourcesPath()
        {
            Assert.That(Bootstrap.Source(null, ResourcePaths.ViewFile).Name, Is.EqualTo("Resources/Rts/view.json"));
            Assert.That(Bootstrap.Source(null, ResourcePaths.ViewFile).Found, Is.False);
        }
    }
}
