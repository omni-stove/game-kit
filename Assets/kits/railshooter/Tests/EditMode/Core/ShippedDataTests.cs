using System.Collections.Generic;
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

            var content = ContentJson.Read(Source("tuning.json"), Source("paths.json"), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Paths, Is.Not.SameAs(PathCatalog.Default), "the files were read, not replaced by the defaults");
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
            Assert.That(spec.BoostScale, Is.EqualTo(expected.BoostScale));
            Assert.That(spec.BrakeScale, Is.EqualTo(expected.BrakeScale));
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
        public void FlyingTheShippedPathWithoutInputWinsAtItsDuration()
        {
            var content = ContentJson.Read(Source("tuning.json"), Source("paths.json"), new List<string>());
            var game = content.NewGame(PathCatalog.OpeningId);
            const float step = 1f / 60f;
            var steps = 0;

            while (!game.IsOver && steps < 60 * 600)
            {
                game.Step(InputFrame.None, step);
                steps++;
            }

            Assert.That(game.Outcome, Is.EqualTo(Outcome.Won));
            Assert.That(game.Runner.Seconds, Is.EqualTo(game.Runner.Path.Duration).Within(1e-2f));
            Assert.That(steps * step, Is.EqualTo(game.Runner.Path.Duration).Within(2f * step));
        }

        private static Source Source(string file)
        {
            return new Source(TestFiles.Read(file), file);
        }
    }
}
