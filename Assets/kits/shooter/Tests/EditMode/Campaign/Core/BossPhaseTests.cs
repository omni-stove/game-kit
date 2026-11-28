using System;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shooter.Campaign.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class BossPhaseTests
    {
        private static readonly string[] _coreOnly = { "Core" };
        private static readonly string[] _coreAndEye = { "Core", "Core", "Eye" };
        private static readonly string[] _coreEyeDeduped = { "Core", "Eye" };
        private static readonly string[] _emptyName = { "" };

        [Test]
        public void PhaseDropsRepeatedWeakPointsAndRefusesBadValues()
        {
            var phase = new BossPhase("A", null, exposedWeakPoints: _coreAndEye);

            Assert.That(phase.ExposedWeakPoints, Is.EqualTo(_coreEyeDeduped));
            Assert.That(phase.Exposes("Eye"), Is.True);
            Assert.That(phase.Exposes("Tail"), Is.False);
            Assert.That(new BossPhase("B", null).ExposedWeakPoints, Is.Empty);

            Assert.Throws<ArgumentException>(() => new BossPhase(" ", null));
            Assert.Throws<ArgumentException>(() => new BossPhase("A", null, exposedWeakPoints: _emptyName));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BossPhase("A", null, moveSpeedMultiplier: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BossPhase("A", null, moveSpeedMultiplier: float.PositiveInfinity));
        }

        [Test]
        public void TheShooterPhaseRunsInTheKitPhases()
        {
            var phases = new BossPhases<BossPhase>(new[]
            {
                new BossPhase("Guarded", null),
                new BossPhase("Exposed", BossPhaseTrigger.HealthAtOrBelow(0.5f), moveSpeedMultiplier: 2f, exposedWeakPoints: _coreOnly),
            });

            var change = phases.Update(0.5f, 0f);

            Assert.That(change.HasValue, Is.True);
            Assert.That(change.Value.Current.Exposes("Core"), Is.True);
            Assert.That(phases.Current.MoveSpeedMultiplier, Is.EqualTo(2f));
        }
    }
}
