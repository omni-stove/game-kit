using System.Collections.Generic;
using System.IO;
using GameKit.Core;
using NUnit.Framework;

namespace TopDown.Core.Tests
{
    // キットの Resources/TopDown の JSON が読めて、コードの既定値と同じ中身かを確かめる。既定値はコードにだけ置き、JSON はその写しとして
    // ゲームが書き換える元にするので、両者がずれると「JSON を消したら動きが変わる」ことになるため。
    public sealed class ShippedDataTests
    {
        [Test]
        public void TheShippedFilesReadWithoutProblems()
        {
            var problems = new List<string>();

            var content = Read(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content, Is.Not.SameAs(Content.Default), "the files were read, not replaced by the defaults");
            Assert.DoesNotThrow(() => new Game(content).Start());
        }

        [Test]
        public void TheShippedTuningMatchesTheDefaults()
        {
            var spec = SpecJson.Parse(File.ReadAllText(PathOf("tuning.json")), "tuning.json");
            var expected = Spec.Default;

            Assert.That(spec.PlayerRadius, Is.EqualTo(expected.PlayerRadius));
            Assert.That(spec.PlayerHeight, Is.EqualTo(expected.PlayerHeight));
            Assert.That(spec.MoveSpeed, Is.EqualTo(expected.MoveSpeed));
            Assert.That(spec.AttackMoveFactor, Is.EqualTo(expected.AttackMoveFactor));
            Assert.That(spec.Gravity, Is.EqualTo(expected.Gravity));
            Assert.That(spec.PlayerMaxHealth, Is.EqualTo(expected.PlayerMaxHealth));
            Assert.That(spec.Mover.SlopeLimitDegrees, Is.EqualTo(expected.Mover.SlopeLimitDegrees));
            Assert.That(spec.Mover.StepOffset, Is.EqualTo(expected.Mover.StepOffset));
            Assert.That(spec.Mover.SkinWidth, Is.EqualTo(expected.Mover.SkinWidth));
            Assert.That(spec.DodgeDistance, Is.EqualTo(expected.DodgeDistance));
            Assert.That(spec.DodgeSeconds, Is.EqualTo(expected.DodgeSeconds));
            Assert.That(spec.DodgeCharges, Is.EqualTo(expected.DodgeCharges));
            Assert.That(spec.DodgeRechargeSeconds, Is.EqualTo(expected.DodgeRechargeSeconds));
            Assert.That(spec.DodgeCooldownSeconds, Is.EqualTo(expected.DodgeCooldownSeconds));
            Assert.That(spec.DodgeInvulnerable, Is.EqualTo(expected.DodgeInvulnerable));
            AssertSameAttack(spec.Attack, expected.Attack, "player");
            Assert.That(spec.TimeLimitSeconds, Is.EqualTo(expected.TimeLimitSeconds));
            Assert.That(spec.CameraOffset, Is.EqualTo(expected.CameraOffset));
            Assert.That(spec.HealthBar, Is.Not.SameAs(expected.HealthBar), "tuning.json writes the health bar out");
            Assert.That(spec.HealthBar.Width, Is.EqualTo(expected.HealthBar.Width));
            Assert.That(spec.HealthBar.Height, Is.EqualTo(expected.HealthBar.Height));
            Assert.That(spec.HealthBar.Depth, Is.EqualTo(expected.HealthBar.Depth));
            Assert.That(spec.HealthBar.Gap, Is.EqualTo(expected.HealthBar.Gap));
            Assert.That(spec.HealthBar.Facing, Is.EqualTo(expected.HealthBar.Facing));
            Assert.That(spec.HurtPoseSeconds, Is.EqualTo(expected.HurtPoseSeconds));
            Assert.That(spec.FlipbookStates, Is.Not.SameAs(expected.FlipbookStates), "tuning.json writes the flipbook states out");
            Assert.That(spec.FlipbookStates.FallbackClipId, Is.EqualTo(expected.FlipbookStates.FallbackClipId));
            Assert.That(spec.FlipbookStates.States, Has.Count.EqualTo(expected.FlipbookStates.States.Count));
            for (var i = 0; i < expected.FlipbookStates.States.Count; i++)
            {
                Assert.That(spec.FlipbookStates.States[i].StateKey, Is.EqualTo(expected.FlipbookStates.States[i].StateKey));
                Assert.That(spec.FlipbookStates.States[i].ClipId, Is.EqualTo(expected.FlipbookStates.States[i].ClipId));
            }

            Assert.That(spec.ScorePerRoom, Is.EqualTo(expected.ScorePerRoom));
            Assert.That(spec.StepsPerSecond, Is.EqualTo(expected.StepsPerSecond));
            Assert.That(spec.MaxStepsPerFrame, Is.EqualTo(expected.MaxStepsPerFrame));
        }

        [Test]
        public void TheShippedStaminaMatchesTheDefaults()
        {
            var stamina = StaminaJson.Parse(File.ReadAllText(PathOf("stamina.json")), "stamina.json", Uses.DefaultCosts);
            var expected = Uses.DefaultStamina;

            Assert.That(stamina.Max, Is.EqualTo(expected.Max));
            Assert.That(stamina.RegenPerSecond, Is.EqualTo(expected.RegenPerSecond));
            Assert.That(stamina.RegenDelaySeconds, Is.EqualTo(expected.RegenDelaySeconds));
            Assert.That(stamina.RecoverAmount, Is.EqualTo(expected.RecoverAmount));
            foreach (var use in Uses.All)
            {
                Assert.That(stamina.CostOf(use), Is.EqualTo(expected.CostOf(use)), use);
            }
        }

        [Test]
        public void TheShippedEnemiesMatchTheDefaults()
        {
            var catalog = EnemyJson.Parse(File.ReadAllText(PathOf("enemies.json")), "enemies.json");
            var expected = EnemyCatalog.Default;

            Assert.That(catalog.Kinds, Has.Count.EqualTo(expected.Kinds.Count));
            for (var i = 0; i < expected.Kinds.Count; i++)
            {
                var kind = catalog.Kinds[i];
                var want = expected.Kinds[i];
                Assert.That(kind.Id, Is.EqualTo(want.Id));
                Assert.That(kind.BehaviorId, Is.EqualTo(want.BehaviorId), want.Id);
                Assert.That(kind.NameKey, Is.EqualTo(want.NameKey), want.Id);
                Assert.That(kind.VisualId, Is.EqualTo(want.VisualId), want.Id);
                Assert.That(kind.MaxHealth, Is.EqualTo(want.MaxHealth), want.Id);
                Assert.That(kind.Radius, Is.EqualTo(want.Radius), want.Id);
                Assert.That(kind.Height, Is.EqualTo(want.Height), want.Id);
                Assert.That(kind.MoveSpeed, Is.EqualTo(want.MoveSpeed), want.Id);
                AssertSameAttack(kind.Attack, want.Attack, want.Id);
            }
        }

        [Test]
        public void TheShippedBehaviorsMatchTheDefaults()
        {
            var trees = BehaviorTreeJson.Parse(File.ReadAllText(PathOf("behaviors.json")), "behaviors.json");
            var expected = Brain.DefaultTrees;

            Assert.That(trees, Has.Count.EqualTo(expected.Count));
            for (var i = 0; i < expected.Count; i++)
            {
                Assert.That(trees[i].Id, Is.EqualTo(expected[i].Id));
                Assert.That(trees[i].TicksPerSecond, Is.EqualTo(expected[i].TicksPerSecond));
                AssertSameNode(trees[i].Root, expected[i].Root, expected[i].Id);
            }
        }

        [Test]
        public void TheShippedRoomsMatchTheDefaults()
        {
            var layout = LayoutJson.Parse(File.ReadAllText(PathOf("rooms.json")), "rooms.json");
            var expected = LayoutSpec.Default;

            Assert.That(layout.PlayerSpawn, Is.EqualTo(expected.PlayerSpawn));
            Assert.That(layout.DoorWidth, Is.EqualTo(expected.DoorWidth));
            Assert.That(layout.WallHeight, Is.EqualTo(expected.WallHeight));
            Assert.That(layout.WallThickness, Is.EqualTo(expected.WallThickness));
            Assert.That(layout.FloorThickness, Is.EqualTo(expected.FloorThickness));
            Assert.That(layout.Rooms, Has.Count.EqualTo(expected.Rooms.Count));
            for (var i = 0; i < expected.Rooms.Count; i++)
            {
                var room = layout.Rooms[i];
                var want = expected.Rooms[i];
                Assert.That(room.Id, Is.EqualTo(want.Id));
                Assert.That(room.Width, Is.EqualTo(want.Width), want.Id);
                Assert.That(room.Length, Is.EqualTo(want.Length), want.Id);
                Assert.That(room.Enemies, Has.Count.EqualTo(want.Enemies.Count), want.Id);
                for (var j = 0; j < want.Enemies.Count; j++)
                {
                    Assert.That(room.Enemies[j].Kind, Is.EqualTo(want.Enemies[j].Kind), want.Id);
                    Assert.That(room.Enemies[j].Position, Is.EqualTo(want.Enemies[j].Position), want.Id);
                }
            }
        }

        private static Content Read(List<string> problems)
        {
            return ContentJson.Read(
                Source("tuning.json"), Source("stamina.json"), Source("enemies.json"), Source("behaviors.json"), Source("rooms.json"), problems);
        }

        private static ContentSource Source(string file)
        {
            return new ContentSource(File.ReadAllText(PathOf(file)), file);
        }

        private static void AssertSameAttack(AttackSpec actual, AttackSpec expected, string owner)
        {
            Assert.That(actual.Range, Is.EqualTo(expected.Range), owner);
            Assert.That(actual.ArcDegrees, Is.EqualTo(expected.ArcDegrees), owner);
            Assert.That(actual.Damage, Is.EqualTo(expected.Damage), owner);
            Assert.That(actual.WindupSeconds, Is.EqualTo(expected.WindupSeconds), owner);
            Assert.That(actual.CooldownSeconds, Is.EqualTo(expected.CooldownSeconds), owner);
            if (expected.StatusEffect == null)
            {
                Assert.That(actual.StatusEffect, Is.Null, owner);
                return;
            }

            Assert.That(actual.StatusEffect, Is.Not.Null, owner);
            Assert.That(actual.StatusEffect.KindId, Is.EqualTo(expected.StatusEffect.KindId), owner);
            Assert.That(actual.StatusEffect.DurationSeconds, Is.EqualTo(expected.StatusEffect.DurationSeconds), owner);
            Assert.That(actual.StatusEffect.TickSeconds, Is.EqualTo(expected.StatusEffect.TickSeconds), owner);
            Assert.That(actual.StatusEffect.DamagePerTick, Is.EqualTo(expected.StatusEffect.DamagePerTick), owner);
            Assert.That(actual.StatusEffect.VisualId, Is.EqualTo(expected.StatusEffect.VisualId), owner);
        }

        private static void AssertSameNode(BehaviorNodeSpec actual, BehaviorNodeSpec expected, string where)
        {
            Assert.That(actual.Kind, Is.EqualTo(expected.Kind), where);
            Assert.That(actual.Key, Is.EqualTo(expected.Key), where);
            Assert.That(actual.Seconds, Is.EqualTo(expected.Seconds), where);
            Assert.That(actual.Args.Count, Is.EqualTo(expected.Args.Count), where + " " + expected.Key);
            foreach (var key in expected.Args.Keys)
            {
                Assert.That(actual.Args.GetFloat(key, float.NaN), Is.EqualTo(expected.Args.GetFloat(key, float.NaN)), where + " " + expected.Key + "." + key);
            }

            Assert.That(actual.Children, Has.Count.EqualTo(expected.Children.Count), where);
            for (var i = 0; i < expected.Children.Count; i++)
            {
                AssertSameNode(actual.Children[i], expected.Children[i], where + "/" + i);
            }
        }

        // Unity はプロジェクトのルートで、dotnet は bin の下で走らせるので、両方から上へ探す。
        private static string PathOf(string file)
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "topdown", "Resources", "TopDown", file);
                    if (File.Exists(path))
                    {
                        return path;
                    }
                }
            }

            Assert.Ignore("Assets/kits/topdown exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
