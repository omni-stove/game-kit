using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class LockOnAcquisitionTests
    {
        private const float _step = 0.25f;

        private static readonly LockOnSettings _settings = new LockOnSettings(lockOnSeconds: 1f, coneDegrees: 10f);

        [Test]
        public void LocksAfterHoldingTheTargetInTheConeForTheLockOnSeconds()
        {
            var acquisition = new LockOnAcquisition();
            var targets = new[] { new LockOnCandidate(7, new Vector3(0f, 0f, 20f)) };

            for (var i = 0; i < 3; i++)
            {
                acquisition.Update(_settings, _step, true, Vector3.Zero, Vector3.UnitZ, targets);
                Assert.That(acquisition.TargetId, Is.EqualTo(7));
                Assert.That(acquisition.IsLocked, Is.False, "after " + ((i + 1) * _step) + " s");
                Assert.That(acquisition.LockedTargetId, Is.Null);
            }

            Assert.That(acquisition.Progress, Is.EqualTo(0.75f).Within(1e-5f));
            acquisition.Update(_settings, _step, true, Vector3.Zero, Vector3.UnitZ, targets);

            Assert.That(acquisition.IsLocked, Is.True);
            Assert.That(acquisition.LockedTargetId, Is.EqualTo(7));
            Assert.That(acquisition.Progress, Is.EqualTo(1f));
        }

        [Test]
        public void AZeroLockOnTimeLocksAtOnce()
        {
            var acquisition = new LockOnAcquisition();
            acquisition.Update(new LockOnSettings(0f, 10f), _step, true, Vector3.Zero, Vector3.UnitZ, new[] { new LockOnCandidate(1, Vector3.UnitZ) });

            Assert.That(acquisition.LockedTargetId, Is.EqualTo(1));
        }

        [Test]
        public void ATargetOutsideTheConeIsNotCaught()
        {
            var acquisition = new LockOnAcquisition();

            // 11 度ずれた相手
            var point = new Vector3((float)Math.Tan(11.0 * Math.PI / 180.0) * 20f, 0f, 20f);
            acquisition.Update(_settings, _step, true, Vector3.Zero, Vector3.UnitZ, new[] { new LockOnCandidate(1, point) });

            Assert.That(acquisition.TargetId, Is.Null);
            Assert.That(acquisition.Progress, Is.Zero);
        }

        [Test]
        public void ATargetBeyondTheRangeIsNotCaught()
        {
            var acquisition = new LockOnAcquisition();
            var settings = new LockOnSettings(1f, 10f, range: 15f);

            acquisition.Update(settings, _step, true, Vector3.Zero, Vector3.UnitZ, new[] { new LockOnCandidate(1, new Vector3(0f, 0f, 20f)) });
            Assert.That(acquisition.TargetId, Is.Null);

            acquisition.Update(settings, _step, true, Vector3.Zero, Vector3.UnitZ, new[] { new LockOnCandidate(1, new Vector3(0f, 0f, 15f)) });
            Assert.That(acquisition.TargetId, Is.EqualTo(1), "exactly at the range");
        }

        [Test]
        public void ByDefaultTheRangeDoesNotLimitTheCatch()
        {
            var acquisition = new LockOnAcquisition();

            acquisition.Update(_settings, _step, true, Vector3.Zero, Vector3.UnitZ, new[] { new LockOnCandidate(1, new Vector3(0f, 0f, 1e6f)) });

            Assert.That(float.IsPositiveInfinity(_settings.Range), Is.True);
            Assert.That(acquisition.TargetId, Is.EqualTo(1));
        }

        [Test]
        public void LeavingTheConeOrStoppingAimingStartsOver()
        {
            var acquisition = new LockOnAcquisition();
            var inside = new[] { new LockOnCandidate(1, Vector3.UnitZ * 10f) };
            var outside = new[] { new LockOnCandidate(1, Vector3.UnitX * 10f) };

            Hold(acquisition, inside, 3);
            acquisition.Update(_settings, _step, true, Vector3.Zero, Vector3.UnitZ, outside);
            Assert.That(acquisition.TargetId, Is.Null);

            Hold(acquisition, inside, 3);
            acquisition.Update(_settings, _step, false, Vector3.Zero, Vector3.UnitZ, inside);
            Assert.That(acquisition.TargetId, Is.Null, "stopped aiming");

            Hold(acquisition, inside, 3);
            acquisition.Update(_settings, _step, true, Vector3.Zero, Vector3.Zero, inside);
            Assert.That(acquisition.TargetId, Is.Null, "no aim direction");

            Hold(acquisition, inside, 3);
            Assert.That(acquisition.IsLocked, Is.False, "the time before letting go is not kept");
        }

        [Test]
        public void CatchesTheTargetNearestTheAimAndKeepsItWhileItStaysInTheCone()
        {
            var acquisition = new LockOnAcquisition();
            var near = new LockOnCandidate(2, new Vector3(0.5f, 0f, 20f));
            var far = new LockOnCandidate(1, new Vector3(2f, 0f, 20f));

            acquisition.Update(_settings, _step, true, Vector3.Zero, Vector3.UnitZ, new[] { far, near });
            Assert.That(acquisition.TargetId, Is.EqualTo(2));

            // 今の相手がまだ円錐にいれば、もっと狙いに近い相手が来ても乗り換えない
            var nearer = new LockOnCandidate(3, new Vector3(0f, 0f, 20f));
            Hold(acquisition, new[] { nearer, near }, 3);
            Assert.That(acquisition.LockedTargetId, Is.EqualTo(2));
        }

        [Test]
        public void ChangingTheSettingsStartsOver()
        {
            var acquisition = new LockOnAcquisition();
            var targets = new[] { new LockOnCandidate(1, Vector3.UnitZ) };
            Hold(acquisition, targets, 3);

            var other = new LockOnSettings(1f, 10f);
            acquisition.Update(other, _step, true, Vector3.Zero, Vector3.UnitZ, targets);

            Assert.That(acquisition.HeldSeconds, Is.EqualTo(_step));
            Assert.That(acquisition.Settings, Is.SameAs(other));
        }

        [Test]
        public void ALuredTargetIsNotCaughtAndStartsOverWhenTheLureIsGone()
        {
            var acquisition = new LockOnAcquisition();
            var lure = new StubLure();
            var targets = new[] { new LockOnCandidate(1, Vector3.UnitZ * 10f, lure) };

            Hold(acquisition, targets, 3);
            Assert.That(acquisition.TargetId, Is.EqualTo(1));

            lure.Luring = true;
            acquisition.Update(_settings, _step, true, Vector3.Zero, Vector3.UnitZ, targets);
            Assert.That(acquisition.TargetId, Is.Null);

            lure.Luring = false;
            acquisition.Update(_settings, _step, true, Vector3.Zero, Vector3.UnitZ, targets);
            Assert.That(acquisition.HeldSeconds, Is.EqualTo(_step), "the time before the lure is not kept");
            Assert.That(acquisition.IsLocked, Is.False);
        }

        [Test]
        public void ALuredTargetLetsAnotherInTheConeBeCaught()
        {
            var acquisition = new LockOnAcquisition();
            var lured = new LockOnCandidate(1, new Vector3(0f, 0f, 20f), new StubLure { Luring = true });
            var plain = new LockOnCandidate(2, new Vector3(1f, 0f, 20f));

            acquisition.Update(_settings, _step, true, Vector3.Zero, Vector3.UnitZ, new[] { lured, plain });

            Assert.That(acquisition.TargetId, Is.EqualTo(2));
        }

        [Test]
        public void ProgressIsZeroBeforeAnyUpdate()
        {
            var acquisition = new LockOnAcquisition();

            Assert.That(acquisition.Progress, Is.Zero);
            Assert.That(acquisition.IsLocked, Is.False);
            Assert.That(acquisition.Settings, Is.Null);
        }

        [Test]
        public void RejectsInvalidInput()
        {
            var acquisition = new LockOnAcquisition();
            var none = Array.Empty<LockOnCandidate>();

            Assert.Throws<ArgumentNullException>(() => acquisition.Update(null, _step, true, Vector3.Zero, Vector3.UnitZ, none));
            Assert.Throws<ArgumentNullException>(() => acquisition.Update(_settings, _step, true, Vector3.Zero, Vector3.UnitZ, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => acquisition.Update(_settings, -1f, true, Vector3.Zero, Vector3.UnitZ, none));
        }

        [Test]
        public void SettingsRejectOutOfRangeValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LockOnSettings(-1f, 10f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LockOnSettings(float.PositiveInfinity, 10f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LockOnSettings(1f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LockOnSettings(1f, 91f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LockOnSettings(1f, 10f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LockOnSettings(1f, 10f, float.NaN));
        }

        [Test]
        public void SettingsDefaultToTheDeclaredValues()
        {
            var settings = new LockOnSettings();

            Assert.That(settings.LockOnSeconds, Is.EqualTo(LockOnSettings.DefaultLockOnSeconds));
            Assert.That(settings.ConeDegrees, Is.EqualTo(LockOnSettings.DefaultConeDegrees));
            Assert.That(settings.Range, Is.EqualTo(LockOnSettings.DefaultRange));
        }

        [Test]
        public void IsInConeMeasuresFromTheEyeAlongTheAim()
        {
            var eye = new Vector3(0f, 1.6f, 0f);

            Assert.That(LockOnAcquisition.IsInCone(10f, eye, new Vector3(0f, 0f, 3f), eye + new Vector3(1f, 0f, 10f)), Is.True);
            Assert.That(LockOnAcquisition.IsInCone(10f, eye, Vector3.UnitZ, eye + new Vector3(3f, 0f, 10f)), Is.False);
            Assert.That(LockOnAcquisition.IsInCone(10f, eye, Vector3.Zero, eye + Vector3.UnitZ), Is.False, "no aim");
        }

        [Test]
        public void IsInConeWithSettingsAlsoChecksTheRange()
        {
            var settings = new LockOnSettings(1f, 10f, range: 5f);

            Assert.That(LockOnAcquisition.IsInCone(settings, Vector3.Zero, Vector3.UnitZ, new Vector3(0f, 0f, 4f)), Is.True);
            Assert.That(LockOnAcquisition.IsInCone(settings, Vector3.Zero, Vector3.UnitZ, new Vector3(0f, 0f, 6f)), Is.False);
            Assert.Throws<ArgumentNullException>(() => LockOnAcquisition.IsInCone(null, Vector3.Zero, Vector3.UnitZ, Vector3.UnitZ));
        }

        [Test]
        public void AngleToIsZeroAtTheEyeAndMeasuresDegrees()
        {
            Assert.That(LockOnAcquisition.AngleTo(Vector3.Zero, Vector3.UnitZ, Vector3.Zero), Is.Zero);
            Assert.That(LockOnAcquisition.AngleTo(Vector3.Zero, Vector3.UnitZ, new Vector3(1f, 0f, 1f)), Is.EqualTo(45f).Within(1e-3f));
            Assert.That(LockOnAcquisition.AngleTo(Vector3.Zero, Vector3.UnitZ, -Vector3.UnitZ), Is.EqualTo(180f).Within(1e-3f));
        }

        private static void Hold(LockOnAcquisition acquisition, IReadOnlyList<LockOnCandidate> targets, int steps)
        {
            for (var i = 0; i < steps; i++)
            {
                acquisition.Update(_settings, _step, true, Vector3.Zero, Vector3.UnitZ, targets);
            }
        }

        private sealed class StubLure : ILockOnLure
        {
            public bool Luring { get; set; }

            public bool TryLure(Vector3 seeker, Vector3 target, out int decoyId, out Vector3 decoyPoint)
            {
                decoyId = Luring ? 1 : 0;
                decoyPoint = target;
                return Luring;
            }
        }
    }
}
