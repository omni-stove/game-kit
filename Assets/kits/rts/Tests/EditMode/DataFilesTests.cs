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
            var kit = ResourcePaths.KitData();

            foreach (var file in ResourcePaths.DataFileNames)
            {
                Assert.That(kit[file], Is.Not.Null, file);
            }
        }

        [Test]
        public void TheKitFilesFillOnlyTheEmptySlots()
        {
            var own = new TextAsset("{}") { name = "own-view" };
            try
            {
                var data = ResourcePaths.NewData().Set(ResourcePaths.ViewFile, own).WithResources(ResourcePaths.Folder);

                Assert.That(data[ResourcePaths.ViewFile], Is.SameAs(own));
                Assert.That(data[ResourcePaths.MapsFile], Is.SameAs(ResourcePaths.KitData()[ResourcePaths.MapsFile]));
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
            var data = ResourcePaths.KitData();

            var content = Bootstrap.LoadContent(data, problems);
            StandardMatch.ReadMovement(data.Source(ResourcePaths.MovementFile, ResourcePaths.Folder), problems);
            StandardMatch.ReadCombat(data.Source(ResourcePaths.CombatFile, ResourcePaths.Folder), content, problems);
            EconomyJson.Read(data.Source(ResourcePaths.EconomyFile, ResourcePaths.Folder), content, problems);
            ViewJson.Read(data.Source(ResourcePaths.ViewFile, ResourcePaths.Folder), problems);
            var ai = AiJson.Read(data.Source(ResourcePaths.AiFile, ResourcePaths.Folder), content, problems);
            var voice = RtsVoiceJson.Read(data.Source(ResourcePaths.VoiceFile, ResourcePaths.Folder), content, problems);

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
                var data = ResourcePaths.NewData().Set(ResourcePaths.AiFile, ownAi).Set(ResourcePaths.VoiceFile, ownVoice).WithResources(ResourcePaths.Folder);
                var kit = ResourcePaths.NewData().WithResources(ResourcePaths.Folder);
                var shipped = ResourcePaths.KitData();

                Assert.That(data[ResourcePaths.AiFile], Is.SameAs(ownAi));
                Assert.That(data[ResourcePaths.VoiceFile], Is.SameAs(ownVoice));
                Assert.That(kit[ResourcePaths.AiFile], Is.SameAs(shipped[ResourcePaths.AiFile]));
                Assert.That(kit[ResourcePaths.VoiceFile], Is.SameAs(shipped[ResourcePaths.VoiceFile]));
                Assert.That(kit[ResourcePaths.StringsFile], Is.SameAs(shipped[ResourcePaths.StringsFile]));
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
            var source = ResourcePaths.NewData().Source(ResourcePaths.ViewFile, ResourcePaths.Folder);

            Assert.That(source.Name, Is.EqualTo("Resources/Rts/view.json"));
            Assert.That(source.Found, Is.False);
        }

        [Test]
        public void TheBootstrapKeepsTheFilesItIsGiven()
        {
            var own = new TextAsset("{}") { name = "own-rules" };
            var host = new GameObject("Rts");
            try
            {
                var bootstrap = host.AddComponent<Bootstrap>();

                bootstrap.UseData(ResourcePaths.NewData().Set(ResourcePaths.RulesFile, own));

                Assert.That(bootstrap.Data.Names, Is.EqualTo(ResourcePaths.DataFileNames));
                Assert.That(bootstrap.Data[ResourcePaths.RulesFile], Is.SameAs(own));
                Assert.That(bootstrap.Data[ResourcePaths.MapsFile], Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(own);
            }
        }
    }
}
