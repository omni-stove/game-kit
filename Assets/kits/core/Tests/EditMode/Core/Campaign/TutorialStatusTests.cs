using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TutorialStatusTests
    {
        private static readonly string[] _jumpAndDash = { "Jump", "Dash" };
        private static readonly string[] _lowerJumpAndDash = { "jump", "Dash" };
        private static readonly string[] _emptyKey = { "" };
        private static readonly string[] _blankKey = { " " };
        private static readonly string[] _jumpAndNull = { "Jump", null };
        private static readonly string[] _repeatedDash = { "Dash", "Jump", "Dash" };
        private static readonly string[] _dashThenJump = { "Dash", "Jump" };
        private static readonly string[] _jumpOnly = { "Jump" };

        [Test]
        public void TheStatusCarriesTheStepKeyItsActionAndTheDevice()
        {
            var status = new TutorialStatus(new Progress(_jumpAndDash, 1, hits: 2, hitsRequired: 3), "Player/Dash", InputDeviceKind.Gamepad);

            Assert.That(status.IsComplete, Is.False);
            Assert.That(status.Step, Is.EqualTo("Dash"));
            Assert.That(status.StepNumber, Is.EqualTo(2));
            Assert.That(status.StepCount, Is.EqualTo(2));
            Assert.That(status.Hits, Is.EqualTo(2));
            Assert.That(status.HitsRequired, Is.EqualTo(3));
            Assert.That(status.ActionPath, Is.EqualTo("Player/Dash"));
            Assert.That(status.Device, Is.EqualTo(InputDeviceKind.Gamepad));
            Assert.That(status.ToString(), Is.EqualTo("Dash 2/2 hits 2/3 Player/Dash on Gamepad"));
        }

        [Test]
        public void ACompletedStatusHasNoStepOrAction()
        {
            var status = new TutorialStatus(new Progress(_jumpAndDash, 2), "Player/Dash", InputDeviceKind.KeyboardMouse);

            Assert.That(status.IsComplete, Is.True);
            Assert.That(status.Step, Is.Null);
            Assert.That(status.ActionPath, Is.Null);
            Assert.That(status.StepNumber, Is.EqualTo(2));
            Assert.That(status.StepCount, Is.EqualTo(2));
            Assert.That(status.ToString(), Is.EqualTo("complete"));
            Assert.That(new TutorialStatus(new Progress(_jumpAndDash, 2), null, InputDeviceKind.KeyboardMouse), Is.EqualTo(status));
        }

        [Test]
        public void StatusesWithTheSameValuesAreEqual()
        {
            var a = new TutorialStatus(new Progress(_jumpAndDash, 0), "Player/Jump", InputDeviceKind.KeyboardMouse);
            var b = new TutorialStatus(new Progress(_jumpAndDash, 0), "Player/Jump", InputDeviceKind.KeyboardMouse);

            Assert.That(a, Is.EqualTo(b));
            Assert.That(a == b, Is.True);
            Assert.That(a.Equals((object)b), Is.True);
            Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));
            Assert.That(a, Is.Not.EqualTo(new TutorialStatus(new Progress(_jumpAndDash, 0), "Player/Jump", InputDeviceKind.Gamepad)));
            Assert.That(a != new TutorialStatus(new Progress(_jumpAndDash, 1), "Player/Dash", InputDeviceKind.KeyboardMouse), Is.True);
            Assert.That(a != new TutorialStatus(new Progress(_lowerJumpAndDash, 0), "Player/Jump", InputDeviceKind.KeyboardMouse), Is.True, "step keys are compared as they are");
        }

        [Test]
        public void StatusRejectsMissingStepsActionsOrKeys()
        {
            Assert.Throws<ArgumentNullException>(() => _ = new TutorialStatus(null, "Player/Jump", InputDeviceKind.KeyboardMouse));
            Assert.Throws<ArgumentException>(() => _ = new TutorialStatus(new Progress(_jumpAndDash, 0), " ", InputDeviceKind.KeyboardMouse));
            Assert.Throws<ArgumentException>(() => _ = new TutorialStatus(new Progress(null, 0), "Player/Jump", InputDeviceKind.KeyboardMouse));
            Assert.Throws<ArgumentException>(() => _ = new TutorialStatus(new Progress(_emptyKey, 0), "Player/Jump", InputDeviceKind.KeyboardMouse));
        }

        [Test]
        public void ObservationRejectsInvalidValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Observe(delta: -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => Observe(delta: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => Observe(delta: float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => Observe(moved: -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => Observe(moved: float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => Observe(hits: -1));
        }

        [Test]
        public void ObservationKeepsWhatWasSeen()
        {
            var observation = new TutorialObservation(0.25f, 1.5f, 2, _jumpAndDash);

            Assert.That(observation.DeltaSeconds, Is.EqualTo(0.25f));
            Assert.That(observation.MovedMeters, Is.EqualTo(1.5f));
            Assert.That(observation.Hits, Is.EqualTo(2));
            Assert.That(observation.Actions, Is.EqualTo(_jumpAndDash));
            Assert.That(observation.Saw("Jump"), Is.True);
            Assert.That(observation.Saw("Dash"), Is.True);
            Assert.That(observation.Saw("Slide"), Is.False);
        }

        [Test]
        public void ObservationComparesActionIdsAsTheyAre()
        {
            var observation = new TutorialObservation(0f, 0f, 0, _jumpAndDash);

            Assert.That(observation.Saw("jump"), Is.False);
            Assert.That(observation.Saw("Jump "), Is.False);
            Assert.Throws<ArgumentException>(() => observation.Saw(null));
            Assert.Throws<ArgumentException>(() => observation.Saw(" "));
        }

        [Test]
        public void ObservationCountsARepeatedActionOnce()
        {
            var observation = new TutorialObservation(0f, 0f, 0, _repeatedDash);

            Assert.That(observation.Actions, Is.EqualTo(_dashThenJump));
        }

        [Test]
        public void ObservationCopiesTheActions()
        {
            var actions = new List<string> { "Jump" };
            var observation = new TutorialObservation(0f, 0f, 0, actions);

            actions.Add("Dash");

            Assert.That(observation.Actions, Is.EqualTo(_jumpOnly));
            Assert.That(observation.Saw("Dash"), Is.False);
        }

        [Test]
        public void ObservationWithoutActionsSawNothing()
        {
            Assert.That(new TutorialObservation(0f, 0f, 0).Actions, Is.Empty);
            Assert.That(new TutorialObservation(0f, 0f, 0, null).Saw("Jump"), Is.False);
            Assert.That(default(TutorialObservation).Actions, Is.Empty);
            Assert.That(default(TutorialObservation).Saw("Jump"), Is.False);
        }

        [Test]
        public void ObservationRejectsEmptyActionIds()
        {
            Assert.Throws<ArgumentException>(() => _ = new TutorialObservation(0f, 0f, 0, _jumpAndNull));
            Assert.Throws<ArgumentException>(() => _ = new TutorialObservation(0f, 0f, 0, _emptyKey));
            Assert.Throws<ArgumentException>(() => _ = new TutorialObservation(0f, 0f, 0, _blankKey));
        }

        private static TutorialObservation Observe(float delta = 0f, float moved = 0f, int hits = 0)
        {
            return new TutorialObservation(delta, moved, hits);
        }

        private sealed class Progress : ITutorialProgress
        {
            public Progress(string[] steps, int index, int hits = 0, int hitsRequired = 1)
            {
                Steps = steps;
                CurrentIndex = index;
                Hits = hits;
                HitsRequired = hitsRequired;
            }

            public IReadOnlyList<string> Steps { get; }

            public bool IsComplete => Steps != null && CurrentIndex >= Steps.Count;

            public int CurrentIndex { get; }

            public string Current => Steps[CurrentIndex];

            public int Hits { get; }

            public int HitsRequired { get; }
        }
    }
}
