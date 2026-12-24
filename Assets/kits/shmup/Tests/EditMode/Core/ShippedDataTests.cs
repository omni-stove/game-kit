using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace Shmup.Core.Tests
{
    // キットの Resources/Shmup の JSON を全部読み、ファイルをまたいで食い違いが無く、コードの既定値と同じ中身かを確かめる。既定値はコードにだけ置き、
    // JSON はその写しとしてゲームが書き換える元にするので、両者がずれると「JSON を消したら動きが変わる」ことになるため。
    public sealed class ShippedDataTests
    {
        // 既定のステージは道中が十数秒、ボスの段の時間を足しても 2 分に収まるので、その倍を上限にして終わらないことを見つける。
        private const int _maxSteps = 60 * 240;

        [Test]
        public void TheShippedFilesReadWithoutProblems()
        {
            var problems = new List<string>();

            var content = Read(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content, Is.Not.SameAs(Content.Default), "the files were read, not replaced by the defaults");
        }

        [Test]
        public void TheShippedTuningMatchesTheDefaults()
        {
            var spec = SpecJson.Parse(File.ReadAllText(PathOf("tuning.json")), "tuning.json");
            var expected = Spec.Default;

            Assert.That(spec.StepsPerSecond, Is.EqualTo(expected.StepsPerSecond));
            Assert.That(spec.MaxStepsPerFrame, Is.EqualTo(expected.MaxStepsPerFrame));
            Assert.That(spec.FieldWidth, Is.EqualTo(expected.FieldWidth));
            Assert.That(spec.FieldHeight, Is.EqualTo(expected.FieldHeight));
            Assert.That(spec.FieldMargin, Is.EqualTo(expected.FieldMargin));
            Assert.That(spec.EnemyBulletCapacity, Is.EqualTo(expected.EnemyBulletCapacity));
            Assert.That(spec.ShotCapacity, Is.EqualTo(expected.ShotCapacity));
            Assert.That(spec.PlayerStart, Is.EqualTo(expected.PlayerStart));
            Assert.That(spec.PlayerEdge, Is.EqualTo(expected.PlayerEdge));
            Assert.That(spec.MoveSpeed, Is.EqualTo(expected.MoveSpeed));
            Assert.That(spec.FocusSpeed, Is.EqualTo(expected.FocusSpeed));
            Assert.That(spec.StickDeadZone, Is.EqualTo(expected.StickDeadZone));
            Assert.That(spec.HitRadius, Is.EqualTo(expected.HitRadius));
            Assert.That(spec.GrazeRadius, Is.EqualTo(expected.GrazeRadius));
            Assert.That(spec.Lives, Is.EqualTo(expected.Lives));
            Assert.That(spec.Bombs, Is.EqualTo(expected.Bombs));
            Assert.That(spec.BombSeconds, Is.EqualTo(expected.BombSeconds));
            Assert.That(spec.HitInvincibleSeconds, Is.EqualTo(expected.HitInvincibleSeconds));
            Assert.That(spec.BlinkSeconds, Is.EqualTo(expected.BlinkSeconds));
            Assert.That(spec.GrazeScore, Is.EqualTo(expected.GrazeScore));
            Assert.That(spec.PhaseClearsBullets, Is.EqualTo(expected.PhaseClearsBullets));
            AssertSameShot(spec.Shot, expected.Shot, "shot");
            AssertSameShot(spec.FocusShot, expected.FocusShot, "focusShot");
            Assert.That(spec.PlayerVisualId, Is.EqualTo(expected.PlayerVisualId));
            Assert.That(spec.HitboxVisualId, Is.EqualTo(expected.HitboxVisualId));
            Assert.That(spec.BombVisualId, Is.EqualTo(expected.BombVisualId));
            AssertSameFlipbook(spec.PlayerFlipbook, expected.PlayerFlipbook, "playerFlipbook");
            AssertSameFlipbook(spec.EnemyFlipbook, expected.EnemyFlipbook, "enemyFlipbook");
            Assert.That(spec.EnemyHitSeconds, Is.EqualTo(expected.EnemyHitSeconds));
            Assert.That(spec.EnemyDownSeconds, Is.EqualTo(expected.EnemyDownSeconds));
            Assert.That(spec.MaxReplays, Is.EqualTo(expected.MaxReplays));
        }

        [Test]
        public void TheShippedPatternsMatchTheDefaults()
        {
            var catalog = PatternJson.Parse(File.ReadAllText(PathOf("patterns.json")), "patterns.json");
            var expected = PatternCatalog.Default;

            Assert.That(catalog.Patterns, Has.Count.EqualTo(expected.Patterns.Count));
            for (var i = 0; i < expected.Patterns.Count; i++)
            {
                var pattern = catalog.Patterns[i];
                var want = expected.Patterns[i];
                Assert.That(pattern.Id, Is.EqualTo(want.Id));
                Assert.That(pattern.Kind, Is.EqualTo(want.Kind), want.Id);
                Assert.That(pattern.Count, Is.EqualTo(want.Count), want.Id);
                Assert.That(pattern.Angle, Is.EqualTo(want.Angle), want.Id);
                Assert.That(pattern.Spread, Is.EqualTo(want.Spread), want.Id);
                Assert.That(pattern.Spin, Is.EqualTo(want.Spin), want.Id);
                Assert.That(pattern.Speed, Is.EqualTo(want.Speed), want.Id);
                Assert.That(pattern.Acceleration, Is.EqualTo(want.Acceleration), want.Id);
                Assert.That(pattern.AngularVelocity, Is.EqualTo(want.AngularVelocity), want.Id);
                Assert.That(pattern.Radius, Is.EqualTo(want.Radius), want.Id);
                Assert.That(pattern.Interval, Is.EqualTo(want.Interval), want.Id);
                Assert.That(pattern.Repeat, Is.EqualTo(want.Repeat), want.Id);
                Assert.That(pattern.VisualId, Is.EqualTo(want.VisualId), want.Id);
                Assert.That(pattern.Steps, Has.Count.EqualTo(want.Steps.Count), want.Id);
                for (var j = 0; j < want.Steps.Count; j++)
                {
                    Assert.That(pattern.Steps[j].PatternId, Is.EqualTo(want.Steps[j].PatternId), want.Id);
                    Assert.That(pattern.Steps[j].Delay, Is.EqualTo(want.Steps[j].Delay), want.Id);
                }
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
                Assert.That(kind.NameKey, Is.EqualTo(want.NameKey), want.Id);
                Assert.That(kind.VisualId, Is.EqualTo(want.VisualId), want.Id);
                Assert.That(kind.Radius, Is.EqualTo(want.Radius), want.Id);
                Assert.That(kind.Speed, Is.EqualTo(want.Speed), want.Id);
                Assert.That(kind.Score, Is.EqualTo(want.Score), want.Id);
                Assert.That(kind.Phases, Has.Count.EqualTo(want.Phases.Count), want.Id);
                for (var j = 0; j < want.Phases.Count; j++)
                {
                    Assert.That(kind.Phases[j].Health, Is.EqualTo(want.Phases[j].Health), want.Id);
                    Assert.That(kind.Phases[j].PatternId, Is.EqualTo(want.Phases[j].PatternId), want.Id);
                    Assert.That(kind.Phases[j].Seconds, Is.EqualTo(want.Phases[j].Seconds), want.Id);
                    Assert.That(kind.Phases[j].Rest, Is.EqualTo(want.Phases[j].Rest), want.Id);
                }
            }
        }

        [Test]
        public void TheShippedStageMatchesTheDefault()
        {
            var stage = StageJson.Parse(File.ReadAllText(PathOf("stage.json")), "stage.json");
            var expected = StageSpec.Default;

            Assert.That(stage.Spawns, Has.Count.EqualTo(expected.Spawns.Count));
            for (var i = 0; i < expected.Spawns.Count; i++)
            {
                AssertSameSpawn(stage.Spawns[i], expected.Spawns[i], "spawns[" + i + "]");
            }

            AssertSameSpawn(stage.Boss, expected.Boss, "boss");
        }

        [Test]
        public void TheShippedInputHasAnActionForEveryInput()
        {
            var root = new JsonParser(File.ReadAllText(PathOf("input.json"))).ParseDocument();
            var maps = Member(root, "maps");
            Assert.That(maps, Is.Not.Null);
            var map = maps.Elements.Find(m => Text(m, "name") == InputActions.MapName);
            Assert.That(map, Is.Not.Null, "the input has a '" + InputActions.MapName + "' map");

            var actions = Member(map, "actions").Elements.ConvertAll(a => Text(a, "name"));
            Assert.That(actions, Is.EquivalentTo(InputActions.All));

            var bindings = Member(map, "bindings").Elements;
            foreach (var action in InputActions.All)
            {
                Assert.That(bindings.Exists(b => Text(b, "action") == action), Is.True, action + " has a binding");
            }
        }

        [Test]
        public void DoingNothingLosesTheShippedStage()
        {
            var game = new Game(Read(new List<string>()));

            while (!game.IsOver && game.Steps < _maxSteps)
            {
                game.Step(InputFrame.None);
            }

            Assert.That(game.Outcome, Is.EqualTo(Outcome.Lost));
        }

        [Test]
        public void AnInvinciblePlayerShootingEveryEnemyWinsTheShippedStage()
        {
            var game = new Game(Read(new List<string>()));
            var lines = new List<string>();
            game.Logged += lines.Add;
            game.Player.AlwaysInvincible = true;

            while (!game.IsOver && game.Steps < _maxSteps)
            {
                game.Step(Chase(game));
            }

            Assert.That(game.Outcome, Is.EqualTo(Outcome.Won), string.Join("\n", lines));
            Assert.That(game.Player.Lives, Is.EqualTo(game.Spec.Lives));
            Assert.That(game.Score, Is.GreaterThanOrEqualTo(EnemyCatalog.Default.Find(EnemyCatalog.CoreId).Score));
            Assert.That(lines, Has.Some.StartsWith("[Shmup] 'core' phase 2/3 "));
            Assert.That(lines, Has.Some.StartsWith("[Shmup] 'core' phase 3/3 "));
        }

        // 低速移動の絞ったショットにするのは、広がるショットだとボスの段の時間内に削り切れるかが寄り方の誤差で変わるため。
        private static InputFrame Chase(Game game)
        {
            var x = 0f;
            if (game.Enemies.Count > 0)
            {
                var dx = game.Enemies[0].Position.X - game.Player.Position.X;
                x = MathF.Abs(dx) < 2f ? 0f : MathF.Sign(dx);
            }

            return new InputFrame(new Vector2(x, 0f), true, true, false);
        }

        internal static Content Read(List<string> problems)
        {
            return ContentJson.Read(Source("tuning.json"), Source("patterns.json"), Source("enemies.json"), Source("stage.json"), problems);
        }

        private static ContentSource Source(string file)
        {
            return new ContentSource(File.ReadAllText(PathOf(file)), file);
        }

        private static JsonNode Member(JsonNode node, string name)
        {
            return node.Members.Find(m => m.Key == name).Value;
        }

        private static string Text(JsonNode node, string name)
        {
            var member = Member(node, name);
            return member == null || member.Kind != JsonNodeKind.String ? null : member.Text;
        }

        private static void AssertSameShot(ShotSpec actual, ShotSpec expected, string owner)
        {
            Assert.That(actual.Count, Is.EqualTo(expected.Count), owner);
            Assert.That(actual.Spread, Is.EqualTo(expected.Spread), owner);
            Assert.That(actual.Gap, Is.EqualTo(expected.Gap), owner);
            Assert.That(actual.Speed, Is.EqualTo(expected.Speed), owner);
            Assert.That(actual.Damage, Is.EqualTo(expected.Damage), owner);
            Assert.That(actual.Interval, Is.EqualTo(expected.Interval), owner);
            Assert.That(actual.Radius, Is.EqualTo(expected.Radius), owner);
            Assert.That(actual.VisualId, Is.EqualTo(expected.VisualId), owner);
        }

        private static void AssertSameFlipbook(FlipbookStateMap actual, FlipbookStateMap expected, string owner)
        {
            Assert.That(actual.FallbackClipId, Is.EqualTo(expected.FallbackClipId), owner);
            Assert.That(actual.States, Has.Count.EqualTo(expected.States.Count), owner);
            for (var i = 0; i < expected.States.Count; i++)
            {
                Assert.That(actual.States[i].StateKey, Is.EqualTo(expected.States[i].StateKey), owner);
                Assert.That(actual.States[i].ClipId, Is.EqualTo(expected.States[i].ClipId), owner);
            }
        }

        private static void AssertSameSpawn(SpawnSpec actual, SpawnSpec expected, string where)
        {
            Assert.That(actual.At, Is.EqualTo(expected.At), where);
            Assert.That(actual.EnemyId, Is.EqualTo(expected.EnemyId), where);
            Assert.That(actual.Path, Is.EqualTo(expected.Path), where);
        }

        // Unity はプロジェクトのルートで、dotnet は bin の下で走らせるので、両方から上へ探す。
        private static string PathOf(string file)
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "shmup", "Resources", "Shmup", file);
                    if (File.Exists(path))
                    {
                        return path;
                    }
                }
            }

            Assert.Ignore("Assets/kits/shmup exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
