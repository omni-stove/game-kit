using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TopDown.Core;
using TopDown.Runtime;
using TopDown.Samples.Demo.Editor;
using UnityEngine;

namespace TopDown.Samples.Demo.Tests
{
    // サンプルの JSON が読めて、キットの既定とは別のゲームとして読まれることを確かめる。どれかが読めずに既定へ戻ると、
    // キットのままのゲームが動いても気付けないため。
    public sealed class TopDownDemoDataTests
    {
        public static readonly string[] RoomIds = { "gate", "corridor", "ossuary", "sanctum" };
        public const int EnemyCount = 13;

        [Test]
        public void EverySampleFileIsInItsOwnResourcesFolder()
        {
            var files = TopDownDemoSceneBuilder.LoadFiles();

            var assets = new[] { files.Tuning, files.Stamina, files.Enemies, files.Behaviors, files.Rooms, files.InputActions };
            Assert.That(assets, Has.All.Not.Null);
            Assert.That(assets, Is.Unique);
            Assert.That(files.Rooms, Is.Not.SameAs(Resources.Load<TextAsset>(TopDownResources.RoomsPath)), "the kit files stay where they are");
            Assert.That(TopDownDemoSceneBuilder.ResourcesFolder, Is.Not.EqualTo(TopDownResources.Folder));
        }

        [Test]
        public void TheSampleFilesReadWithoutProblems()
        {
            var problems = new List<string>();

            var content = TopDownBootstrap.LoadContent(TopDownDemoSceneBuilder.LoadFiles(), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content, Is.Not.SameAs(TopDownContent.Default), "the files were read, not replaced by the defaults");
            Assert.DoesNotThrow(() => new TopDownGame(content).Start());
        }

        [Test]
        public void TheSampleTuningIsNotTheKits()
        {
            var spec = TopDownDemoSceneBuilder.LoadContent().Spec;

            Assert.That(spec.MoveSpeed, Is.EqualTo(7.5f).And.Not.EqualTo(TopDownSpec.DefaultMoveSpeed));
            Assert.That(spec.PlayerMaxHealth, Is.EqualTo(140).And.Not.EqualTo(TopDownSpec.DefaultPlayerMaxHealth));
            Assert.That(spec.DodgeCharges, Is.EqualTo(3).And.Not.EqualTo(TopDownSpec.DefaultDodgeCharges));
            Assert.That(spec.Attack.Damage, Is.EqualTo(26).And.Not.EqualTo(TopDownSpec.DefaultAttackDamage));
            Assert.That(spec.TimeLimitSeconds, Is.EqualTo(420f).And.Not.EqualTo(TopDownSpec.DefaultTimeLimitSeconds));
            Assert.That(spec.ScorePerRoom, Is.EqualTo(5).And.Not.EqualTo(TopDownSpec.DefaultScorePerRoom));
            Assert.That(spec.CameraOffset, Is.EqualTo(new System.Numerics.Vector3(0f, 18f, -9f)).And.Not.EqualTo(TopDownSpec.DefaultCameraOffset));
        }

        [Test]
        public void TheSampleStaminaIsNotTheKits()
        {
            var stamina = TopDownDemoSceneBuilder.LoadContent().Stamina;

            Assert.That(stamina.Max, Is.EqualTo(80f).And.Not.EqualTo(TopDownUses.DefaultStamina.Max));
            Assert.That(stamina.CostOf(TopDownUses.Dodge), Is.EqualTo(20f).And.Not.EqualTo(TopDownUses.DefaultDodgeCost));
            Assert.That(stamina.CostOf(TopDownUses.Attack), Is.EqualTo(12f).And.Not.EqualTo(TopDownUses.DefaultAttackCost));
        }

        [Test]
        public void TheSampleEnemiesAndTheirTreesAreTheirOwn()
        {
            var content = TopDownDemoSceneBuilder.LoadContent();

            Assert.That(content.Enemies.Kinds.Select(k => k.Id), Is.EqualTo(new[] { "brute", "skitter", "warden" }));
            Assert.That(content.Enemies.Contains(TopDownEnemyCatalog.GruntId), Is.False);
            Assert.That(content.Enemies.Find("brute").MaxHealth, Is.EqualTo(130));
            Assert.That(content.Enemies.Find("warden").BehaviorId, Is.EqualTo("keeper"));
            Assert.That(content.Enemies.Find("warden").Attack.StatusEffect.KindId, Is.EqualTo("burn"));
            Assert.That(content.Behaviors.Select(t => t.Id), Is.EqualTo(new[] { "brute", "skitter", "keeper" }));
        }

        [Test]
        public void TheSampleRoomsAreNotTheKits()
        {
            var layout = TopDownDemoSceneBuilder.LoadContent().Layout;

            Assert.That(layout.Rooms.Select(r => r.Id), Is.EqualTo(RoomIds));
            Assert.That(layout.Rooms.Count, Is.Not.EqualTo(TopDownLayoutSpec.DefaultRooms.Count));
            Assert.That(layout.EnemyCount, Is.EqualTo(EnemyCount).And.Not.EqualTo(TopDownLayoutSpec.Default.EnemyCount));
            Assert.That(layout.DoorWidth, Is.EqualTo(1.8f));
            Assert.That(layout.PlayerSpawn, Is.EqualTo(new System.Numerics.Vector2(0f, -4f)));
        }

        [Test]
        public void TheSampleInputActionsDriveTheKitControls()
        {
            using (var controls = TopDownControls.Load(TopDownDemoSceneBuilder.LoadFiles().InputActions.text))
            {
                Assert.That(controls.Actions.name, Is.EqualTo("TopDownDemoInput"));
                Assert.That(controls.Move.bindings.Select(b => b.path), Has.Member("<Keyboard>/upArrow"), "the sample adds the arrow keys");
                Assert.That(controls.Attack.bindings.Select(b => b.path), Has.Member("<Keyboard>/k"));
            }
        }
    }
}
