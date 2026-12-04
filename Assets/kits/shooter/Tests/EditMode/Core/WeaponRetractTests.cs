using System;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shooter.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class WeaponRetractTests
    {
        private const float _frame = 1f / 60f;
        private const float _barrel = 0.6f;

        private static readonly WeaponRetractSpec _spec = new WeaponRetractSpec(
            maxRetractMeters: 0.25f, maxLowerDegrees: 50f, wallMarginMeters: 0.05f, blendSeconds: 0.08f);

        private static void Run(WeaponRetract retract, float seconds, float wallDistance)
        {
            var frames = (int)MathF.Round(seconds / _frame);
            for (var i = 0; i < frames; i++)
            {
                retract.Tick(_frame, _barrel, wallDistance);
            }
        }

        [Test]
        public void NoWallKeepsTheWeaponWhereItIs()
        {
            WeaponRetract.Solve(_spec, _barrel, float.PositiveInfinity, out var retract, out var lower);

            Assert.That(retract, Is.EqualTo(0f));
            Assert.That(lower, Is.EqualTo(0f));
        }

        [Test]
        public void AWallBeyondTheMuzzleAndMarginDoesNotPull()
        {
            WeaponRetract.Solve(_spec, _barrel, 0.7f, out var retract, out var lower);

            Assert.That(retract, Is.EqualTo(0f));
            Assert.That(lower, Is.EqualTo(0f));
        }

        [Test]
        public void AWallTheMuzzleReachesPullsTheWeaponBackToTheMargin()
        {
            WeaponRetract.Solve(_spec, _barrel, 0.5f, out var retract, out var lower);

            Assert.That(retract, Is.EqualTo(0.15f).Within(1e-5f));
            Assert.That(lower, Is.EqualTo(0f));
            Assert.That(_barrel - retract, Is.EqualTo(0.5f - _spec.WallMarginMeters).Within(1e-5f));
        }

        [Test]
        public void PastTheRetractLimitTheMuzzleIsLoweredToKeepTheMargin()
        {
            WeaponRetract.Solve(_spec, _barrel, 0.3f, out var retract, out var lower);

            Assert.That(retract, Is.EqualTo(0.25f));
            Assert.That(lower, Is.EqualTo(33.557f).Within(0.01f));
            var muzzleAhead = -retract + (_barrel * MathF.Cos(lower * MathF.PI / 180f));
            Assert.That(muzzleAhead, Is.EqualTo(0.3f - _spec.WallMarginMeters).Within(1e-4f));
        }

        [Test]
        public void TheMuzzleIsNotLoweredPastItsLimit()
        {
            WeaponRetract.Solve(_spec, _barrel, 0f, out var retract, out var lower);

            Assert.That(retract, Is.EqualTo(0.25f));
            Assert.That(lower, Is.EqualTo(50f));
        }

        [Test]
        public void TickEasesTowardTheWallAndSettlesOnIt()
        {
            var retract = new WeaponRetract(_spec);

            retract.Tick(_frame, _barrel, 0.5f);

            Assert.That(retract.RetractMeters, Is.GreaterThan(0f).And.LessThan(0.15f));

            Run(retract, 1f, 0.5f);

            Assert.That(retract.RetractMeters, Is.EqualTo(0.15f).Within(1e-5f));
            Assert.That(retract.LowerDegrees, Is.EqualTo(0f));
        }

        [Test]
        public void LeavingTheWallReturnsExactlyToRest()
        {
            var retract = new WeaponRetract(_spec);
            Run(retract, 1f, 0.1f);
            Assert.That(retract.RetractMeters, Is.EqualTo(0.25f));
            Assert.That(retract.LowerDegrees, Is.EqualTo(50f));

            retract.Tick(_frame, _barrel, float.PositiveInfinity);

            Assert.That(retract.RetractMeters, Is.GreaterThan(0f).And.LessThan(0.25f));
            Assert.That(retract.LowerDegrees, Is.GreaterThan(0f).And.LessThan(50f));

            Run(retract, 1f, float.PositiveInfinity);

            Assert.That(retract.IsAtRest, Is.True);
            Assert.That(retract.RetractMeters, Is.EqualTo(0f));
            Assert.That(retract.LowerDegrees, Is.EqualTo(0f));
        }

        [Test]
        public void ZeroBlendSecondsSnapsAtOnce()
        {
            var retract = new WeaponRetract(new WeaponRetractSpec(blendSeconds: 0f));

            retract.Tick(_frame, _barrel, 0.5f);

            Assert.That(retract.RetractMeters, Is.EqualTo(0.15f).Within(1e-5f));
        }

        [Test]
        public void ZeroDeltaKeepsTheCurrentAmount()
        {
            var retract = new WeaponRetract(_spec);

            retract.Tick(0f, _barrel, 0.5f);

            Assert.That(retract.IsAtRest, Is.True);
        }

        [Test]
        public void ResetReturnsToRest()
        {
            var retract = new WeaponRetract(_spec);
            Run(retract, 1f, 0.1f);

            retract.Reset();

            Assert.That(retract.IsAtRest, Is.True);
        }

        [Test]
        public void DefaultSpecIsUsedWhenNoneIsGiven()
        {
            Assert.That(new WeaponRetract().Spec, Is.SameAs(WeaponRetractSpec.Default));
            Assert.That(WeaponRetractSpec.Default.MaxRetractMeters, Is.EqualTo(WeaponRetractSpec.DefaultMaxRetractMeters));
            Assert.That(WeaponRetractSpec.Default.MaxLowerDegrees, Is.EqualTo(WeaponRetractSpec.DefaultMaxLowerDegrees));
            Assert.That(WeaponRetractSpec.Default.WallMarginMeters, Is.EqualTo(WeaponRetractSpec.DefaultWallMarginMeters));
            Assert.That(WeaponRetractSpec.Default.BlendSeconds, Is.EqualTo(WeaponRetractSpec.DefaultBlendSeconds));
            Assert.Throws<ArgumentNullException>(() => new WeaponRetract().Spec = null);
        }

        [Test]
        public void SpecRejectsValuesOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WeaponRetractSpec(maxRetractMeters: -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WeaponRetractSpec(maxRetractMeters: float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WeaponRetractSpec(maxLowerDegrees: 91f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WeaponRetractSpec(maxLowerDegrees: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WeaponRetractSpec(wallMarginMeters: -0.01f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WeaponRetractSpec(blendSeconds: float.NaN));
        }

        [Test]
        public void SolveRejectsBadInputs()
        {
            Assert.Throws<ArgumentNullException>(() => WeaponRetract.Solve(null, _barrel, 1f, out _, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => WeaponRetract.Solve(_spec, -0.1f, 1f, out _, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => WeaponRetract.Solve(_spec, _barrel, -0.1f, out _, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => WeaponRetract.Solve(_spec, _barrel, float.NaN, out _, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WeaponRetract(_spec).Tick(-1f, _barrel, 1f));
        }
    }
}
