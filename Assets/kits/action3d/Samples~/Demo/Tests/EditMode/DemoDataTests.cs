using System.Collections.Generic;
using System.Linq;
using Action3D.Core;
using Action3D.Runtime;
using Action3D.Samples.Demo.Editor;
using NUnit.Framework;
using UnityEngine;

namespace Action3D.Samples.Demo.Tests
{
    // サンプルの JSON が読めて、キットの既定とは別のゲームとして読まれることを確かめる。どれかが読めずに既定へ戻ると、
    // キットのままのゲームが動いても気付けないため。
    public sealed class DemoDataTests
    {
        public const string HubId = "plaza";
        public static readonly string[] StageIds = { HubId, "ridge", "ruins" };
        public const int StarCount = 4;
        public const float RunSpeed = 10f;
        public const float CameraDistance = 8f;
        public static readonly System.Numerics.Vector3 HubStart = new System.Numerics.Vector3(0f, 0f, -6f);
        public static readonly string[] PauseKeys = { "<Keyboard>/escape", "<Gamepad>/start" };

        [Test]
        public void EverySampleFileIsInItsOwnResourcesFolder()
        {
            var files = DemoSceneBuilder.LoadFiles();

            var assets = ResourcePaths.DataFiles.Select(name => files[name]).ToArray();
            Assert.That(assets, Has.Length.EqualTo(7));
            Assert.That(assets, Has.All.Not.Null);
            Assert.That(assets, Is.Unique);
            Assert.That(files[ResourcePaths.StagesFile], Is.Not.SameAs(Resources.Load<TextAsset>(ResourcePaths.StagesPath)), "the kit files stay where they are");
            Assert.That(DemoSceneBuilder.ResourcesFolder, Is.Not.EqualTo(ResourcePaths.Folder));
        }

        [Test]
        public void TheSampleFilesReadWithoutProblems()
        {
            var files = DemoSceneBuilder.LoadFiles();
            var problems = new List<string>();

            var content = Bootstrap.LoadContent(files, problems);
            var orbit = Bootstrap.LoadOrbit(files, problems);

            var feedback = Bootstrap.LoadFeedback(files, problems);
            var sounds = Bootstrap.LoadSounds(files, problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content, Is.Not.SameAs(Content.Default), "the files were read, not replaced by the defaults");
            Assert.That(orbit, Is.Not.SameAs(OrbitSpec.Default));
            Assert.That(feedback.Feedbacks.Select(f => f.Key), Is.EquivalentTo(FeedbackKeys.All));
            Assert.That(sounds.Sounds.Select(s => s.Key), Is.EquivalentTo(SoundKeys.All));
            foreach (var entry in feedback.Feedbacks.Where(f => f.HasSound))
            {
                Assert.That(sounds.Find(entry.Sound), Is.Not.Null, entry.Key + " plays a sound the sample sounds.json has");
            }

            Assert.DoesNotThrow(() => new Game(content));
        }

        [Test]
        public void TheSampleSoundsAreNotTheKits()
        {
            var problems = new List<string>();

            var demo = Bootstrap.LoadSounds(DemoSceneBuilder.LoadFiles(), problems);
            var kit = Bootstrap.LoadSounds(ResourcePaths.NewFiles(), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(demo.MaxVoices, Is.EqualTo(12).And.Not.EqualTo(kit.MaxVoices));
            Assert.That(demo.Find(SoundKeys.Coin).PitchJitter, Is.EqualTo(0.1f).And.Not.EqualTo(kit.Find(SoundKeys.Coin).PitchJitter));
            Assert.That(demo.Find(SoundKeys.Coin).Volume, Is.EqualTo(0.8f));
        }

        [Test]
        public void TheSampleFeedbackIsNotTheKits()
        {
            var problems = new List<string>();

            var demo = Bootstrap.LoadFeedback(DemoSceneBuilder.LoadFiles(), problems);
            var kit = Bootstrap.LoadFeedback(ResourcePaths.NewFiles(), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(demo.Find(FeedbackKeys.EnemyStomped).HitStop, Is.EqualTo(GameKit.Core.HitStopSpec.MediumId));
            Assert.That(kit.Find(FeedbackKeys.EnemyStomped).HitStop, Is.EqualTo(GameKit.Core.HitStopSpec.LightId));
            Assert.That(demo.Find(FeedbackKeys.CoinTaken).HasRumble, Is.True);
        }

        [Test]
        public void TheSampleTuningIsNotTheKits()
        {
            var spec = DemoSceneBuilder.LoadContent().Spec;

            Assert.That(spec.RunSpeed, Is.EqualTo(RunSpeed).And.Not.EqualTo(Spec.DefaultRunSpeed));
            Assert.That(spec.JumpHeight, Is.EqualTo(3.5f).And.Not.EqualTo(Spec.DefaultJumpHeight));
            Assert.That(spec.AirJumps, Is.EqualTo(2).And.Not.EqualTo(Spec.DefaultAirJumps));
            Assert.That(spec.MaxHealth, Is.EqualTo(4).And.Not.EqualTo(Spec.DefaultMaxHealth));
            Assert.That(spec.Lives, Is.EqualTo(5).And.Not.EqualTo(Spec.DefaultLives));
            Assert.That(spec.CoinsPerHeal, Is.EqualTo(4).And.Not.EqualTo(Spec.DefaultCoinsPerHeal));
        }

        [Test]
        public void TheSampleCameraIsNotTheKits()
        {
            var orbit = DemoSceneBuilder.LoadOrbit();

            Assert.That(orbit.Distance, Is.EqualTo(CameraDistance).And.Not.EqualTo(OrbitSpec.DefaultDistance));
            Assert.That(orbit.StartPitch, Is.EqualTo(30f).And.Not.EqualTo(OrbitSpec.DefaultStartPitch));
            Assert.That(orbit.FocusHeight, Is.EqualTo(1.5f).And.Not.EqualTo(OrbitSpec.DefaultFocusHeight));
        }

        [Test]
        public void TheSampleEnemiesAreTheirOwn()
        {
            var enemies = DemoSceneBuilder.LoadContent().Enemies;

            Assert.That(enemies.Kinds.Select(k => k.Id), Is.EqualTo(new[] { "hopper", "thorn" }));
            Assert.That(enemies.Contains(EnemyCatalog.WalkerId), Is.False);
            Assert.That(enemies.Contains(EnemyCatalog.SpinyId), Is.False);
            Assert.That(enemies.Find("hopper").Stompable, Is.True);
            Assert.That(enemies.Find("hopper").ChaseSpeed, Is.EqualTo(5f));
            Assert.That(enemies.Find("thorn").Stompable, Is.False);
            Assert.That(enemies.Find("thorn").Damage, Is.EqualTo(2));
        }

        [Test]
        public void TheSampleStagesAreNotTheKits()
        {
            var world = DemoSceneBuilder.LoadContent().World;

            Assert.That(world.Stages.Select(s => s.Id), Is.EqualTo(StageIds));
            Assert.That(world.Hub.Id, Is.EqualTo(HubId).And.Not.EqualTo(WorldSpec.HubId));
            Assert.That(world.Hub.Start, Is.EqualTo(HubStart));
            Assert.That(world.TotalStars, Is.EqualTo(StarCount).And.Not.EqualTo(WorldSpec.Default.TotalStars));
            Assert.That(world.Hub.Doors.Select(d => (d.To, d.StarsNeeded)), Is.EqualTo(new[] { ("ridge", 0), ("ruins", 2) }));
            Assert.That(world.Find("ruins").Platforms.Select(p => p.Id), Is.EqualTo(new[] { "ruins.lift" }));
            Assert.That(world.Find("ridge").Enemies.Select(e => e.Kind), Is.EqualTo(new[] { "hopper" }));
        }

        [Test]
        public void TheSampleGameStartsInItsOwnHub()
        {
            var game = new Game(DemoSceneBuilder.LoadContent());

            Assert.That(game.Current.Id, Is.EqualTo(HubId));
            Assert.That(game.Player.Feet, Is.EqualTo(HubStart));
            Assert.That(game.Lives, Is.EqualTo(5));
        }

        [Test]
        public void TheSampleInputActionsDriveTheKitControls()
        {
            using (var controls = Controls.Load(DemoSceneBuilder.LoadFiles()[ResourcePaths.InputActionsFile].text))
            {
                Assert.That(controls.Actions.name, Is.EqualTo("Action3DDemoInput"));
                Assert.That(controls.Jump.bindings.Select(b => b.path), Has.Member("<Keyboard>/j"), "the sample adds J to jump");
                Assert.That(controls.Pound.bindings.Select(b => b.path), Has.Member("<Keyboard>/k"));
                Assert.That(controls.Pound.bindings.Select(b => b.path), Has.Member("<Gamepad>/buttonEast"));
                Assert.That(controls.Restart.bindings.Select(b => b.path), Has.Member("<Keyboard>/r"));
                Assert.That(controls.Pause, Is.Not.Null);
                Assert.That(controls.Pause.bindings.Select(b => b.path), Is.EquivalentTo(PauseKeys));
            }
        }
    }
}
