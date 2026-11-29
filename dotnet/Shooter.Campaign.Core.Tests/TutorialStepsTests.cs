using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    public sealed class TutorialStepsTests
    {
        private const float _frame = 1f / 60f;

        private static readonly string[] _everyStep =
        {
            TutorialStep.Move, TutorialStep.Aim, TutorialStep.Shoot, TutorialStep.Reload, TutorialStep.Crouch, TutorialStep.Cover,
        };

        private static readonly string[] _withoutCover =
        {
            TutorialStep.Move, TutorialStep.Aim, TutorialStep.Shoot, TutorialStep.Reload, TutorialStep.Crouch,
        };

        // 表の文のキー (tutorial.step.<キー>) とログに出るので、列挙だった頃の名前から変えない。
        private static readonly string[] _capitalizedReload = { "Reload" };
        private static readonly string[] _stepKeys = { "Move", "Aim", "Shoot", "Reload", "Crouch", "Cover" };

        private static TutorialObservation Frame(
            float moved = 0f,
            bool aiming = false,
            int hits = 0,
            bool reloading = false,
            bool crouching = false,
            bool inCover = false,
            float delta = _frame)
        {
            var actions = new List<string>();
            if (aiming)
            {
                actions.Add(TutorialAction.Aim);
            }

            if (reloading)
            {
                actions.Add(TutorialAction.Reload);
            }

            if (crouching)
            {
                actions.Add(TutorialAction.Crouch);
            }

            if (inCover)
            {
                actions.Add(TutorialAction.Cover);
            }

            return new TutorialObservation(delta, moved, hits, actions);
        }

        private static TutorialSteps AtStep(string step)
        {
            var steps = new TutorialSteps();
            while (steps.Current != step)
            {
                Finish(steps);
            }

            return steps;
        }

        // 移動は 1 回の観測で跳び (DefaultTeleportMeters) を超えられないので、終えるまで繰り返す
        private static void Finish(TutorialSteps steps)
        {
            var step = steps.Current;
            for (var i = 0; i < 10; i++)
            {
                if (steps.Observe(Finishing(step)))
                {
                    return;
                }
            }

            Assert.Fail($"{step} did not finish");
        }

        private static TutorialObservation Finishing(string step)
        {
            switch (step)
            {
                case TutorialStep.Move:
                    return Frame(moved: 1f);
                case TutorialStep.Aim:
                    return Frame(aiming: true, delta: TutorialStepsSpec.DefaultAimSeconds);
                case TutorialStep.Shoot:
                    return Frame(hits: TutorialStepsSpec.DefaultHitsRequired);
                case TutorialStep.Reload:
                    return Frame(reloading: true);
                case TutorialStep.Crouch:
                    return Frame(crouching: true);
                case TutorialStep.Cover:
                    return Frame(inCover: true);
                default:
                    throw new ArgumentOutOfRangeException(nameof(step));
            }
        }

        [Test]
        public void TheStepsGoFromMoveToCover()
        {
            Assert.That(TutorialSteps.Order, Is.EqualTo(_everyStep));
        }

        [Test]
        public void TheStepKeysKeepTheirNames()
        {
            Assert.That(TutorialSteps.Order, Is.EqualTo(_stepKeys));
        }

        [Test]
        public void StartsAtMove()
        {
            var steps = new TutorialSteps();

            Assert.That(steps.Current, Is.EqualTo(TutorialStep.Move));
            Assert.That(steps.CurrentIndex, Is.Zero);
            Assert.That(steps.IsComplete, Is.False);
            Assert.That(steps.StepProgress, Is.Zero);
        }

        [Test]
        public void WalkingTheDistanceFinishesMove()
        {
            var steps = new TutorialSteps(moveMeters: 3f);

            Assert.That(steps.Observe(Frame(moved: 1f)), Is.False);
            Assert.That(steps.Observe(Frame(moved: 1.5f)), Is.False);
            Assert.That(steps.StepProgress, Is.EqualTo(2.5f / 3f).Within(1e-5f));
            Assert.That(steps.Observe(Frame(moved: 0.5f)), Is.True);

            Assert.That(steps.Current, Is.EqualTo(TutorialStep.Aim));
        }

        [Test]
        public void ATeleportDoesNotCountAsWalking()
        {
            var steps = new TutorialSteps(moveMeters: 3f, teleportMeters: 2f);

            Assert.That(steps.Observe(Frame(moved: 50f)), Is.False);

            Assert.That(steps.StepProgress, Is.Zero);
            Assert.That(steps.Current, Is.EqualTo(TutorialStep.Move));
        }

        [Test]
        public void OtherActionsDoNotFinishMove()
        {
            var steps = new TutorialSteps();

            Assert.That(steps.Observe(Frame(aiming: true, hits: 5, reloading: true, crouching: true, inCover: true)), Is.False);

            Assert.That(steps.Current, Is.EqualTo(TutorialStep.Move));
        }

        [Test]
        public void AimingAddsUpEvenWhenReleased()
        {
            var steps = AtStep(TutorialStep.Aim);

            Assert.That(steps.Observe(Frame(aiming: true, delta: 0.3f)), Is.False);
            Assert.That(steps.Observe(Frame(aiming: false, delta: 5f)), Is.False, "time spent not aiming is not counted");
            Assert.That(steps.Observe(Frame(aiming: true, delta: 0.2f)), Is.True);

            Assert.That(steps.Current, Is.EqualTo(TutorialStep.Shoot));
        }

        [Test]
        public void ZeroAimSecondsFinishesOnTheFirstAimingFrame()
        {
            var steps = new TutorialSteps(aimSeconds: 0f);
            Finish(steps);

            Assert.That(steps.Observe(Frame(aiming: false)), Is.False);
            Assert.That(steps.Observe(Frame(aiming: true, delta: 0f)), Is.True);
        }

        [Test]
        public void HittingTheTargetsEnoughTimesFinishesShoot()
        {
            var steps = AtStep(TutorialStep.Shoot);

            Assert.That(steps.Observe(Frame(hits: 1)), Is.False);
            Assert.That(steps.Hits, Is.EqualTo(1));
            Assert.That(steps.Observe(Frame(hits: 1)), Is.False);
            Assert.That(steps.Observe(Frame(hits: 1)), Is.True);

            Assert.That(steps.Current, Is.EqualTo(TutorialStep.Reload));
            Assert.That(steps.Hits, Is.Zero);
        }

        [TestCase(TutorialStep.Reload)]
        [TestCase(TutorialStep.Crouch)]
        [TestCase(TutorialStep.Cover)]
        public void TheStateStepsFinishWhenTheStateIsSeen(string step)
        {
            var steps = AtStep(step);

            Assert.That(steps.Observe(Frame()), Is.False);
            Assert.That(steps.Observe(Finishing(step)), Is.True);
        }

        [Test]
        public void WhatWasDoneInAnEarlierStepIsNotCarriedOver()
        {
            var steps = new TutorialSteps();

            // 移動の手順で当てた分は射撃の手順に数えない
            steps.Observe(Frame(moved: 1f, hits: 3, aiming: true, delta: 1f));
            steps.Observe(Frame(moved: 2f));
            Assert.That(steps.Current, Is.EqualTo(TutorialStep.Aim));
            Assert.That(steps.StepProgress, Is.Zero);

            Finish(steps);
            Assert.That(steps.Current, Is.EqualTo(TutorialStep.Shoot));
            Assert.That(steps.Hits, Is.Zero);
        }

        [Test]
        public void OneObservationAdvancesOnlyOneStep()
        {
            var steps = AtStep(TutorialStep.Reload);

            Assert.That(steps.Observe(Frame(reloading: true, crouching: true, inCover: true)), Is.True);

            Assert.That(steps.Current, Is.EqualTo(TutorialStep.Crouch), "the crouch is counted on the next observation");
            Assert.That(steps.Observe(Frame(crouching: true, inCover: true)), Is.True);
            Assert.That(steps.Current, Is.EqualTo(TutorialStep.Cover));
        }

        [Test]
        public void FinishingCoverCompletesTheTutorial()
        {
            var steps = AtStep(TutorialStep.Cover);

            Assert.That(steps.Observe(Frame(inCover: true)), Is.True);

            Assert.That(steps.IsComplete, Is.True);
            Assert.That(steps.CurrentIndex, Is.EqualTo(TutorialSteps.Order.Count));
            Assert.That(steps.StepProgress, Is.EqualTo(1f));
            Assert.Throws<InvalidOperationException>(() => _ = steps.Current);
            Assert.That(steps.Observe(Frame(inCover: true)), Is.False, "nothing happens after completion");
        }

        [Test]
        public void RestartGoesBackToTheFirstStep()
        {
            var steps = AtStep(TutorialStep.Shoot);
            steps.Observe(Frame(hits: 1));

            steps.Restart();

            Assert.That(steps.Current, Is.EqualTo(TutorialStep.Move));
            Assert.That(steps.Hits, Is.Zero);
            Assert.That(steps.StepProgress, Is.Zero);
        }

        [Test]
        public void TheStatusCarriesTheStepItsActionAndTheDevice()
        {
            var steps = AtStep(TutorialStep.Shoot);
            steps.Observe(Frame(hits: 2));

            var status = new TutorialStatus(steps, "Player/Attack", InputDeviceKind.Gamepad);

            Assert.That(status.IsComplete, Is.False);
            Assert.That(status.Step, Is.EqualTo(TutorialStep.Shoot));
            Assert.That(status.StepNumber, Is.EqualTo(3));
            Assert.That(status.StepCount, Is.EqualTo(6));
            Assert.That(status.Hits, Is.EqualTo(2));
            Assert.That(status.HitsRequired, Is.EqualTo(3));
            Assert.That(status.ActionPath, Is.EqualTo("Player/Attack"));
            Assert.That(status.Device, Is.EqualTo(InputDeviceKind.Gamepad));
        }

        [Test]
        public void RulesWithoutCoverSkipTheCoverStep()
        {
            var steps = new TutorialSteps();
            steps.Restart(ActionRules.Default);

            Assert.That(steps.Steps, Is.EqualTo(_withoutCover));
            while (!steps.IsComplete)
            {
                Finish(steps);
            }

            var status = new TutorialStatus(steps, "Player/Crouch", InputDeviceKind.KeyboardMouse);
            Assert.That(status.IsComplete, Is.True, "finishing crouch ends the tutorial");
            Assert.That(status.StepNumber, Is.EqualTo(5));
            Assert.That(status.StepCount, Is.EqualTo(5));
        }

        [Test]
        public void RulesWithCoverAndAPlainRestartKeepEveryStep()
        {
            var steps = new TutorialSteps();

            steps.Restart(ActionRules.Default.WithCover(Cover.On));
            Assert.That(steps.Steps, Is.EqualTo(TutorialSteps.Order));

            steps.Restart(ActionRules.Default);
            steps.Restart();
            Assert.That(steps.Steps, Is.EqualTo(TutorialSteps.Order));
            Assert.That(new TutorialSteps().Steps, Is.EqualTo(TutorialSteps.Order));
            Assert.Throws<ArgumentNullException>(() => steps.Restart((ActionRules)null));
            Assert.Throws<ArgumentNullException>(() => TutorialSteps.OrderFor(null));
        }

        [Test]
        public void ACompletedStatusHasNoAction()
        {
            var steps = AtStep(TutorialStep.Cover);
            steps.Observe(Frame(inCover: true));

            var status = new TutorialStatus(steps, "Player/Cover", InputDeviceKind.KeyboardMouse);

            Assert.That(status.IsComplete, Is.True);
            Assert.That(status.StepNumber, Is.EqualTo(6));
            Assert.That(status.ActionPath, Is.Null);
        }

        [Test]
        public void StatusesWithTheSameValuesAreEqual()
        {
            var a = new TutorialStatus(new TutorialSteps(), "Player/Move", InputDeviceKind.KeyboardMouse);
            var b = new TutorialStatus(new TutorialSteps(), "Player/Move", InputDeviceKind.KeyboardMouse);

            Assert.That(a, Is.EqualTo(b));
            Assert.That(a == b, Is.True);
            Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));
            Assert.That(a, Is.Not.EqualTo(new TutorialStatus(new TutorialSteps(), "Player/Move", InputDeviceKind.Gamepad)));
            Assert.That(a != new TutorialStatus(AtStep(TutorialStep.Aim), "Player/Aim", InputDeviceKind.KeyboardMouse), Is.True);
        }

        [Test]
        public void StatusRejectsAMissingActionOrSteps()
        {
            Assert.Throws<ArgumentNullException>(() => new TutorialStatus(null, "Player/Move", InputDeviceKind.KeyboardMouse));
            Assert.Throws<ArgumentException>(() => new TutorialStatus(new TutorialSteps(), " ", InputDeviceKind.KeyboardMouse));
        }

        [TestCase(false, false, true)]
        [TestCase(true, false, false)]
        [TestCase(true, true, true)]
        [TestCase(false, true, true)]
        public void StartsTheFirstTimeOrWhenAskedFromTheMenu(bool completed, bool requested, bool expected)
        {
            Assert.That(TutorialSteps.ShouldStart(completed, requested), Is.EqualTo(expected));
        }

        [Test]
        public void RejectsInvalidSettings()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TutorialSteps(moveMeters: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TutorialSteps(moveMeters: float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TutorialSteps(aimSeconds: -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TutorialSteps(aimSeconds: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TutorialSteps(hitsRequired: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TutorialSteps(teleportMeters: 0f));
        }

        [Test]
        public void TheStatusReadsTheStepKeyFromTheSteps()
        {
            var status = new TutorialStatus(AtStep(TutorialStep.Reload), "Player/Reload", InputDeviceKind.KeyboardMouse);

            Assert.That(status.Step, Is.EqualTo("Reload"));
            Assert.That(status.StepNumber, Is.EqualTo(4));
            Assert.That(status.StepCount, Is.EqualTo(_everyStep.Length));
            Assert.That(status.HitsRequired, Is.EqualTo(TutorialStepsSpec.DefaultHitsRequired));
        }

        [Test]
        public void TheActionIdsKeepTheirNames()
        {
            Assert.That(TutorialAction.Aim, Is.EqualTo("aim"));
            Assert.That(TutorialAction.Reload, Is.EqualTo("reload"));
            Assert.That(TutorialAction.Crouch, Is.EqualTo("crouch"));
            Assert.That(TutorialAction.Cover, Is.EqualTo("cover"));
        }

        [Test]
        public void EachActionStepWaitsForItsOwnAction()
        {
            Assert.That(TutorialSteps.ActionFor(TutorialStep.Move), Is.Null);
            Assert.That(TutorialSteps.ActionFor(TutorialStep.Aim), Is.EqualTo(TutorialAction.Aim));
            Assert.That(TutorialSteps.ActionFor(TutorialStep.Shoot), Is.Null);
            Assert.That(TutorialSteps.ActionFor(TutorialStep.Reload), Is.EqualTo(TutorialAction.Reload));
            Assert.That(TutorialSteps.ActionFor(TutorialStep.Crouch), Is.EqualTo(TutorialAction.Crouch));
            Assert.That(TutorialSteps.ActionFor(TutorialStep.Cover), Is.EqualTo(TutorialAction.Cover));
            Assert.Throws<ArgumentOutOfRangeException>(() => TutorialSteps.ActionFor("Unknown"));
            Assert.Throws<ArgumentOutOfRangeException>(() => TutorialSteps.ActionFor(null));
        }

        [TestCase(TutorialStep.Reload, TutorialAction.Crouch)]
        [TestCase(TutorialStep.Crouch, TutorialAction.Reload)]
        [TestCase(TutorialStep.Cover, TutorialAction.Aim)]
        public void AnotherActionDoesNotFinishTheStep(string step, string other)
        {
            var steps = AtStep(step);

            Assert.That(steps.Observe(new TutorialObservation(_frame, 0f, 0, new[] { other })), Is.False);
            Assert.That(steps.Current, Is.EqualTo(step));
        }

        [Test]
        public void ActionIdsAreMatchedAsTheyAre()
        {
            var steps = AtStep(TutorialStep.Reload);

            Assert.That(steps.Observe(new TutorialObservation(_frame, 0f, 0, _capitalizedReload)), Is.False);
            Assert.That(steps.Observe(new TutorialObservation(_frame, 0f, 0, new[] { "jump", TutorialAction.Reload })), Is.True);
        }

        [Test]
        public void TheStepsReadTheirValuesFromTheSpec()
        {
            var spec = new TutorialStepsSpec(moveMeters: 1f, aimSeconds: 0.25f, hitsRequired: 2, teleportMeters: 1.5f, completedDisplaySeconds: 1f);
            var steps = new TutorialSteps(spec);

            Assert.That(steps.Spec, Is.SameAs(spec));
            Assert.That(steps.MoveMeters, Is.EqualTo(1f));
            Assert.That(steps.AimSeconds, Is.EqualTo(0.25f));
            Assert.That(steps.HitsRequired, Is.EqualTo(2));

            Assert.That(steps.Observe(Frame(moved: 1.6f)), Is.False, "farther than teleportMeters is a teleport");
            Assert.That(steps.Observe(Frame(moved: 1f)), Is.True);
            Assert.That(steps.Observe(Frame(aiming: true, delta: 0.25f)), Is.True);
            Assert.That(steps.Observe(Frame(hits: 1)), Is.False);
            Assert.That(steps.Observe(Frame(hits: 1)), Is.True);
            Assert.That(steps.Current, Is.EqualTo(TutorialStep.Reload));
        }

        [Test]
        public void TheDefaultStepsUseTheDefaultSpecValues()
        {
            var steps = new TutorialSteps();

            Assert.That(steps.MoveMeters, Is.EqualTo(TutorialStepsSpec.Default.MoveMeters));
            Assert.That(steps.AimSeconds, Is.EqualTo(TutorialStepsSpec.Default.AimSeconds));
            Assert.That(steps.HitsRequired, Is.EqualTo(TutorialStepsSpec.Default.HitsRequired));
            Assert.That(steps.Spec.TeleportMeters, Is.EqualTo(TutorialStepsSpec.Default.TeleportMeters));
            Assert.Throws<ArgumentNullException>(() => new TutorialSteps((TutorialStepsSpec)null));
        }

        [Test]
        public void TheSpecRejectsInvalidValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TutorialStepsSpec(moveMeters: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TutorialStepsSpec(aimSeconds: float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TutorialStepsSpec(hitsRequired: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TutorialStepsSpec(teleportMeters: float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TutorialStepsSpec(completedDisplaySeconds: -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TutorialStepsSpec(completedDisplaySeconds: float.NaN));
            Assert.That(new TutorialStepsSpec(completedDisplaySeconds: 0f).CompletedDisplaySeconds, Is.Zero);
        }
    }
}
