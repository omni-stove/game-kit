using System.Collections.Generic;
using System.Linq;
using Brawler.Core;
using Brawler.Runtime;
using Brawler.Samples.Demo.Editor;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;

namespace Brawler.Samples.Demo.Tests
{
    // サンプルの JSON が読めて、キットの既定とは別のゲームとして読まれることを確かめる。どれかが読めずに既定へ戻ると、
    // キットのままのゲームが動いても気付けないため。
    public sealed class DemoDataTests
    {
        public const string StageId = "harbor";
        public static readonly string[] SectionIds = { "pier", "warehouse", "crane", "dock" };
        public static readonly string[] LightChain = { "palm1", "palm2", "elbow", "uppercut" };
        public const int EnemyCount = 16;
        public const float CameraHeight = 4.2f;
        public const float FieldOfView = 34f;

        [Test]
        public void EverySampleFileIsInItsOwnResourcesFolder()
        {
            var files = DemoSceneBuilder.LoadFiles();

            var assets = ResourcePaths.DataFiles.Select(name => files[name]).ToArray();
            Assert.That(assets, Has.Length.EqualTo(8));
            Assert.That(assets, Has.All.Not.Null);
            Assert.That(assets, Is.Unique);
            Assert.That(files[ResourcePaths.StagesFile], Is.Not.SameAs(Resources.Load<TextAsset>(ResourcePaths.StagesPath)), "the kit files stay where they are");
            Assert.That(files[ResourcePaths.MovesFile], Is.Not.SameAs(Resources.Load<TextAsset>(ResourcePaths.MovesPath)));
            Assert.That(DemoSceneBuilder.ResourcesFolder, Is.Not.EqualTo(ResourcePaths.Folder));
        }

        [Test]
        public void TheSampleFilesReadWithoutProblems()
        {
            var files = DemoSceneBuilder.LoadFiles();
            var problems = new List<string>();

            var content = Bootstrap.LoadContent(files, problems);
            Bootstrap.LoadView(files, problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content, Is.Not.SameAs(Content.Default), "the files were read, not replaced by the defaults");
            Assert.That(content.Moves, Is.Not.SameAs(MoveCatalog.Default));
            Assert.That(content.Enemies, Is.Not.SameAs(EnemyCatalog.Default));
            Assert.That(content.Stages, Is.Not.SameAs(StageCatalog.Default));
            Assert.DoesNotThrow(() => new Game(content, StageId, new HitStop(HitStopSpec.Default, new TimeScaleArbitration()), SlowMotion.On, false));
        }

        [Test]
        public void TheSampleMovesAreNotTheKits()
        {
            var moves = DemoSceneBuilder.LoadContent().Moves;

            Assert.That(moves.ChainFrom(moves.Light).Select(m => m.Id), Is.EqualTo(LightChain));
            Assert.That(
                moves.ChainFrom(moves.Light).Count,
                Is.Not.EqualTo(MoveCatalog.Default.ChainFrom(MoveCatalog.Default.Light).Count),
                "the light combo is longer than the kit's");
            Assert.That(moves.JumpAttack.Id, Is.EqualTo("diveKick"));
            Assert.That(moves.DashAttack.Id, Is.EqualTo("shoulder"));
            Assert.That(moves.DashAttack.Advance, Is.EqualTo(6.5f));
            Assert.That(moves.Grab.Id, Is.EqualTo("suplex"));
            Assert.That(moves.Grab.Damage, Is.EqualTo(16));
            Assert.That(moves.Special.Id, Is.EqualTo("cyclone"));
            Assert.That(moves.Special.HealthCost, Is.EqualTo(12));
            Assert.That(moves.Special.Invincible, Is.EqualTo(14));
            foreach (var kitMove in MoveCatalog.Default.Moves)
            {
                Assert.That(moves.Find(kitMove.Id), Is.Null, kitMove.Id);
            }
        }

        [Test]
        public void TheSampleEnemiesAreTheirOwn()
        {
            var enemies = DemoSceneBuilder.LoadContent().Enemies;

            Assert.That(enemies.Enemies.Select(e => e.Id), Is.EqualTo(new[] { "deckhand", "docker", "cutter", "foreman" }));
            foreach (var kitEnemy in EnemyCatalog.Default.Enemies)
            {
                Assert.That(enemies.Find(kitEnemy.Id), Is.Null, kitEnemy.Id);
            }

            Assert.That(enemies.Find("deckhand").Attack, Is.EqualTo("swipe"));
            Assert.That(enemies.Find("cutter").Attack, Is.EqualTo("lunge"));
            Assert.That(enemies.Find("foreman").Health, Is.EqualTo(260));
            Assert.That(enemies.Find("foreman").Grabbable, Is.False);
            Assert.That(enemies.Attackers, Is.EqualTo(3).And.Not.EqualTo(EnemyCatalog.DefaultAttackers));
            Assert.That(enemies.WaitDistance, Is.EqualTo(3f).And.Not.EqualTo(EnemyCatalog.DefaultWaitDistance));
        }

        [Test]
        public void TheSampleStageIsNotTheKits()
        {
            var stages = DemoSceneBuilder.LoadContent().Stages;

            Assert.That(stages.Stages.Select(s => s.Id), Is.EqualTo(new[] { StageId }));
            Assert.That(StageCatalog.Default.Find(StageId), Is.Null);
            var stage = stages.Find(StageId);
            Assert.That(stage.Sections.Select(s => s.Id), Is.EqualTo(SectionIds));
            Assert.That(stage.Right, Is.EqualTo(54f).And.Not.EqualTo(StageCatalog.Default.Stages[0].Right));
            Assert.That(stage.Sections.Last().HasBoss, Is.True);
            Assert.That(stage.Sections.SelectMany(s => s.Waves).Sum(w => w.Enemies.Count), Is.EqualTo(EnemyCount));
            Assert.That(stages.Items.Select(i => i.Id), Is.EqualTo(new[] { "fish", "chowder", "pearl" }));
            Assert.That(stages.Lives, Is.EqualTo(3).And.Not.EqualTo(StageCatalog.DefaultLives));
        }

        [Test]
        public void TheSampleTuningAndViewAreNotTheKits()
        {
            var tuning = DemoSceneBuilder.LoadContent().Tuning;
            var view = DemoSceneBuilder.LoadView();

            Assert.That(tuning.WalkSpeed, Is.EqualTo(3.6f).And.Not.EqualTo(Tuning.DefaultWalkSpeed));
            Assert.That(tuning.RunSpeed, Is.EqualTo(7.2f).And.Not.EqualTo(Tuning.DefaultRunSpeed));
            Assert.That(tuning.LaneDepth, Is.EqualTo(4f).And.Not.EqualTo(Tuning.DefaultLaneDepth));
            Assert.That(tuning.MaxHealth, Is.EqualTo(120).And.Not.EqualTo(Tuning.DefaultMaxHealth));
            Assert.That(view.CameraHeight, Is.EqualTo(CameraHeight).And.Not.EqualTo(ViewSpec.DefaultCameraHeight));
            Assert.That(view.FieldOfView, Is.EqualTo(FieldOfView).And.Not.EqualTo(ViewSpec.DefaultFieldOfView));
        }

        [Test]
        public void TheSampleInputActionsDriveTheKitControls()
        {
            using (var controls = Controls.Load(DemoSceneBuilder.LoadFiles()[ResourcePaths.InputActionsFile].text))
            {
                Assert.That(controls.Actions.name, Is.EqualTo("BrawlerDemoInput"));
                Assert.That(controls.Attack.bindings.Select(b => b.path), Has.Member("<Keyboard>/z"), "the sample adds keys of its own");
                Assert.That(controls.Jump.bindings.Select(b => b.path), Has.Member("<Keyboard>/x"));
                Assert.That(controls.Grab.bindings.Select(b => b.path), Has.Member("<Keyboard>/c"));
                Assert.That(controls.Special.bindings.Select(b => b.path), Has.Member("<Keyboard>/v"));
                Assert.That(controls.Restart.bindings.Select(b => b.path), Has.Member("<Keyboard>/r"));
                Assert.That(controls.Pause.bindings.Select(b => b.path), Is.EquivalentTo(new[] { "<Keyboard>/escape", "<Gamepad>/start" }));
            }
        }

        [Test]
        public void TheSampleSoundsNameEveryKitKeyWithTheirOwnValues()
        {
            var files = DemoSceneBuilder.LoadFiles();

            var sounds = Bootstrap.LoadSounds(files);

            Assert.That(sounds.Sounds.Select(s => s.Key), Is.EquivalentTo(SoundKeys.All));
            Assert.That(sounds.MaxVoices, Is.EqualTo(20).And.Not.EqualTo(Bootstrap.LoadSounds(ResourcePaths.NewFiles()).MaxVoices));
            Assert.That(sounds.Find(SoundKeys.Hit).MaxVoices, Is.EqualTo(5));
        }

        [Test]
        public void TheSampleFeedbackRumblesOnBigEventsAndPlaysSoundsThatExist()
        {
            var files = DemoSceneBuilder.LoadFiles();

            var feedback = Bootstrap.LoadFeedback(files);
            var sounds = Bootstrap.LoadSounds(files);

            Assert.That(feedback.Feedbacks.Select(f => f.Key), Is.EquivalentTo(new[]
            {
                SoundKeys.Special, SoundKeys.LifeLost, SoundKeys.SectionCleared, SoundKeys.Won, SoundKeys.Lost,
            }));
            foreach (var entry in feedback.Feedbacks)
            {
                Assert.That(entry.HasRumble, Is.True, entry.Key);
                Assert.That(entry.HasHitStop, Is.False, entry.Key);
                Assert.That(sounds.Find(entry.Sound), Is.Not.Null, entry.Key);
            }
        }
    }
}
