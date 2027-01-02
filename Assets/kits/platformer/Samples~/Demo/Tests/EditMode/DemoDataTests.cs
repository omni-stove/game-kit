using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Platformer.Core;
using Platformer.Runtime;
using Platformer.Samples.Demo.Editor;
using UnityEngine;

namespace Platformer.Samples.Demo.Tests
{
    // サンプルの JSON が読めて、キットの既定とは別のゲームとして読まれることを確かめる。どれかが読めずに既定へ戻ると、
    // キットのままのゲームが動いても気付けないため。
    public sealed class DemoDataTests
    {
        public const string StartRoomId = "cellar";
        public const string GoalRoomId = "summit";

        public static readonly string[] RoomIds = { StartRoomId, "bluff", "chasm", "chimney", GoalRoomId };

        public static readonly string[] AbilityOrder = { AbilityCatalog.DoubleJumpId, AbilityCatalog.DashId, AbilityCatalog.WallJumpId };

        [Test]
        public void EverySampleFileIsInItsOwnResourcesFolder()
        {
            var files = DemoSceneBuilder.LoadFiles();

            var assets = ResourcePaths.DataFiles.Select(name => files[name]).ToArray();
            Assert.That(assets, Has.Length.EqualTo(8));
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
            Assert.DoesNotThrow(() => _ = new Game(content));
        }

        [Test]
        public void TheSampleTuningIsNotTheKits()
        {
            var spec = DemoSceneBuilder.LoadContent().Spec;

            Assert.That(spec.PlayerMaxHealth, Is.EqualTo(3).And.Not.EqualTo(Spec.DefaultPlayerMaxHealth));
            Assert.That(spec.InvulnerableSeconds, Is.EqualTo(1.5f).And.Not.EqualTo(Spec.DefaultInvulnerableSeconds));
            Assert.That(spec.AttackReach, Is.EqualTo(1.5f).And.Not.EqualTo(Spec.DefaultAttackReach));
            Assert.That(spec.AttackDamage, Is.EqualTo(2).And.Not.EqualTo(Spec.DefaultAttackDamage));
            Assert.That(spec.SpikeDamage, Is.EqualTo(2).And.Not.EqualTo(Spec.DefaultSpikeDamage));
            Assert.That(spec.CameraHeight, Is.EqualTo(10f).And.Not.EqualTo(Spec.DefaultCameraHeight));
        }

        [Test]
        public void TheSampleRoomsAreNotTheKits()
        {
            var map = DemoSceneBuilder.LoadContent().Map;

            Assert.That(map.Rooms.Select(r => r.Id), Is.EqualTo(RoomIds));
            Assert.That(map.StartRoom, Is.EqualTo(StartRoomId).And.Not.EqualTo(MapSpec.Default.StartRoom));
            Assert.That(map.Goal, Is.EqualTo(GoalRoomId).And.Not.EqualTo(MapSpec.Default.Goal));
            Assert.That(map.Rooms.Select(r => r.Id).Intersect(MapSpec.Default.Rooms.Select(r => r.Id)), Is.Empty);
            Assert.That(map.Find("cellar").FindExit("east").To, Is.EqualTo("bluff"));
            Assert.That(map.Find("bluff").FindExit("east").To, Is.EqualTo("chasm"));
            Assert.That(map.Find("chasm").FindExit("east").To, Is.EqualTo("chimney"));
            Assert.That(map.Find("chimney").FindExit("north").To, Is.EqualTo(GoalRoomId));
        }

        [Test]
        public void TheSampleHandsOutTheAbilitiesInItsOwnOrder()
        {
            var content = DemoSceneBuilder.LoadContent();

            var order = content.Map.Rooms.SelectMany(r => r.Pickups).Select(p => p.Ability).ToArray();
            var kitOrder = MapSpec.Default.Rooms.SelectMany(r => r.Pickups).Select(p => p.Ability).ToArray();

            Assert.That(order, Is.EqualTo(AbilityOrder));
            Assert.That(order, Is.Not.EqualTo(kitOrder));
            Assert.That(content.Abilities.Abilities.Select(a => a.Id), Is.EqualTo(AbilityOrder));
            Assert.That(content.Abilities.Find(AbilityCatalog.DashId).VisualId, Is.EqualTo("ability.surge"));
        }

        [Test]
        public void TheSampleEnemiesAndTheirTreesAreTheirOwn()
        {
            var content = DemoSceneBuilder.LoadContent();

            Assert.That(content.Enemies.Kinds.Select(k => k.Id), Is.EqualTo(new[] { "crawler", "hound", "turret" }));
            Assert.That(content.Enemies.Contains(EnemyCatalog.WalkerId), Is.False);
            Assert.That(content.Enemies.Find("hound").BehaviorId, Is.EqualTo("pounce"));
            Assert.That(content.Enemies.Find("hound").ContactDamage, Is.EqualTo(2));
            Assert.That(content.Enemies.Find("turret").ShotRange, Is.EqualTo(16f));
            Assert.That(content.Behaviors.Select(t => t.Id), Is.EqualTo(new[] { "crawler", "pounce", "turret" }));
        }

        [Test]
        public void TheSampleInputActionsDriveTheKitControls()
        {
            using (var controls = Controls.Load(DemoSceneBuilder.LoadFiles()[ResourcePaths.InputActionsFile].text))
            {
                Assert.That(controls.Actions.name, Is.EqualTo("PlatformerDemoInput"));
                Assert.That(controls.Jump.bindings.Select(b => b.path), Has.Member("<Keyboard>/w"), "the sample adds W and the up arrow to jump");
                Assert.That(controls.Jump.bindings.Select(b => b.path), Has.Member("<Keyboard>/upArrow"));
                Assert.That(controls.Dash.bindings.Select(b => b.path), Has.Member("<Keyboard>/k"));
                Assert.That(controls.Restart.bindings.Select(b => b.path), Has.Member("<Keyboard>/r"));
                Assert.That(controls.Pause.bindings.Select(b => b.path), Has.Member("<Keyboard>/escape"));
                Assert.That(controls.Pause.bindings.Select(b => b.path), Has.Member("<Gamepad>/start"));
            }
        }

        [Test]
        public void TheSampleFeedbackReadsWithoutProblemsAndIsNotTheKits()
        {
            var asset = DemoSceneBuilder.LoadFiles()[ResourcePaths.FeedbackFile];

            var spec = GameKit.Core.FeedbackJson.Parse(asset.text, asset.name);

            Assert.That(spec.Feedbacks.Select(f => f.Key), Is.EquivalentTo(FeedbackKeys.All));
            foreach (var entry in spec.Feedbacks.Where(e => e.HasHitStop))
            {
                Assert.That(GameKit.Core.HitStopSpec.Default.Find(entry.HitStop), Is.Not.Null, entry.Key);
            }

            Assert.That(spec.Feedbacks.Any(e => e.HasScreenEffect), Is.False, "the bootstrap has no screen effects to play");
            Assert.That(spec.Find(FeedbackKeys.EnemyKilled).HitStop, Is.EqualTo(GameKit.Core.HitStopSpec.HeavyId));
            Assert.That(asset, Is.Not.SameAs(Resources.Load<TextAsset>(ResourcePaths.FeedbackPath)));
            Assert.That(Bootstrap.LoadFeedback(DemoSceneBuilder.LoadFiles()).Find(FeedbackKeys.EnemyKilled).HitStop, Is.EqualTo(GameKit.Core.HitStopSpec.HeavyId));
        }

        [Test]
        public void TheSampleSoundsReadWithoutProblemsAndAreNotTheKits()
        {
            var files = DemoSceneBuilder.LoadFiles();
            var asset = files[ResourcePaths.SoundsFile];

            var spec = GameKit.Core.SoundJson.Parse(asset.text, asset.name);

            Assert.That(spec.Sounds.Select(s => s.Key), Is.EquivalentTo(SoundKeys.All));
            Assert.That(asset, Is.Not.SameAs(Resources.Load<TextAsset>(ResourcePaths.SoundsPath)));
            Assert.That(spec.Find(SoundKeys.EnemyShot).MaxVoices, Is.EqualTo(4), "the turrets fire more often, so more of their shots may overlap");
            Assert.That(Bootstrap.LoadSounds(files).Find(SoundKeys.EnemyShot).MaxVoices, Is.EqualTo(4));

            var feedback = GameKit.Core.FeedbackJson.Parse(files[ResourcePaths.FeedbackFile].text, files[ResourcePaths.FeedbackFile].name);
            foreach (var entry in feedback.Feedbacks)
            {
                Assert.That(entry.Sound, Is.EqualTo(SoundKeys.ByFeedback[entry.Key]), entry.Key);
                Assert.That(spec.Find(entry.Sound), Is.Not.Null, entry.Key);
            }
        }

        [Test]
        public void TheSampleShowsTheGhost()
        {
            Assert.That(DemoSceneBuilder.LoadContent().Spec.Ghost, Is.True);
        }
    }
}
