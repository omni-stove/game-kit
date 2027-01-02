using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RailShooter.Core;
using RailShooter.Editor;
using RailShooter.Runtime;
using RailShooter.Samples.Demo.Editor;
using UnityEngine;

namespace RailShooter.Samples.Demo.Tests
{
    // サンプルの JSON が読めて、キットの既定とは別のゲームとして読まれることを確かめる。どれかが読めずに既定へ戻ると、
    // キットのままのゲームが動いても気付けないため。
    public sealed class DemoDataTests
    {
        public const string StageId = "canyonRun";
        public const string PathId = "canyon";
        public const string BossId = "hydra";
        public const int SpawnCount = 19;
        public const int RingCount = 3;
        public const float MoveSpeed = 13f;
        public const float CameraDistance = 13f;

        public static readonly string[] EnemyIds = { "dart", "lancer", "sweeper", "bunker" };

        [Test]
        public void EverySampleFileIsInItsOwnResourcesFolder()
        {
            var files = DemoSceneBuilder.LoadFiles();

            var assets = ResourcePaths.DataFiles.Select(name => files[name]).ToArray();
            Assert.That(assets, Has.Length.EqualTo(9));
            Assert.That(assets, Has.All.Not.Null);
            Assert.That(assets, Is.Unique);
            Assert.That(files[ResourcePaths.PathsFile], Is.Not.SameAs(Resources.Load<TextAsset>(ResourcePaths.PathsPath)), "the kit files stay where they are");
            Assert.That(files[ResourcePaths.StagesFile], Is.Not.SameAs(Resources.Load<TextAsset>(ResourcePaths.StagesPath)));
            Assert.That(DemoSceneBuilder.ResourcesFolder, Is.Not.EqualTo(ResourcePaths.Folder));
        }

        [Test]
        public void TheSampleFilesReadWithoutProblems()
        {
            var files = DemoSceneBuilder.LoadFiles();
            var problems = new List<string>();

            var content = Bootstrap.LoadContent(files, problems);
            var view = Bootstrap.LoadView(files, problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content, Is.Not.SameAs(Content.Default), "the files were read, not replaced by the defaults");
            Assert.That(view, Is.Not.SameAs(ViewSpec.Default));
            Assert.DoesNotThrow(() => content.NewGame(StageId));
        }

        [Test]
        public void TheSampleStageIsTheFirstAndNotTheKits()
        {
            var content = DemoSceneBuilder.LoadContent();

            Assert.That(content.Stages.Stages.Select(s => s.Id), Is.EqualTo(new[] { StageId }));
            Assert.That(DemoSceneBuilder.FirstStageId(content), Is.EqualTo(StageId));
            Assert.That(content.Stages.Contains(StageCatalog.OpeningId), Is.False);

            var stage = content.Stages.Find(StageId);
            Assert.That(stage.PathId, Is.EqualTo(PathId));
            Assert.That(stage.BossId, Is.EqualTo(BossId));
            Assert.That(stage.Spawns, Has.Count.EqualTo(SpawnCount));
            Assert.That(stage.Rings, Has.Count.EqualTo(RingCount));
            Assert.That(stage.Spawns.Select(s => s.EnemyId).Distinct(), Is.EquivalentTo(EnemyIds), "every sample enemy shows up");
        }

        [Test]
        public void TheSamplePathIsNotTheKits()
        {
            var content = DemoSceneBuilder.LoadContent();
            var kitPath = SceneBuilder.LoadContent().Paths.Find(PathCatalog.OpeningId);

            Assert.That(content.Paths.Paths.Select(p => p.Id), Is.EqualTo(new[] { PathId }));
            var path = content.Paths.Find(PathId);
            Assert.That(path.Points, Has.Count.EqualTo(9));
            Assert.That(path.Speeds, Is.EqualTo(new[] { 24f, 18f, 26f, 20f, 22f, 28f, 18f, 22f }));
            Assert.That(path.Length, Is.GreaterThan(kitPath.Length), "the canyon is a longer flight than the kit's path");

            var stage = content.Stages.Find(StageId);
            Assert.That(stage.Spawns.Max(s => s.At), Is.LessThan(path.Length), "every spawn comes before the end of the path");
            Assert.That(stage.Rings.Max(r => r.At), Is.LessThan(path.Length));
        }

        [Test]
        public void TheSampleEnemiesAndBossAreTheirOwn()
        {
            var enemies = DemoSceneBuilder.LoadContent().Enemies;

            Assert.That(enemies.Enemies.Select(e => e.Id), Is.EqualTo(EnemyIds));
            Assert.That(enemies.ContainsEnemy(EnemyCatalog.FighterId), Is.False);
            Assert.That(enemies.FindEnemy("dart").Gun, Is.Null, "darts only ram");
            Assert.That(enemies.FindEnemy("sweeper").Motion, Is.EqualTo(EnemyMotion.Cross));
            Assert.That(enemies.FindEnemy("sweeper").Gun, Is.Not.Null);
            Assert.That(enemies.FindEnemy("bunker").Motion, Is.EqualTo(EnemyMotion.Turret));
            Assert.That(enemies.FindEnemy("bunker").Health, Is.EqualTo(6));

            Assert.That(enemies.Bosses.Select(b => b.Id), Is.EqualTo(new[] { BossId }));
            Assert.That(enemies.ContainsBoss(EnemyCatalog.WardenId), Is.False);
            var boss = enemies.FindBoss(BossId);
            Assert.That(boss.Parts.Select(p => p.Id), Is.EqualTo(new[] { "leftHead", "middleHead", "rightHead", "heart" }));
            Assert.That(boss.Distance, Is.EqualTo(55f));
            Assert.That(boss.OrbitSpeed, Is.EqualTo(18f));
        }

        [Test]
        public void TheSampleTuningIsNotTheKits()
        {
            var spec = DemoSceneBuilder.LoadContent().Spec;

            Assert.That(spec.MoveSpeed, Is.EqualTo(MoveSpeed).And.Not.EqualTo(Spec.DefaultMoveSpeed));
            Assert.That(spec.Health, Is.EqualTo(6).And.Not.EqualTo(Spec.DefaultHealth));
            Assert.That(spec.ShotInterval, Is.EqualTo(0.09f).And.Not.EqualTo(Spec.DefaultShotInterval));
            Assert.That(spec.LockOnLimit, Is.EqualTo(8).And.Not.EqualTo(Spec.DefaultLockOnLimit));
            Assert.That(spec.BoostScale, Is.EqualTo(2.5f).And.Not.EqualTo(Spec.DefaultBoostScale));
            Assert.That(spec.RingHeal, Is.EqualTo(2).And.Not.EqualTo(Spec.DefaultRingHeal));
        }

        [Test]
        public void TheSampleViewIsNotTheKits()
        {
            var problems = new List<string>();

            var view = Bootstrap.LoadView(DemoSceneBuilder.LoadFiles(), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(view.CameraDistance, Is.EqualTo(CameraDistance).And.Not.EqualTo(ViewSpec.DefaultCameraDistance));
            Assert.That(view.CameraHeight, Is.EqualTo(3.5f).And.Not.EqualTo(ViewSpec.DefaultCameraHeight));
            Assert.That(view.CameraTiltDegrees, Is.EqualTo(22f).And.Not.EqualTo(ViewSpec.DefaultCameraTiltDegrees));
            Assert.That(view.GuideSpacing, Is.EqualTo(16f).And.Not.EqualTo(ViewSpec.DefaultGuideSpacing));
        }

        [Test]
        public void TheSampleInputActionsDriveTheKitControls()
        {
            using (var controls = Controls.Load(DemoSceneBuilder.LoadFiles()[ResourcePaths.InputActionsFile].text))
            {
                Assert.That(controls.Actions.name, Is.EqualTo("RailShooterDemoInput"));
                Assert.That(controls.Shot.bindings.Select(b => b.path), Has.Member("<Keyboard>/k"), "the sample adds K to shoot");
                Assert.That(controls.Shot.bindings.Select(b => b.path), Has.Member("<Keyboard>/j"), "the kit keys still work");
                Assert.That(controls.Roll.bindings.Select(b => b.path), Has.Member("<Keyboard>/l"));
                Assert.That(controls.Boost.bindings.Select(b => b.path), Has.Member("<Keyboard>/e"));
                Assert.That(controls.Brake.bindings.Select(b => b.path), Has.Member("<Keyboard>/q"));
                Assert.That(controls.Pause.bindings.Select(b => b.path), Is.EquivalentTo(new[] { "<Keyboard>/escape", "<Gamepad>/start" }));
            }
        }

        [Test]
        public void TheSampleSoundsAndFeedbackCoverEveryEvent()
        {
            var files = DemoSceneBuilder.LoadFiles();
            var problems = new List<string>();

            var sounds = Bootstrap.LoadSounds(files, problems);
            var feedback = Bootstrap.LoadFeedback(files, problems);

            Assert.That(problems, Is.Empty);
            Assert.That(sounds.Sounds.Select(s => s.Key), Is.EquivalentTo(SoundKeys.All));
            Assert.That(sounds.MaxVoices, Is.EqualTo(32).And.Not.EqualTo(Bootstrap.LoadSounds(ResourcePaths.NewFiles(), problems).MaxVoices));
            Assert.That(feedback.Feedbacks.Select(f => f.Key), Is.EquivalentTo(FeedbackKeys.All));
            Assert.That(feedback.Feedbacks.Select(f => f.Sound), Is.EquivalentTo(FeedbackKeys.All), "each big event also plays its own sound");
            Assert.That(feedback.Find(FeedbackKeys.PlayerHit).HitStop, Is.EqualTo(GameKit.Core.HitStopSpec.MediumId));
        }

        [Test]
        public void TheSampleTouchControlsNameOnlyKitActions()
        {
            var text = DemoSceneBuilder.LoadFiles()[ResourcePaths.TouchControlsFile].text;

            var spec = GameKit.Core.TouchControlsJson.Parse(text, ResourcePaths.TouchControlsFile);

            var actions = spec.Sticks.Select(s => s.Action).Concat(spec.Buttons.Select(b => b.Action));
            Assert.That(actions, Is.SubsetOf(Controls.ActionNames));
            Assert.That(actions, Has.Member(Controls.PauseAction));
        }
    }
}
