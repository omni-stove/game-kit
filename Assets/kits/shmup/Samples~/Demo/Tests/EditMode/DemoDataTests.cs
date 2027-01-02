using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shmup.Core;
using Shmup.Runtime;
using Shmup.Samples.Demo.Editor;
using UnityEngine;

namespace Shmup.Samples.Demo.Tests
{
    // サンプルの JSON が読めて、キットの既定とは別のゲームとして読まれることを確かめる。どれかが読めずに既定へ戻ると、
    // キットのままのゲームが動いても気付けないため。
    public sealed class DemoDataTests
    {
        public static readonly string[] PatternIds = { "petals", "needles", "curtain", "whirl", "storm", "finale" };
        public static readonly string[] EnemyIds = { "scout", "lancer", "bastion", "monolith" };
        public const string BossId = "monolith";
        public const int SpawnCount = 15;
        public const float FieldWidth = 352f;
        public const float FieldHeight = 480f;

        [Test]
        public void EverySampleFileIsInItsOwnResourcesFolder()
        {
            var files = DemoSceneBuilder.LoadFiles();

            var assets = ResourcePaths.DataFiles.Select(name => files[name]).ToArray();
            Assert.That(assets, Has.Length.EqualTo(8));
            Assert.That(assets, Has.All.Not.Null);
            Assert.That(assets, Is.Unique);
            Assert.That(files[ResourcePaths.StageFile], Is.Not.SameAs(Resources.Load<TextAsset>(ResourcePaths.StagePath)), "the kit files stay where they are");
            Assert.That(DemoSceneBuilder.ResourcesFolder, Is.Not.EqualTo(ResourcePaths.Folder));
        }

        [Test]
        public void TheSampleFilesReadWithoutProblems()
        {
            var problems = new List<string>();

            var content = Bootstrap.LoadContent(DemoSceneBuilder.LoadFiles(), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content, Is.Not.SameAs(Content.Default), "the files were read, not replaced by the defaults");
            Assert.DoesNotThrow(() => new Game(content));
        }

        [Test]
        public void TheSampleFeedbackReadsWithoutProblemsAndIsNotTheKits()
        {
            var problems = new List<string>();

            var feedback = Bootstrap.LoadFeedback(DemoSceneBuilder.LoadFiles(), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(feedback.Feedbacks.Select(f => f.Key), Is.EquivalentTo(FeedbackKeys.All));
            Assert.That(feedback.Find(FeedbackKeys.PlayerHit).HitStop, Is.EqualTo("heavy"));
            Assert.That(Bootstrap.LoadFeedback(ResourcePaths.NewFiles(), problems).Find(FeedbackKeys.PlayerHit).HitStop, Is.EqualTo("medium"));
            Assert.That(feedback.Find(FeedbackKeys.EnemyKilled).Sound, Is.EqualTo(SoundKeys.EnemyDown));
        }

        [Test]
        public void TheSampleSoundsReadWithoutProblemsAndAreNotTheKits()
        {
            var problems = new List<string>();

            var sounds = Bootstrap.LoadSounds(DemoSceneBuilder.LoadFiles(), problems);
            var feedback = Bootstrap.LoadFeedback(DemoSceneBuilder.LoadFiles(), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(sounds.Sounds.Select(s => s.Key), Is.EquivalentTo(SoundKeys.All));
            foreach (var entry in feedback.Feedbacks.Where(f => f.HasSound))
            {
                Assert.That(sounds.Find(entry.Sound), Is.Not.Null, entry.Key + " plays a sound the sample has");
            }

            Assert.That(sounds.MaxVoices, Is.EqualTo(12));
            Assert.That(sounds.MaxVoices, Is.Not.EqualTo(Bootstrap.LoadSounds(ResourcePaths.NewFiles(), problems).MaxVoices));
        }

        [Test]
        public void TheSampleTouchControlsDriveTheSampleControls()
        {
            var files = DemoSceneBuilder.LoadFiles();
            var touch = files[ResourcePaths.TouchControlsFile];
            var spec = GameKit.Core.TouchControlsJson.Parse(touch.text, touch.name);

            using (var controls = Controls.Load(files[ResourcePaths.InputActionsFile].text))
            {
                foreach (var action in spec.Sticks.Select(s => s.Action).Concat(spec.Buttons.Select(b => b.Action)))
                {
                    Assert.That(controls.Actions.FindAction(action), Is.Not.Null, action);
                }
            }

            Assert.That(spec.FindStick("move").Area.Radius, Is.EqualTo(0.14f));
        }

        [Test]
        public void TheSampleTuningIsNotTheKits()
        {
            var spec = DemoSceneBuilder.LoadContent().Spec;

            Assert.That(spec.FieldWidth, Is.EqualTo(FieldWidth).And.Not.EqualTo(Spec.DefaultFieldWidth));
            Assert.That(spec.FieldHeight, Is.EqualTo(FieldHeight).And.Not.EqualTo(Spec.DefaultFieldHeight));
            Assert.That(spec.PlayerStart, Is.EqualTo(new System.Numerics.Vector2(176f, 40f)).And.Not.EqualTo(Spec.DefaultPlayerStart));
            Assert.That(spec.MoveSpeed, Is.EqualTo(270f).And.Not.EqualTo(Spec.DefaultMoveSpeed));
            Assert.That(spec.FocusSpeed, Is.EqualTo(90f).And.Not.EqualTo(Spec.DefaultFocusSpeed));
            Assert.That(spec.Lives, Is.EqualTo(2).And.Not.EqualTo(Spec.DefaultLives));
            Assert.That(spec.Bombs, Is.EqualTo(2).And.Not.EqualTo(Spec.DefaultBombs));
            Assert.That(spec.GrazeScore, Is.EqualTo(25).And.Not.EqualTo(Spec.DefaultGrazeScore));
            Assert.That(spec.PhaseClearsBullets, Is.False.And.Not.EqualTo(Spec.DefaultPhaseClearsBullets));
            Assert.That(spec.Shot.Count, Is.EqualTo(5).And.Not.EqualTo(ShotSpec.DefaultWide.Count));
            Assert.That(spec.FocusShot.Count, Is.EqualTo(3).And.Not.EqualTo(ShotSpec.DefaultFocused.Count));
        }

        [Test]
        public void TheSamplePatternsAreTheirOwn()
        {
            var patterns = DemoSceneBuilder.LoadContent().Patterns;

            Assert.That(patterns.Patterns.Select(p => p.Id), Is.EqualTo(PatternIds));
            Assert.That(patterns.Contains(PatternCatalog.OpeningId), Is.False);
            Assert.That(patterns.Find("petals").Kind, Is.EqualTo(PatternKind.Ring));
            Assert.That(patterns.Find("petals").Count, Is.EqualTo(12));
            Assert.That(patterns.Find("petals").AngularVelocity, Is.EqualTo(25f));
            Assert.That(patterns.Find("needles").Spread, Is.EqualTo(20f));
            Assert.That(patterns.Find("whirl").Spin, Is.EqualTo(-14f));
            Assert.That(patterns.Find("finale").Steps.Select(s => s.PatternId), Is.EqualTo(new[] { "whirl", "petals", "needles" }));
        }

        [Test]
        public void TheSampleEnemiesAreTheirOwn()
        {
            var content = DemoSceneBuilder.LoadContent();

            Assert.That(content.Enemies.Kinds.Select(k => k.Id), Is.EqualTo(EnemyIds));
            Assert.That(content.Enemies.Contains(EnemyCatalog.DroneId), Is.False);
            Assert.That(content.Enemies.Find("scout").Phases.Single().PatternId, Is.EqualTo("needles"));
            Assert.That(content.Enemies.Find("lancer").Phases.Single().Health, Is.EqualTo(8));
            Assert.That(content.Enemies.Find(BossId).Phases.Select(p => p.PatternId), Is.EqualTo(new[] { "storm", "whirl", "finale" }));
            Assert.That(content.Enemies.Find(BossId).NameKey, Is.EqualTo("shmup.demo.enemy.monolith"));
        }

        [Test]
        public void TheSampleStageIsNotTheKits()
        {
            var stage = DemoSceneBuilder.LoadContent().Stage;

            Assert.That(stage.Spawns.Count, Is.EqualTo(SpawnCount).And.Not.EqualTo(StageSpec.Default.Spawns.Count));
            Assert.That(stage.Spawns.Select(s => s.EnemyId).Distinct(), Is.EquivalentTo(new[] { "scout", "lancer", "bastion" }));
            Assert.That(stage.Boss.EnemyId, Is.EqualTo(BossId));
            Assert.That(stage.Boss.At, Is.EqualTo(3f));
        }

        [Test]
        public void TheSampleInputActionsDriveTheKitControls()
        {
            using (var controls = Controls.Load(DemoSceneBuilder.LoadFiles()[ResourcePaths.InputActionsFile].text))
            {
                Assert.That(controls.Actions.name, Is.EqualTo("ShmupDemoInput"));
                Assert.That(controls.Shot.bindings.Select(b => b.path), Has.Member("<Keyboard>/space"), "the sample adds Space to shoot");
                Assert.That(controls.Bomb.bindings.Select(b => b.path), Has.Member("<Keyboard>/b"));
                Assert.That(controls.Focus.bindings.Select(b => b.path), Has.Member("<Keyboard>/c"));
                Assert.That(controls.Restart.bindings.Select(b => b.path), Has.Member("<Keyboard>/enter"));
                Assert.That(controls.Pause.bindings.Select(b => b.path), Is.EquivalentTo(new[] { "<Keyboard>/escape", "<Gamepad>/start" }));
                Assert.That(controls.Restart.bindings.Select(b => b.path), Has.No.Member("<Gamepad>/start"), "Start opens the pause");
            }
        }
    }
}
