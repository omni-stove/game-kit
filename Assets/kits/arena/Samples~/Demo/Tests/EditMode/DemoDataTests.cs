using System.Collections.Generic;
using System.Linq;
using Arena.Core;
using Arena.Runtime;
using Arena.Samples.Demo.Editor;
using NUnit.Framework;
using UnityEngine;

namespace Arena.Samples.Demo.Tests
{
    // サンプルの JSON が読めて、キットの既定とは別のゲームとして読まれることを確かめる。どれかが読めずに既定へ戻ると、
    // キットのままのゲームが動いても気付けないため。
    public sealed class DemoDataTests
    {
        public const string SeekerGunId = "gun.seeker";
        public const string HunterId = "robot.hunter";

        public static readonly string[] RoundRobotIds = { RobotCatalog.BastionId, HunterId, RobotCatalog.SwiftId, HunterId };

        [Test]
        public void EverySampleFileIsInItsOwnResourcesFolder()
        {
            var files = DemoSceneBuilder.LoadFiles();

            var assets = ResourcePaths.DataFiles.Select(name => files[name]).ToArray();
            Assert.That(files.Names, Is.EqualTo(ResourcePaths.DataFiles));
            Assert.That(assets, Has.All.Not.Null);
            Assert.That(assets, Is.Unique);
            Assert.That(files[ResourcePaths.PartsFile], Is.Not.SameAs(Resources.Load<TextAsset>(ResourcePaths.PartsPath)), "the kit files stay where they are");
            Assert.That(DemoSceneBuilder.ResourcesFolder, Is.Not.EqualTo(ResourcePaths.Folder));
        }

        [Test]
        public void TheSampleFilesReadWithoutProblems()
        {
            var problems = new List<string>();
            var bootstrap = new GameObject("ArenaDemoDataTest").AddComponent<Bootstrap>();
            try
            {
                bootstrap.Use(DemoSceneBuilder.LoadFiles());

                var content = bootstrap.ReadContent(problems);
                var career = bootstrap.LoadCareer(content, null, problems);

                Assert.That(problems, Is.Empty);
                Assert.That(content, Is.Not.SameAs(Content.Default), "the files were read, not replaced by the defaults");
                Assert.DoesNotThrow(() => career.StartRound(RobotCatalog.BastionId).Start());
            }
            finally
            {
                Object.DestroyImmediate(bootstrap.gameObject);
            }
        }

        [Test]
        public void TheSampleHasOneMorePartThanTheKit()
        {
            var parts = DemoSceneBuilder.LoadContent().Parts;
            var kit = Bootstrap.LoadContentFromResources(new List<string>()).Parts;

            Assert.That(parts.Parts.Count, Is.EqualTo(kit.Parts.Count + 1));
            Assert.That(kit.Contains(SeekerGunId), Is.False);
            var seeker = parts.Find(SeekerGunId);
            Assert.That(seeker.Slot, Is.EqualTo(PartSlot.Gun));
            Assert.That(seeker.Shot.Kind, Is.EqualTo(GameKit.Core.ShotKind.Homing));
        }

        [Test]
        public void TheSampleHasOneMoreOpponentThanTheKit()
        {
            var robots = DemoSceneBuilder.LoadContent().Robots;
            var kit = Bootstrap.LoadContentFromResources(new List<string>()).Robots;

            Assert.That(robots.Robots.Count, Is.EqualTo(kit.Robots.Count + 1));
            Assert.That(kit.Contains(HunterId), Is.False);
            Assert.That(robots.Find(HunterId).Loadout.Gun, Is.EqualTo(SeekerGunId));
        }

        [Test]
        public void TheSampleTournamentFightsTheNewOpponentAndRewardsTheNewPart()
        {
            var files = DemoSceneBuilder.LoadFiles();
            var content = DemoSceneBuilder.LoadContent();

            var tournamentFile = files[ResourcePaths.TournamentFile];
            var starterFile = files[ResourcePaths.StarterFile];

            var tournament = TournamentJson.Parse(tournamentFile.text, tournamentFile.name, content);

            Assert.That(tournament.Rounds.Select(r => r.Opponents[0]), Is.EqualTo(RoundRobotIds));
            Assert.That(tournament.Rounds[1].RewardPartId, Is.EqualTo(SeekerGunId));
            Assert.That(OwnedPartsJson.ParseStarter(starterFile.text, starterFile.name, content.Parts).Owns(SeekerGunId), Is.False,
                "the new part is won, not owned from the start");
        }

        [Test]
        public void TheLastSampleRoundIsATwoOnTwo()
        {
            var files = DemoSceneBuilder.LoadFiles();
            var content = DemoSceneBuilder.LoadContent();
            var tournamentFile = files[ResourcePaths.TournamentFile];

            var round = TournamentJson.Parse(tournamentFile.text, tournamentFile.name, content).Rounds[RoundRobotIds.Length - 1];
            var game = new Game(content, round.EntrantsWith(RobotCatalog.BastionId, null), round.StageId);

            Assert.That(round.Opponents, Is.EqualTo(new[] { HunterId, RobotCatalog.BastionId }));
            Assert.That(round.Allies, Is.EqualTo(new[] { RobotCatalog.SwiftId }));
            Assert.That(round.StageId, Is.EqualTo(StageSpec.CrossfireId));
            Assert.That(game.Robots, Has.Count.EqualTo(4));
            Assert.That(game.SideOf(1), Is.EqualTo(Career.PlayerSide), "the ally fights beside the player");
        }

        [Test]
        public void TheSampleInputActionsDriveTheKitControls()
        {
            using (var controls = Controls.Load(DemoSceneBuilder.LoadFiles()[ResourcePaths.InputActionsFile].text))
            {
                Assert.That(controls.Actions.name, Is.EqualTo("ArenaDemoInput"));
            }
        }
    }
}
