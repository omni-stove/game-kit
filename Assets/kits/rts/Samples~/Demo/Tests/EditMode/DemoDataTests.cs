using System.Collections.Generic;
using System.Linq;
using GameKit.Core;
using GameKit.Navigation;
using NUnit.Framework;
using Rts.Core;
using Rts.Runtime;
using Rts.Samples.Demo.Editor;
using UnityEngine;
using FactionSpec = Rts.Core.FactionSpec;

namespace Rts.Samples.Demo.Tests
{
    // サンプルの JSON が読めて、キットの既定とは別の戦場として読まれることを確かめる。どれかが読めずに既定へ戻ると、
    // キットのままの戦場が動いても気付けないため。
    public sealed class DemoDataTests
    {
        public const string MapId = "fords";
        public const string EnemyFort = "enemy_fort";
        public const string AiDifficultyId = "raiders";
        public const float StartDistance = 22f;
        public const float Pitch = 60f;

        public static readonly string[] LandmarkIds = { "west_ford", "east_ford", "lighthouse", "north_grove", "quarry", "our_fort", EnemyFort };
        public static readonly string[] SquadIds = { "hawk", "wolf", "bear", "fox" };

        [Test]
        public void EverySampleFileIsInItsOwnResourcesFolder()
        {
            var files = DemoSceneBuilder.LoadFiles();
            var kit = ResourcePaths.KitData();

            var assets = DemoSceneBuilder.ReplacedFiles.Select(file => files[file]).ToArray();
            Assert.That(assets, Has.Length.EqualTo(8));
            Assert.That(assets, Has.All.Not.Null);
            Assert.That(assets, Is.Unique);
            Assert.That(files[ResourcePaths.MapsFile], Is.Not.SameAs(kit[ResourcePaths.MapsFile]), "the kit files stay where they are");
            Assert.That(files[ResourcePaths.VoiceFile], Is.Not.SameAs(kit[ResourcePaths.VoiceFile]));
            Assert.That(DemoSceneBuilder.ResourcesFolder, Is.Not.EqualTo(ResourcePaths.Folder));
        }

        [Test]
        public void TheSampleFilesReadWithoutProblemsAndTheRestComeFromTheKit()
        {
            var data = DemoSceneBuilder.LoadFiles().WithResources(ResourcePaths.Folder);
            var problems = new List<string>();

            var content = Bootstrap.LoadContent(data, problems);
            var view = ViewJson.Read(data.Source(ResourcePaths.ViewFile, ResourcePaths.Folder), problems);
            var ai = AiJson.Read(data.Source(ResourcePaths.AiFile, ResourcePaths.Folder), content, problems);
            var voice = RtsVoiceJson.Read(data.Source(ResourcePaths.VoiceFile, ResourcePaths.Folder), content, problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content, Is.Not.SameAs(Content.Default), "the files were read, not replaced by the defaults");
            Assert.That(view, Is.Not.SameAs(ViewSpec.Default));
            Assert.That(ai, Is.Not.SameAs(AiSpec.Default));
            Assert.That(voice, Is.Not.SameAs(RtsVoiceSpec.Default));
            Assert.That(
                data[ResourcePaths.UnitsFile], Is.SameAs(ResourcePaths.KitData()[ResourcePaths.UnitsFile]), "the sample does not replace the unit types");
        }

        [Test]
        public void TheSampleMapIsNotTheKits()
        {
            var content = DemoSceneBuilder.LoadContent();

            Assert.That(content.Maps.Select(m => m.Id), Is.EqualTo(new[] { MapId }));
            Assert.That(content.HasMap(MapSpec.DefaultId), Is.False);
            Assert.That(content.HasMap(MapSpec.FrontierId), Is.False);
            var map = content.Maps[0];
            Assert.That(map.Landmarks.Select(l => l.Id), Is.EqualTo(LandmarkIds));
            foreach (var kitLandmark in MapSpec.Frontier.Landmarks)
            {
                Assert.That(map.TryFindLandmark(kitLandmark.Id, out _), Is.False, kitLandmark.Id);
            }

            Assert.That(map.Sites.Select(s => s.ResourceId).Distinct(), Is.EquivalentTo(new[] { ResourceSpec.OreId, ResourceSpec.WoodId }));
            Assert.That(
                map.Starts[0].Units.Select(u => u.TypeId).Distinct(),
                Is.EquivalentTo(new[] { UnitSpec.WorkerId, UnitSpec.SoldierId, UnitSpec.ArcherId, UnitSpec.RiderId }));
            Assert.That(content.Rules.StartingStock[ResourceSpec.WoodId], Is.EqualTo(100));
        }

        [Test]
        public void TheSampleSquadsAreNotTheKits()
        {
            var content = DemoSceneBuilder.LoadContent();
            var voice = RtsVoiceJson.Parse(DemoSceneBuilder.LoadFiles()[ResourcePaths.VoiceFile].text, "RtsDemo/voice", content.Units, content.Buildings);

            Assert.That(voice.Squads.Select(s => s.Id), Is.EqualTo(SquadIds));
            Assert.That(voice.Squads.Select(s => s.Id), Is.Not.EquivalentTo(RtsVoiceSpec.Default.Squads.Select(s => s.Id)));
            foreach (var language in voice.Languages)
            {
                Assert.That(language.Grammar.Intents.Select(i => i.Id), Is.EquivalentTo(VoiceSlots.Intents), language.Language.Code);
                Assert.That(language.Squads.Select(c => c.Id), Is.EqualTo(SquadIds), language.Language.Code);
            }
        }

        [Test]
        public void EveryNameKeyHasText()
        {
            var files = DemoSceneBuilder.LoadFiles();
            var content = DemoSceneBuilder.LoadContent();
            var voice = RtsVoiceJson.Parse(files[ResourcePaths.VoiceFile].text, "RtsDemo/voice", content.Units, content.Buildings);
            Assert.That(StringTable.TryParse(files[ResourcePaths.StringsFile].text, null, out var table, out var error), Is.True, error);

            var keys = new List<string> { content.Maps[0].NameKey };
            keys.AddRange(content.Maps[0].Landmarks.Select(l => l.NameKey));
            keys.AddRange(voice.Squads.Select(s => s.NameKey));
            keys.AddRange(content.Units.Items.Select(u => u.NameKey));
            keys.AddRange(content.Buildings.Items.Select(b => b.NameKey));
            foreach (var key in keys)
            {
                Assert.That(table.Contains(key), Is.True, key);
            }
        }

        [Test]
        public void TheSampleVoiceTakesTheEnemyFort()
        {
            var content = DemoSceneBuilder.LoadContent();
            var voice = RtsVoiceJson.Parse(DemoSceneBuilder.LoadFiles()[ResourcePaths.VoiceFile].text, "RtsDemo/voice", content.Units, content.Buildings);
            var match = new StandardMatch(content);
            var commander = new VoiceCommander(match.Game, FactionSpec.BlueId, voice, new GameLanguage("ja"), null, match.Battle, match.Economy);
            var soldiers = match.Game.Units.Where(u => u.FactionId == FactionSpec.BlueId && u.TypeId == UnitSpec.SoldierId).Select(u => u.Id).ToArray();
            commander.Squads.Assign("wolf", soldiers);

            var result = commander.Hear("狼隊、敵の砦を攻めろ");

            Assert.That(result.IsAccepted, Is.True);
            Assert.That(result.SquadId, Is.EqualTo("wolf"));
            Assert.That(result.Commands[0].Order.KindId, Is.EqualTo(BattleOrders.AttackMoveId));
            content.Maps[0].TryFindLandmark(EnemyFort, out var fort);
            Assert.That(Cell.Containing(result.Commands[0].Order.Target.Point), Is.EqualTo(fort.Cell));
        }

        [Test]
        public void TheSampleAiAndViewAreNotTheKits()
        {
            var data = DemoSceneBuilder.LoadFiles().WithResources(ResourcePaths.Folder);
            var problems = new List<string>();
            var content = Bootstrap.LoadContent(data, problems);
            var ai = AiJson.Read(data.Source(ResourcePaths.AiFile, ResourcePaths.Folder), content, problems);
            var view = DemoSceneBuilder.LoadView();

            Assert.That(ai.DefaultDifficulty, Is.EqualTo(AiDifficultyId).And.Not.EqualTo(AiSpec.DefaultDifficultyId));
            Assert.That(ai.Find().UnitMix.Select(m => m.UnitId), Is.EquivalentTo(new[] { UnitSpec.WorkerId, UnitSpec.SoldierId }));
            Assert.That(view.StartDistance, Is.EqualTo(StartDistance).And.Not.EqualTo(ViewSpec.Default.StartDistance));
            Assert.That(view.Pitch, Is.EqualTo(Pitch).And.Not.EqualTo(ViewSpec.Default.Pitch));
            Assert.DoesNotThrow(() => new StandardMatch(content, ai: ai.Find(), aiFactionIds: new[] { FactionSpec.RedId }));
        }

        // サンプルの音と手触りも、キットが鳴らすキーをすべて持つ。欠けたキーは、その出来事だけ黙って鳴らなくなるため。
        [Test]
        public void TheSampleSoundsAndFeedbackCoverEveryKey()
        {
            var files = DemoSceneBuilder.LoadFiles();
            var kit = ResourcePaths.KitData();

            var sounds = SoundJson.Parse(files[ResourcePaths.SoundsFile].text, "RtsDemo/sounds");
            var feedback = FeedbackJson.Parse(files[ResourcePaths.FeedbackFile].text, "RtsDemo/feedback");

            Assert.That(files[ResourcePaths.SoundsFile], Is.Not.SameAs(kit[ResourcePaths.SoundsFile]));
            Assert.That(files[ResourcePaths.FeedbackFile], Is.Not.SameAs(kit[ResourcePaths.FeedbackFile]));
            Assert.That(sounds.Sounds.Select(s => s.Key), Is.EquivalentTo(SoundKeys.All));
            Assert.That(feedback.Feedbacks.Select(f => f.Key), Is.EquivalentTo(FeedbackKeys.All));
            foreach (var entry in feedback.Feedbacks)
            {
                Assert.That(entry.Sound, Is.EqualTo(entry.Key), entry.Key + " plays its own sound");
            }

            foreach (var key in new[] { SoundKeys.Shot, SoundKeys.Select, SoundKeys.UnitDestroyed })
            {
                var entry = sounds.Find(key);
                Assert.That(entry.HasVoiceLimit, Is.True, key);
                Assert.That(entry.MinIntervalSeconds, Is.GreaterThan(0f), key);
            }
        }
    }
}
