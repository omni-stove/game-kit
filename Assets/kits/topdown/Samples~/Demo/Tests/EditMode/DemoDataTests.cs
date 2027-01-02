using System.Collections.Generic;
using System.Linq;
using GameKit.Core;
using NUnit.Framework;
using TopDown.Core;
using TopDown.Runtime;
using TopDown.Samples.Demo.Editor;
using UnityEngine;

namespace TopDown.Samples.Demo.Tests
{
    // サンプルの JSON が読めて、キットの既定とは別のゲームとして読まれることを確かめる。どれかが読めずに既定へ戻ると、
    // キットのままのゲームが動いても気付けないため。
    public sealed class DemoDataTests
    {
        public static readonly string[] RoomIds = { "gate", "corridor", "ossuary", "sanctum" };
        public const int EnemyCount = 13;
        public static readonly string[] PauseBindings = { "<Keyboard>/escape", "<Gamepad>/start" };

        [Test]
        public void EverySampleFileIsInItsOwnResourcesFolder()
        {
            var files = DemoSceneBuilder.LoadFiles();

            var assets = ResourcePaths.FileNames.Select(files.Get).ToArray();
            Assert.That(assets, Has.All.Not.Null);
            Assert.That(assets, Is.Unique);
            Assert.That(files[ResourcePaths.RoomsFile], Is.Not.SameAs(Resources.Load<TextAsset>(ResourcePaths.RoomsPath)), "the kit files stay where they are");
            Assert.That(DemoSceneBuilder.ResourcesFolder, Is.Not.EqualTo(ResourcePaths.Folder));
        }

        [Test]
        public void TheSampleFilesReadWithoutProblems()
        {
            var problems = new List<string>();

            var content = Bootstrap.LoadContent(DemoSceneBuilder.LoadFiles(), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content, Is.Not.SameAs(Content.Default), "the files were read, not replaced by the defaults");
            Assert.DoesNotThrow(() => new Game(content).Start());
        }

        [Test]
        public void TheSampleTuningIsNotTheKits()
        {
            var spec = DemoSceneBuilder.LoadContent().Spec;

            Assert.That(spec.MoveSpeed, Is.EqualTo(7.5f).And.Not.EqualTo(Spec.DefaultMoveSpeed));
            Assert.That(spec.PlayerMaxHealth, Is.EqualTo(140).And.Not.EqualTo(Spec.DefaultPlayerMaxHealth));
            Assert.That(spec.DodgeCharges, Is.EqualTo(3).And.Not.EqualTo(Spec.DefaultDodgeCharges));
            Assert.That(spec.Attack.Damage, Is.EqualTo(26).And.Not.EqualTo(Spec.DefaultAttackDamage));
            Assert.That(spec.TimeLimitSeconds, Is.EqualTo(420f).And.Not.EqualTo(Spec.DefaultTimeLimitSeconds));
            Assert.That(spec.ScorePerRoom, Is.EqualTo(5).And.Not.EqualTo(Spec.DefaultScorePerRoom));
            Assert.That(spec.CameraOffset, Is.EqualTo(new System.Numerics.Vector3(0f, 18f, -9f)).And.Not.EqualTo(Spec.DefaultCameraOffset));
        }

        [Test]
        public void TheSampleStaminaIsNotTheKits()
        {
            var stamina = DemoSceneBuilder.LoadContent().Stamina;

            Assert.That(stamina.Max, Is.EqualTo(80f).And.Not.EqualTo(Uses.DefaultStamina.Max));
            Assert.That(stamina.CostOf(Uses.Dodge), Is.EqualTo(20f).And.Not.EqualTo(Uses.DefaultDodgeCost));
            Assert.That(stamina.CostOf(Uses.Attack), Is.EqualTo(12f).And.Not.EqualTo(Uses.DefaultAttackCost));
        }

        [Test]
        public void TheSampleEnemiesAndTheirTreesAreTheirOwn()
        {
            var content = DemoSceneBuilder.LoadContent();

            Assert.That(content.Enemies.Kinds.Select(k => k.Id), Is.EqualTo(new[] { "brute", "skitter", "warden" }));
            Assert.That(content.Enemies.Contains(EnemyCatalog.GruntId), Is.False);
            Assert.That(content.Enemies.Find("brute").MaxHealth, Is.EqualTo(130));
            Assert.That(content.Enemies.Find("warden").BehaviorId, Is.EqualTo("keeper"));
            Assert.That(content.Enemies.Find("warden").Attack.StatusEffect.KindId, Is.EqualTo("burn"));
            Assert.That(content.Behaviors.Select(t => t.Id), Is.EqualTo(new[] { "brute", "skitter", "keeper" }));
        }

        [Test]
        public void TheSampleRoomsAreNotTheKits()
        {
            var layout = DemoSceneBuilder.LoadContent().Layout;

            Assert.That(layout.Rooms.Select(r => r.Id), Is.EqualTo(RoomIds));
            Assert.That(layout.Rooms.Count, Is.Not.EqualTo(LayoutSpec.DefaultRooms.Count));
            Assert.That(layout.EnemyCount, Is.EqualTo(EnemyCount).And.Not.EqualTo(LayoutSpec.Default.EnemyCount));
            Assert.That(layout.DoorWidth, Is.EqualTo(1.8f));
            Assert.That(layout.PlayerSpawn, Is.EqualTo(new System.Numerics.Vector2(0f, -4f)));
        }

        [Test]
        public void TheSampleInputActionsDriveTheKitControls()
        {
            using (var controls = Controls.Load(DemoSceneBuilder.LoadFiles()[ResourcePaths.InputActionsFile].text))
            {
                Assert.That(controls.Actions.name, Is.EqualTo("TopDownDemoInput"));
                Assert.That(controls.Move.bindings.Select(b => b.path), Has.Member("<Keyboard>/upArrow"), "the sample adds the arrow keys");
                Assert.That(controls.Attack.bindings.Select(b => b.path), Has.Member("<Keyboard>/k"));
                Assert.That(controls.Pause.bindings.Select(b => b.path), Is.EquivalentTo(PauseBindings), "Escape and the gamepad Start pause the sample");
            }
        }

        [Test]
        public void TheSampleFeedbackReadsWithoutProblemsAndIsNotTheKits()
        {
            var problems = new List<string>();

            var spec = Bootstrap.LoadFeedback(DemoSceneBuilder.LoadFiles(), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(spec, Is.Not.SameAs(Feedbacks.Default), "the file was read, not replaced by the defaults");
            Assert.That(spec.Feedbacks.Select(f => f.Key), Is.EqualTo(Feedbacks.Keys));
            Assert.That(spec.Find(Feedbacks.AttackHit).HitStop, Is.EqualTo(HitStopSpec.MediumId).And.Not.EqualTo(Feedbacks.Default.Find(Feedbacks.AttackHit).HitStop));
            Assert.That(spec.Find(Feedbacks.EnemyKilled).HitStop, Is.EqualTo(HitStopSpec.HeavyId));
            foreach (var entry in spec.Feedbacks.Where(f => f.HasHitStop))
            {
                Assert.That(HitStopSpec.Default.Find(entry.HitStop), Is.Not.Null, entry.Key + " names a built-in hit stop strength");
            }
        }

        [Test]
        public void TheSampleSoundsReadWithoutProblemsAndAreNotTheKits()
        {
            var problems = new List<string>();
            var files = DemoSceneBuilder.LoadFiles();

            var spec = Bootstrap.LoadSounds(files, problems);

            Assert.That(problems, Is.Empty);
            Assert.That(spec, Is.Not.SameAs(SoundKeys.Default), "the file was read, not replaced by the defaults");
            Assert.That(spec.Sounds.Select(s => s.Key), Is.EqualTo(SoundKeys.Keys));
            Assert.That(spec.MaxVoices, Is.EqualTo(20).And.Not.EqualTo(SoundKeys.Default.MaxVoices));
            Assert.That(spec.Find(SoundKeys.EnemyHit).MaxVoices, Is.EqualTo(5).And.Not.EqualTo(SoundKeys.Default.Find(SoundKeys.EnemyHit).MaxVoices));
            foreach (var entry in Bootstrap.LoadFeedback(files, problems).Feedbacks.Where(f => f.HasSound))
            {
                Assert.That(spec.Find(entry.Sound), Is.Not.Null, entry.Key + " plays a sound of the sample sounds.json");
            }
        }

        [Test]
        public void TheSampleTouchControlsDriveTheKitActions()
        {
            var text = DemoSceneBuilder.LoadFiles()[ResourcePaths.TouchControlsFile].text;

            var spec = TouchControlsJson.Parse(text, ResourcePaths.TouchControlsFile);

            Assert.That(spec.Sticks.Select(s => s.Action), Is.EqualTo(new[] { Controls.MoveAction }));
            Assert.That(spec.Buttons.Select(b => b.Action), Is.EqualTo(new[] { Controls.AttackAction, Controls.DodgeAction, Controls.PauseAction }));
            Assert.That(spec.Sticks[0].Area.Radius, Is.EqualTo(0.15f), "the sample stick is larger than the kit's");
        }
    }
}
