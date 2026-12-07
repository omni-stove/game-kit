using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    // キットの Resources/RailShooter の JSON を全部読み、コードの既定値と同じ中身かを確かめる。既定値はコードにだけ置き、
    // JSON はその写しとしてゲームが書き換える元にするので、両者がずれると「JSON を消したら動きが変わる」ことになるため。
    public sealed class ShippedDataTests
    {
        [Test]
        public void TheShippedFilesReadWithoutProblems()
        {
            var problems = new List<string>();

            var content = ReadShipped(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Paths, Is.Not.SameAs(PathCatalog.Default), "the files were read, not replaced by the defaults");
            Assert.That(content.Enemies, Is.Not.SameAs(EnemyCatalog.Default), "the files were read, not replaced by the defaults");
            Assert.That(content.Stages, Is.Not.SameAs(StageCatalog.Default), "the files were read, not replaced by the defaults");
        }

        [Test]
        public void TheShippedEnemiesMatchTheDefaults()
        {
            var catalog = EnemyJson.Parse(TestFiles.Read("enemies.json"), "enemies.json");
            var expected = EnemyCatalog.Default;

            Assert.That(catalog.Enemies, Has.Count.EqualTo(expected.Enemies.Count));
            for (var i = 0; i < expected.Enemies.Count; i++)
            {
                var kind = catalog.Enemies[i];
                var want = expected.Enemies[i];
                Assert.That(kind.Id, Is.EqualTo(want.Id));
                Assert.That(kind.NameKey, Is.EqualTo(want.NameKey), want.Id);
                Assert.That(kind.VisualId, Is.EqualTo(want.VisualId), want.Id);
                Assert.That(kind.Motion, Is.EqualTo(want.Motion), want.Id);
                Assert.That(kind.Speed, Is.EqualTo(want.Speed), want.Id);
                Assert.That(kind.Health, Is.EqualTo(want.Health), want.Id);
                Assert.That(kind.Radius, Is.EqualTo(want.Radius), want.Id);
                Assert.That(kind.Score, Is.EqualTo(want.Score), want.Id);
                Assert.That(kind.Seconds, Is.EqualTo(want.Seconds), want.Id);
                AssertSameGun(kind.Gun, want.Gun, want.Id);
            }

            Assert.That(catalog.Bosses, Has.Count.EqualTo(expected.Bosses.Count));
            for (var i = 0; i < expected.Bosses.Count; i++)
            {
                var boss = catalog.Bosses[i];
                var want = expected.Bosses[i];
                Assert.That(boss.Id, Is.EqualTo(want.Id));
                Assert.That(boss.NameKey, Is.EqualTo(want.NameKey), want.Id);
                Assert.That(boss.VisualId, Is.EqualTo(want.VisualId), want.Id);
                Assert.That(boss.Distance, Is.EqualTo(want.Distance), want.Id);
                Assert.That(boss.OrbitSpeed, Is.EqualTo(want.OrbitSpeed), want.Id);
                Assert.That(boss.Parts, Has.Count.EqualTo(want.Parts.Count), want.Id);
                for (var p = 0; p < want.Parts.Count; p++)
                {
                    var part = boss.Parts[p];
                    var wantPart = want.Parts[p];
                    var where = want.Id + "." + wantPart.Id;
                    Assert.That(part.Id, Is.EqualTo(wantPart.Id), where);
                    Assert.That(part.VisualId, Is.EqualTo(wantPart.VisualId), where);
                    Assert.That(part.Offset, Is.EqualTo(wantPart.Offset), where);
                    Assert.That(part.Radius, Is.EqualTo(wantPart.Radius), where);
                    Assert.That(part.Health, Is.EqualTo(wantPart.Health), where);
                    Assert.That(part.Score, Is.EqualTo(wantPart.Score), where);
                    AssertSameGun(part.Gun, wantPart.Gun, where);
                }
            }
        }

        [Test]
        public void TheShippedStagesMatchTheDefaults()
        {
            var catalog = StageJson.Parse(TestFiles.Read("stages.json"), "stages.json");
            var expected = StageCatalog.Default;

            Assert.That(catalog.Stages, Has.Count.EqualTo(expected.Stages.Count));
            for (var i = 0; i < expected.Stages.Count; i++)
            {
                var stage = catalog.Stages[i];
                var want = expected.Stages[i];
                Assert.That(stage.Id, Is.EqualTo(want.Id));
                Assert.That(stage.PathId, Is.EqualTo(want.PathId), want.Id);
                Assert.That(stage.BossId, Is.EqualTo(want.BossId), want.Id);
                Assert.That(stage.Spawns, Has.Count.EqualTo(want.Spawns.Count), want.Id);
                for (var s = 0; s < want.Spawns.Count; s++)
                {
                    Assert.That(stage.Spawns[s].At, Is.EqualTo(want.Spawns[s].At), want.Id + " spawn " + s);
                    Assert.That(stage.Spawns[s].EnemyId, Is.EqualTo(want.Spawns[s].EnemyId), want.Id + " spawn " + s);
                    Assert.That(stage.Spawns[s].Ahead, Is.EqualTo(want.Spawns[s].Ahead), want.Id + " spawn " + s);
                    Assert.That(stage.Spawns[s].Offset, Is.EqualTo(want.Spawns[s].Offset), want.Id + " spawn " + s);
                }

                Assert.That(stage.Rings, Has.Count.EqualTo(want.Rings.Count), want.Id);
                for (var r = 0; r < want.Rings.Count; r++)
                {
                    Assert.That(stage.Rings[r].At, Is.EqualTo(want.Rings[r].At), want.Id + " ring " + r);
                    Assert.That(stage.Rings[r].Offset, Is.EqualTo(want.Rings[r].Offset), want.Id + " ring " + r);
                }
            }
        }

        // 出現の道のりは stages.json から読む。ここの期待値は同梱の stages.json の 1 行目の at と同じにし、JSON を書き換えると落ちるようにする。
        [Test]
        public void TheFirstShippedEnemyAppearsAtTheDistanceInStagesJson()
        {
            const float firstAt = 40f;
            var game = ReadShipped(new List<string>()).NewGame(StageCatalog.OpeningId);
            var spawnedAt = new List<float>();
            game.EnemySpawned += _ => spawnedAt.Add(game.Runner.Distance);
            const float step = 1f / 60f;
            var steps = 0;

            while (spawnedAt.Count == 0 && !game.IsOver && steps < 60 * 60)
            {
                game.Step(InputFrame.None, step);
                steps++;
            }

            Assert.That(spawnedAt, Is.Not.Empty);
            Assert.That(spawnedAt[0], Is.GreaterThanOrEqualTo(firstAt));
            Assert.That(spawnedAt[0] - (game.Runner.Speed * step), Is.LessThan(firstAt), "the enemy appears in the step that reaches its distance");
        }

        [Test]
        public void TheShippedTuningMatchesTheDefaults()
        {
            var spec = TestFiles.ShippedSpec();
            var expected = Spec.Default;

            Assert.That(spec.AreaHalfWidth, Is.EqualTo(expected.AreaHalfWidth));
            Assert.That(spec.AreaHalfHeight, Is.EqualTo(expected.AreaHalfHeight));
            Assert.That(spec.MoveSpeed, Is.EqualTo(expected.MoveSpeed));
            Assert.That(spec.AimDistance, Is.EqualTo(expected.AimDistance));
            Assert.That(spec.AimHalfWidth, Is.EqualTo(expected.AimHalfWidth));
            Assert.That(spec.AimHalfHeight, Is.EqualTo(expected.AimHalfHeight));
            Assert.That(spec.AimSpeed, Is.EqualTo(expected.AimSpeed));
            Assert.That(spec.Health, Is.EqualTo(expected.Health));
            Assert.That(spec.HitRadius, Is.EqualTo(expected.HitRadius));
            Assert.That(spec.ShotSpeed, Is.EqualTo(expected.ShotSpeed));
            Assert.That(spec.ShotInterval, Is.EqualTo(expected.ShotInterval));
            Assert.That(spec.ShotDamage, Is.EqualTo(expected.ShotDamage));
            Assert.That(spec.ShotRadius, Is.EqualTo(expected.ShotRadius));
            Assert.That(spec.ShotRange, Is.EqualTo(expected.ShotRange));
            Assert.That(spec.LockOnLimit, Is.EqualTo(expected.LockOnLimit));
            Assert.That(spec.LockOnDelay, Is.EqualTo(expected.LockOnDelay));
            Assert.That(spec.LockOnRadius, Is.EqualTo(expected.LockOnRadius));
            Assert.That(spec.LockOnRange, Is.EqualTo(expected.LockOnRange));
            Assert.That(spec.HomingSpeed, Is.EqualTo(expected.HomingSpeed));
            Assert.That(spec.HomingDamage, Is.EqualTo(expected.HomingDamage));
            Assert.That(spec.HomingRadius, Is.EqualTo(expected.HomingRadius));
            Assert.That(spec.HomingSeconds, Is.EqualTo(expected.HomingSeconds));
            Assert.That(spec.RollSeconds, Is.EqualTo(expected.RollSeconds));
            Assert.That(spec.RollCooldownSeconds, Is.EqualTo(expected.RollCooldownSeconds));
            Assert.That(spec.GaugeMax, Is.EqualTo(expected.GaugeMax));
            Assert.That(spec.GaugeDrainPerSecond, Is.EqualTo(expected.GaugeDrainPerSecond));
            Assert.That(spec.GaugeRefillPerSecond, Is.EqualTo(expected.GaugeRefillPerSecond));
            Assert.That(spec.GaugeRecover, Is.EqualTo(expected.GaugeRecover));
            Assert.That(spec.BoostScale, Is.EqualTo(expected.BoostScale));
            Assert.That(spec.BrakeScale, Is.EqualTo(expected.BrakeScale));
            Assert.That(spec.RingRadius, Is.EqualTo(expected.RingRadius));
            Assert.That(spec.RingHeal, Is.EqualTo(expected.RingHeal));
            Assert.That(spec.ChainBonus, Is.EqualTo(expected.ChainBonus));
            Assert.That(spec.AccuracyBonus, Is.EqualTo(expected.AccuracyBonus));
        }

        [Test]
        public void TheShippedPathsMatchTheDefaults()
        {
            var catalog = PathJson.Parse(TestFiles.Read("paths.json"), "paths.json");
            var expected = PathCatalog.Default;

            Assert.That(catalog.Paths, Has.Count.EqualTo(expected.Paths.Count));
            for (var i = 0; i < expected.Paths.Count; i++)
            {
                var path = catalog.Paths[i];
                var want = expected.Paths[i];
                Assert.That(path.Id, Is.EqualTo(want.Id));
                Assert.That(path.Points, Is.EqualTo(want.Points), want.Id);
                Assert.That(path.Speeds, Is.EqualTo(want.Speeds), want.Id);
            }
        }

        [Test]
        public void FlyingTheShippedStageWithoutInputMeetsTheBossAtThePathsDuration()
        {
            var shipped = ReadShipped(new List<string>());
            // 撃ち返さずに飛ぶので、道筋の終わりまで落ちない体力にする。
            var content = new Content(new Spec(health: 100000), shipped.Paths, shipped.Enemies, shipped.Stages);
            var game = content.NewGame(StageCatalog.OpeningId);
            const float step = 1f / 60f;
            var steps = 0;

            while (!game.IsBossFight && !game.IsOver && steps < 60 * 600)
            {
                game.Step(InputFrame.None, step);
                steps++;
            }

            Assert.That(game.IsBossFight, Is.True);
            Assert.That(game.Outcome, Is.EqualTo(Outcome.None), "reaching the end of the path no longer wins while the boss stands");
            Assert.That(game.Boss.Kind.Id, Is.EqualTo(EnemyCatalog.WardenId));
            Assert.That(game.Runner.Seconds, Is.EqualTo(game.Runner.Path.Duration).Within(1e-2f));
            Assert.That(steps * step, Is.EqualTo(game.Runner.Path.Duration).Within(2f * step));
        }

        private static Content ReadShipped(ICollection<string> problems)
        {
            return ContentJson.Read(Source("tuning.json"), Source("paths.json"), Source("enemies.json"), Source("stages.json"), problems);
        }

        private static ContentSource Source(string file)
        {
            return new ContentSource(TestFiles.Read(file), file);
        }

        private static void AssertSameGun(Gun gun, Gun want, string where)
        {
            if (want == null)
            {
                Assert.That(gun, Is.Null, where);
                return;
            }

            Assert.That(gun, Is.Not.Null, where);
            Assert.That(gun.Interval, Is.EqualTo(want.Interval), where);
            Assert.That(gun.Speed, Is.EqualTo(want.Speed), where);
            Assert.That(gun.Damage, Is.EqualTo(want.Damage), where);
            Assert.That(gun.Radius, Is.EqualTo(want.Radius), where);
            Assert.That(gun.Seconds, Is.EqualTo(want.Seconds), where);
        }
    }
}
