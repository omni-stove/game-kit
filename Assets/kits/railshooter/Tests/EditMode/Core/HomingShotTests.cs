using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    public sealed class HomingShotTests
    {
        private const float _step = 1f / 60f;

        // 2 進で割り切れる秒数にして、足し合わせの丸めで尽きる歩がずれないようにする。
        private const float _exactStep = 0.0625f;

        private static readonly InputFrame _shot = new InputFrame(Vector2.Zero, Vector2.Zero, true, false, false, false);

        [Test]
        public void TheHomingPatternComesFromTheSpec()
        {
            var spec = new Spec(homingSpeed: 70f, homingDamage: 4, homingRadius: 0.7f, homingSeconds: 5f);

            var pattern = spec.HomingShot;

            Assert.That(pattern.Kind, Is.EqualTo(ShotKind.Homing));
            Assert.That(pattern.TurnsInstantly, Is.True);
            Assert.That(pattern.Speed, Is.EqualTo(70f));
            Assert.That(pattern.Damage, Is.EqualTo(4));
            Assert.That(pattern.Radius, Is.EqualTo(0.7f));
            Assert.That(pattern.Lifetime, Is.EqualTo(5f));
        }

        [Test]
        public void TheNormalPatternComesFromTheSpec()
        {
            var spec = new Spec(shotSpeed: 100f, shotRange: 50f, shotDamage: 3, shotRadius: 0.5f);

            var pattern = spec.NormalShot;

            Assert.That(pattern.Kind, Is.EqualTo(ShotKind.Straight));
            Assert.That(pattern.Speed, Is.EqualTo(100f));
            Assert.That(pattern.Lifetime, Is.EqualTo(0.5f));
            Assert.That(pattern.Damage, Is.EqualTo(3));
            Assert.That(pattern.Radius, Is.EqualTo(0.5f));
            Assert.That(new Spec(shotRadius: 0f).NormalShot.Radius, Is.GreaterThan(0f), "a zero radius is still taken");
        }

        [Test]
        public void AZeroHomingRadiusIsRefused()
        {
            var thrown = Assert.Throws<ArgumentOutOfRangeException>(() => _ = new Spec(homingRadius: 0f));

            Assert.That(thrown.ParamName, Is.EqualTo("homingRadius"));
        }

        [Test]
        public void BothShotsAreCoreProjectiles()
        {
            var spec = new Spec(lockOnDelay: 0f);
            var game = GameTests.NewGame(spec);
            game.AddTarget(new Vector3(0f, 0f, 60f), 0.5f, 10);
            var fired = new List<Shot>();
            game.ShotFired += fired.Add;

            game.Step(_shot, _step);
            game.Step(InputFrame.None, _step);

            Assert.That(fired.ConvertAll(s => s.Kind), Is.EqualTo(new[] { ShotKind.Straight, ShotKind.Homing }));
            Assert.That(fired[0].Projectile.Spec, Is.SameAs(spec.NormalShot));
            Assert.That(fired[0].Radius, Is.EqualTo(spec.ShotRadius));
            Assert.That(fired[0].Damage, Is.EqualTo(spec.ShotDamage));
            var projectile = fired[1].Projectile;
            Assert.That(projectile, Is.Not.Null);
            Assert.That(projectile.Spec, Is.SameAs(spec.HomingShot));
            Assert.That(fired[1].Position, Is.EqualTo(projectile.Position));
            Assert.That(fired[1].Velocity, Is.EqualTo(projectile.Velocity));
            Assert.That(fired[1].Radius, Is.EqualTo(spec.HomingRadius));
            Assert.That(fired[1].Damage, Is.EqualTo(spec.HomingDamage));
        }

        [Test]
        public void TheHomingShotTurnsStraightToTheTargetEachStep()
        {
            var game = GameTests.NewGame(new Spec(lockOnDelay: 0f));
            var target = game.AddTarget(new Vector3(0f, 0f, 60f), 0.5f, 10);
            var shot = FireHomingAt(game);

            // 曲がりに上限が無いので、横へ大きく動いた的にも 1 歩で向き直る。
            target.MoveTo(new Vector3(20f, 10f, 40f));
            var before = shot.Position;
            game.Step(InputFrame.None, _step);

            var expected = Vector3.Normalize(target.Position - before) * Spec.Default.HomingSpeed;
            RailPathTests.AssertNear(shot.Velocity, expected);
            RailPathTests.AssertNear(shot.Position, before + (expected * _step));
        }

        [Test]
        public void AHomingShotWhoseTargetLeftFliesStraightOn()
        {
            var game = GameTests.NewGame(new Spec(lockOnDelay: 0f));
            var target = game.AddTarget(new Vector3(0f, 0f, 60f), 0.5f, 10);
            var shot = FireHomingAt(game);

            Assert.That(game.RemoveTarget(target), Is.True);
            target.MoveTo(new Vector3(20f, 10f, 40f));
            var velocity = shot.Velocity;
            var before = shot.Position;
            for (var i = 0; i < 5; i++)
            {
                game.Step(InputFrame.None, _step);
            }

            Assert.That(shot.Velocity, Is.EqualTo(velocity));
            RailPathTests.AssertNear(shot.Position, before + (velocity * _step * 5f));
            Assert.That(game.Shots, Does.Contain(shot));
        }

        [Test]
        public void AHomingShotRunsOutAfterItsSeconds()
        {
            var game = GameTests.NewGame(new Spec(lockOnDelay: 0f, homingSeconds: 0.25f));
            var target = game.AddTarget(new Vector3(0f, 0f, 60f), 0.5f, 10);
            game.Step(_shot, _exactStep);
            game.Step(InputFrame.None, _exactStep);
            var shot = HomingIn(game);
            game.RemoveTarget(target);

            // 放った歩にも 1 歩進むので、残りは 3 歩。
            game.Step(InputFrame.None, _exactStep);
            game.Step(InputFrame.None, _exactStep);
            Assert.That(game.Shots, Does.Contain(shot));
            Assert.That(shot.SecondsLeft, Is.EqualTo(0.0625f));

            game.Step(InputFrame.None, _exactStep);
            Assert.That(game.Shots, Does.Not.Contain(shot));
            Assert.That(shot.Projectile.IsAlive, Is.False);
        }

        private static Shot FireHomingAt(Game game)
        {
            game.Step(_shot, _step);
            game.Step(InputFrame.None, _step);
            return HomingIn(game);
        }

        private static Shot HomingIn(Game game)
        {
            foreach (var shot in game.Shots)
            {
                if (shot.Kind == ShotKind.Homing)
                {
                    return shot;
                }
            }

            Assert.Fail("no homing shot was fired");
            return null;
        }
    }
}
