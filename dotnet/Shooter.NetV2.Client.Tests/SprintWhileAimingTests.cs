using System.Numerics;
using GameKit.Core;
using NUnit.Framework;
using Shooter.Core;
using Shooter.Protocol;

namespace Shooter.NetV2.Client.Tests
{
    public sealed class SprintWhileAimingTests
    {
        private static readonly Vector2 _forward = new Vector2(0f, 1f);

        private SprintInput _sprint;
        private SprintAimState _state;

        [SetUp]
        public void SetUp()
        {
            _sprint = new SprintInput();
            _state = new SprintAimState(_sprint);
        }

        [TestCase(SprintWhileAiming.CancelsAim, false)]
        [TestCase(SprintWhileAiming.Blocked, false)]
        [TestCase(SprintWhileAiming.Both, true)]
        public void ThePredictionSprintsWhileAimingOnlyWhenTheRuleAllowsBoth(SprintWhileAiming rule, bool expected)
        {
            var frame = new InputFrame(1, _forward, 0f, InputButtons.Sprint | InputButtons.Aim);

            Assert.That(SnapshotMotion.ToInput(frame, false, new MatchRulesSync { SprintWhileAiming = rule }).Sprint, Is.EqualTo(expected));
        }

        [Test]
        public void RunningOffCancelsTheAimUntilItIsPressedAgain()
        {
            Step(SprintWhileAiming.CancelsAim, aiming: true);
            Assert.That(Step(SprintWhileAiming.CancelsAim, aiming: true, pressed: true, held: true), Is.True);
            Assert.That(_state.IsAimCancelled, Is.True);

            _state.ReadAim(true, false);
            Assert.That(_state.IsAimCancelled, Is.True);
            _state.ReadAim(true, true);
            Assert.That(_state.IsAimCancelled, Is.False);
            Assert.That(Step(SprintWhileAiming.CancelsAim, aiming: true, held: true), Is.False, "aiming last stops the sprint");
            Assert.That(_state.IsAimCancelled, Is.False);
        }

        [Test]
        public void SprintThatCannotRunKeepsTheAim()
        {
            Step(SprintWhileAiming.CancelsAim, aiming: true);
            Step(SprintWhileAiming.CancelsAim, aiming: true, pressed: true, held: true, canRun: false);
            Assert.That(_state.IsAimCancelled, Is.False);

            _state.Update(SprintWhileAiming.CancelsAim, true, true, HoldMode.Hold, Vector2.Zero, true, false);
            Assert.That(_state.IsAimCancelled, Is.False, "standing still");
        }

        [Test]
        public void BlockedKeepsTheAimAndRefusesTheSprint()
        {
            Step(SprintWhileAiming.Blocked, aiming: true);
            Assert.That(Step(SprintWhileAiming.Blocked, aiming: true, pressed: true, held: true), Is.False);
            Assert.That(_state.IsAimCancelled, Is.False);
        }

        [Test]
        public void BothKeepsTheAimAndTheSprint()
        {
            Assert.That(Step(SprintWhileAiming.Both, aiming: false, pressed: true, held: true), Is.True);
            Assert.That(Step(SprintWhileAiming.Both, aiming: true, held: true), Is.True);
            Assert.That(_state.IsAimCancelled, Is.False);
        }

        private bool Step(SprintWhileAiming rule, bool aiming, bool pressed = false, bool held = false, bool canRun = true)
        {
            return _state.Update(rule, aiming, canRun, HoldMode.Hold, _forward, held, pressed);
        }
    }
}
