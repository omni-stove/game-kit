using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    public sealed class GameTests
    {
        private const float _step = 1f / 60f;

        private static readonly InputFrame _shot = new InputFrame(Vector2.Zero, Vector2.Zero, true, false, false, false);
        private static readonly InputFrame _roll = new InputFrame(Vector2.Zero, Vector2.Zero, false, true, false, false);
        private static readonly InputFrame _boost = new InputFrame(Vector2.Zero, Vector2.Zero, false, false, true, false);
        private static readonly InputFrame _brake = new InputFrame(Vector2.Zero, Vector2.Zero, false, false, false, true);

        private static readonly Spec _gauge = new Spec(
            gaugeMax: 1f, gaugeDrainPerSecond: 0.5f, gaugeRefillPerSecond: 0.25f, gaugeRecover: 0.25f, boostScale: 2f, brakeScale: 0.5f);

        // 押した歩で印がつくようにし、印のテストを押し続ける歩の数に左右させない。
        private static readonly Spec _noDelay = new Spec(lockOnDelay: 0f);

        [Test]
        public void PressingShotFiresOneShotStraightAtTheAim()
        {
            var game = NewGame(Spec.Default);
            var fired = new List<Shot>();
            game.ShotFired += fired.Add;

            for (var i = 0; i < 10; i++)
            {
                game.Step(_shot, _step);
            }

            Assert.That(fired, Has.Count.EqualTo(1), "holding the button does not fire again");
            Assert.That(fired[0].Kind, Is.EqualTo(ShotKind.Straight));
            RailPathTests.AssertNear(Vector3.Normalize(fired[0].Velocity), Vector3.UnitZ);
            Assert.That(fired[0].Velocity.Length(), Is.EqualTo(Spec.Default.ShotSpeed).Within(1e-3f));
        }

        [Test]
        public void ANewPressFiresAgainAfterTheInterval()
        {
            var game = NewGame(new Spec(shotInterval: 0.1f));
            var fired = 0;
            game.ShotFired += _ => fired++;

            game.Step(_shot, _step);
            game.Step(InputFrame.None, _step);
            game.Step(_shot, _step);
            Assert.That(fired, Is.EqualTo(1), "a press inside the interval does not fire");

            for (var i = 0; i < 6; i++)
            {
                game.Step(InputFrame.None, _step);
            }

            game.Step(_shot, _step);
            Assert.That(fired, Is.EqualTo(2));
        }

        [Test]
        public void AShotDestroysTheTargetInItsWay()
        {
            var game = NewGame(Spec.Default);
            var target = game.AddTarget(new Vector3(0f, 0f, 20f), 1f, 1);
            var destroyed = new List<Target>();
            game.TargetDestroyed += destroyed.Add;

            game.Step(_shot, _step);
            for (var i = 0; i < 30 && destroyed.Count == 0; i++)
            {
                game.Step(InputFrame.None, _step);
            }

            Assert.That(destroyed, Is.EqualTo(new[] { target }));
            Assert.That(game.Targets, Is.Empty);
            Assert.That(game.Shots, Is.Empty, "the shot is used up by the hit");
        }

        [Test]
        public void AShotPassesTargetsOffItsLine()
        {
            var game = NewGame(Spec.Default);
            var target = game.AddTarget(new Vector3(5f, 0f, 20f), 1f, 1);

            game.Step(_shot, _step);
            for (var i = 0; i < 60; i++)
            {
                game.Step(InputFrame.None, _step);
            }

            Assert.That(target.IsAlive, Is.True);
        }

        [Test]
        public void AShotRunsOutAtItsRange()
        {
            var game = NewGame(new Spec(shotSpeed: 60f, shotRange: 30f));

            game.Step(_shot, _step);
            for (var i = 0; i < 28; i++)
            {
                game.Step(InputFrame.None, _step);
            }

            Assert.That(game.Shots, Has.Count.EqualTo(1));

            for (var i = 0; i < 3; i++)
            {
                game.Step(InputFrame.None, _step);
            }

            Assert.That(game.Shots, Is.Empty);
        }

        [Test]
        public void ATapMarksNothingAndFiresNoHomingShot()
        {
            var game = NewGame(new Spec(lockOnDelay: 0.2f));
            var target = game.AddTarget(new Vector3(0f, 0f, 60f), 0.5f, 10);
            var fired = new List<Shot>();
            game.ShotFired += fired.Add;

            for (var i = 0; i < 6; i++)
            {
                game.Step(_shot, _step);
            }

            game.Step(InputFrame.None, _step);

            Assert.That(target.IsMarked, Is.False);
            Assert.That(fired.ConvertAll(s => s.Kind), Is.EqualTo(new[] { ShotKind.Straight }));
        }

        [Test]
        public void MarkingStartsOnceShotIsHeldForTheDelay()
        {
            // 2 進で割り切れる秒数にして、足し合わせの丸めで境目の歩がずれないようにする。
            const float step = 0.0625f;
            var game = NewGame(new Spec(lockOnDelay: 0.25f));
            var target = game.AddTarget(new Vector3(0f, 0f, 60f), 0.5f, 10);

            game.Step(_shot, step);
            for (var i = 0; i < 3; i++)
            {
                game.Step(_shot, step);
            }

            Assert.That(target.IsMarked, Is.False, "3 steps after the press is under 0.25 s");

            game.Step(_shot, step);
            Assert.That(target.IsMarked, Is.True, "4 steps after the press is 0.25 s");
        }

        [Test]
        public void HoldingShotMarksTargetsUnderTheAim()
        {
            var game = NewGame(_noDelay);
            var under = game.AddTarget(new Vector3(0.5f, 0f, 25f), 0.5f, 10);
            var aside = game.AddTarget(new Vector3(10f, 0f, 25f), 0.5f, 10);
            var behind = game.AddTarget(new Vector3(0f, 0f, -5f), 0.5f, 10);
            var marked = new List<Target>();
            game.TargetMarked += marked.Add;

            game.Step(_shot, _step);

            Assert.That(marked, Is.EqualTo(new[] { under }));
            Assert.That(under.IsMarked, Is.True);
            Assert.That(aside.IsMarked, Is.False);
            Assert.That(behind.IsMarked, Is.False);
        }

        [Test]
        public void MovingWhileHoldingSweepsTheAimOverMoreTargets()
        {
            var game = NewGame(_noDelay);
            var left = game.AddTarget(new Vector3(-6f, 0f, 40f), 0.5f, 10);
            var right = game.AddTarget(new Vector3(6f, 0f, 40f), 0.5f, 10);

            // 1 s で道筋を 10 進み、自機は左の端 (-6) に着く。照準は自機と一緒に動くので、照準の線は x = -6 を通る。
            game.Step(new InputFrame(new Vector2(-1f, 0f), Vector2.Zero, true, false, false, false), 1f);
            Assert.That(game.Marked, Is.EqualTo(new[] { left }));

            game.Step(new InputFrame(new Vector2(1f, 0f), Vector2.Zero, true, false, false, false), 2f);
            Assert.That(game.Marked, Is.EqualTo(new[] { left, right }));
        }

        [Test]
        public void TheAimInputAloneSweepsTheAim()
        {
            var game = NewGame(new Spec(lockOnDelay: 0f, aimDistance: 30f, aimSpeed: 16f, aimHalfWidth: 8f));
            // 1 s で道筋を 10 進み、照準は自機の右 8 (上限) の 30 先、(8, 0, 40) に着く。
            var target = game.AddTarget(new Vector3(8f, 0f, 40f), 0.5f, 10);

            game.Step(new InputFrame(Vector2.Zero, new Vector2(1f, 0f), true, false, false, false), 1f);

            Assert.That(game.Ship.Offset, Is.EqualTo(Vector2.Zero));
            Assert.That(target.IsMarked, Is.True);
        }

        [Test]
        public void ReleasingShotFiresAHomingShotAtEachMarkedTarget()
        {
            var game = NewGame(_noDelay);
            var targets = new[]
            {
                game.AddTarget(new Vector3(0f, 0f, 20f), 0.5f, 2),
                game.AddTarget(new Vector3(1f, 0f, 30f), 0.5f, 2),
                game.AddTarget(new Vector3(-1f, 0f, 40f), 0.5f, 2),
            };
            var homing = new List<Shot>();
            game.ShotFired += shot =>
            {
                if (shot.Kind == ShotKind.Homing)
                {
                    homing.Add(shot);
                }
            };

            game.Step(_shot, _step);
            Assert.That(game.Marked, Is.EqualTo(targets));

            game.Step(InputFrame.None, _step);

            Assert.That(homing.ConvertAll(s => s.Target), Is.EqualTo(targets));
            Assert.That(game.Marked, Is.Empty);
            Assert.That(Array.TrueForAll(targets, t => !t.IsMarked), Is.True);

            for (var i = 0; i < 120 && game.Targets.Count > 0; i++)
            {
                game.Step(InputFrame.None, _step);
            }

            Assert.That(game.Targets, Is.Empty, "every marked target is reached");
        }

        [Test]
        public void ReleasingWithNothingMarkedFiresNoHomingShot()
        {
            var game = NewGame(Spec.Default);
            var fired = new List<Shot>();
            game.ShotFired += fired.Add;

            game.Step(_shot, _step);
            game.Step(InputFrame.None, _step);

            Assert.That(fired.ConvertAll(s => s.Kind), Is.EqualTo(new[] { ShotKind.Straight }));
        }

        [Test]
        public void ACarriedRollPressRollsThoughTheButtonIsUpByTheStep()
        {
            var game = NewGame(Spec.Default);

            game.Step(InputFrame.None.WithPresses(InputFrame.RollPress), _step);

            Assert.That(game.IsRolling, Is.True, "the roll was pressed and let go between two steps");
        }

        [Test]
        public void ACarriedShotTapFiresThoughTheButtonIsUpByTheStep()
        {
            var game = NewGame(Spec.Default);
            var fired = new List<Shot>();
            game.ShotFired += fired.Add;

            game.Step(InputFrame.None.WithPresses(InputFrame.ShotPress | InputFrame.ShotRelease), _step);
            game.Step(InputFrame.None, _step);

            Assert.That(fired.ConvertAll(s => s.Kind), Is.EqualTo(new[] { ShotKind.Straight }));
        }

        [Test]
        public void LettingGoAndPressingAgainBetweenStepsFiresAtTheMarks()
        {
            var game = NewGame(_noDelay);
            var target = game.AddTarget(new Vector3(0f, 0f, 20f), 0.5f, 10);
            var homing = new List<Shot>();
            game.ShotFired += shot =>
            {
                if (shot.Kind == ShotKind.Homing)
                {
                    homing.Add(shot);
                }
            };

            game.Step(_shot, _step);
            Assert.That(game.Marked, Is.EqualTo(new[] { target }));

            game.Step(_shot.WithPresses(InputFrame.ShotRelease | InputFrame.ShotPress), _step);

            Assert.That(homing.ConvertAll(s => s.Target), Is.EqualTo(new[] { target }), "the marks of the first hold are fired when it is let go");
        }

        [Test]
        public void AHeldButtonWithNoPressesStillReadsAsOnePress()
        {
            var game = NewGame(Spec.Default);

            game.Step(_roll, _step);
            Assert.That(game.IsRolling, Is.True, "a frame built from held buttons alone still starts the roll");
        }

        [Test]
        public void PressesKeepOnlyTheirOwnBitsAndSurviveTheAim()
        {
            var frame = new InputFrame(new Vector2(1f, 0f), new Vector2(0f, 1f), true, false, false, false, InputFrame.ShotPress | 64);

            Assert.That(frame.Presses, Is.EqualTo(InputFrame.ShotPress));
            Assert.That(frame.ShotPressed && !frame.ShotReleased && !frame.RollPressed, Is.True);

            var aimless = frame.WithAim(Vector2.Zero);

            Assert.That(aimless.Aim, Is.EqualTo(Vector2.Zero));
            Assert.That(aimless.Presses, Is.EqualTo(InputFrame.ShotPress));
            Assert.That(aimless.Move, Is.EqualTo(new Vector2(1f, 0f)));
            Assert.That(aimless.Shot, Is.True);
        }

        [Test]
        public void AHomingShotFollowsAMovingTarget()
        {
            var game = NewGame(_noDelay);
            var target = game.AddTarget(new Vector3(0f, 0f, 30f), 0.5f, 2);

            game.Step(_shot, _step);
            target.MoveTo(new Vector3(0f, 0f, 60f));
            game.Step(InputFrame.None, _step);
            target.MoveTo(new Vector3(8f, 4f, 60f));

            for (var i = 0; i < 180 && target.IsAlive; i++)
            {
                game.Step(InputFrame.None, _step);
            }

            Assert.That(target.IsAlive, Is.False);
        }

        [Test]
        public void ARemovedTargetLosesItsMark()
        {
            var game = NewGame(_noDelay);
            var target = game.AddTarget(new Vector3(0f, 0f, 25f), 0.5f, 10);
            game.Step(_shot, _step);

            Assert.That(game.RemoveTarget(target), Is.True);

            Assert.That(target.IsMarked, Is.False);
            Assert.That(game.Marked, Is.Empty);
            Assert.That(game.RemoveTarget(target), Is.False);
        }

        [Test]
        public void AnEnemyShotDuringARollIsDeflectedWithoutDamage()
        {
            var game = NewGame(Spec.Default);
            var deflected = new List<EnemyShot>();
            var hits = 0;
            game.EnemyShotDeflected += deflected.Add;
            game.PlayerHit += _ => hits++;

            game.Step(_roll, _step);
            Assert.That(game.IsRolling, Is.True);
            var shot = game.FireEnemyShot(game.ShipPosition + new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, -30f), 0.3f, 3, 5f);

            game.Step(_roll, _step);

            Assert.That(game.EnemyShots, Is.Empty, "the deflected shot is gone");
            Assert.That(deflected, Is.EqualTo(new[] { shot }));
            Assert.That(hits, Is.EqualTo(0));
            Assert.That(game.Ship.Health.Current, Is.EqualTo(Spec.Default.Health));
        }

        [Test]
        public void AnEnemyShotWithoutARollTakesHealth()
        {
            var game = NewGame(Spec.Default);
            var hits = new List<EnemyShot>();
            game.PlayerHit += hits.Add;

            game.Step(InputFrame.None, _step);
            var shot = game.FireEnemyShot(game.ShipPosition + new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, -30f), 0.3f, 3, 5f);
            game.Step(InputFrame.None, _step);

            Assert.That(hits, Is.EqualTo(new[] { shot }));
            Assert.That(game.EnemyShots, Is.Empty);
            Assert.That(game.Ship.Health.Current, Is.EqualTo(Spec.Default.Health - 3));
        }

        [Test]
        public void AnEnemyShotThatPassesTheMovingShipInOneStepStillHits()
        {
            var game = NewGame(Spec.Default);
            var hits = new List<EnemyShot>();
            game.PlayerHit += hits.Add;

            // 1 歩目の終わりで弾は自機の手前 2 に残り、2 歩目の頭の弾は、2 歩目の終わりの自機より当たりの距離以上後ろにいる。
            // 弾の線分を終わりの自機 1 点と比べると外れ、自機の動きを引いて比べると当たる。
            var shot = game.FireEnemyShot(game.ShipPosition + new Vector3(0f, 0f, 22f), new Vector3(0f, 0f, -30f), 0.3f, 3, 5f);
            game.Step(InputFrame.None, 0.5f);
            Assert.That(hits, Is.Empty);

            game.Step(InputFrame.None, 0.5f);

            Assert.That(hits, Is.EqualTo(new[] { shot }));
            Assert.That(game.Ship.Health.Current, Is.EqualTo(Spec.Default.Health - 3));
        }

        [Test]
        public void TheRollEndsAndShotsHitAgain()
        {
            var spec = new Spec(rollSeconds: 0.5f);
            var game = NewGame(spec);
            game.Step(_roll, _step);

            for (var i = 0; i < 31; i++)
            {
                game.Step(InputFrame.None, _step);
            }

            Assert.That(game.IsRolling, Is.False);
            game.FireEnemyShot(game.ShipPosition + new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, -30f), 0.3f, 1, 5f);
            game.Step(InputFrame.None, _step);
            Assert.That(game.Ship.Health.Current, Is.EqualTo(spec.Health - 1));
        }

        [Test]
        public void LosingAllHealthLosesTheGame()
        {
            var game = NewGame(new Spec(health: 1));
            game.Step(InputFrame.None, _step);
            game.FireEnemyShot(game.ShipPosition + new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, -30f), 0.3f, 1, 5f);

            game.Step(InputFrame.None, _step);

            Assert.That(game.Outcome, Is.EqualTo(Outcome.Lost));
            var distance = game.Runner.Distance;
            game.Step(InputFrame.None, _step);
            Assert.That(game.Runner.Distance, Is.EqualTo(distance), "a decided game does not move on");
        }

        [Test]
        public void ReachingTheEndOfThePathWinsTheGame()
        {
            var game = new Game(Spec.Default, RailPathTests.Straight(20f, 10f, 10f));

            for (var i = 0; i < 19; i++)
            {
                game.Step(InputFrame.None, 0.1f);
            }

            Assert.That(game.Outcome, Is.EqualTo(Outcome.None));

            game.Step(InputFrame.None, 0.1f);
            game.Step(InputFrame.None, 0.1f);
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Won));
        }

        [Test]
        public void BoostingAndBrakingChangeHowFarTheGameMoves()
        {
            var boost = new InputFrame(Vector2.Zero, Vector2.Zero, false, false, true, false);
            var brake = new InputFrame(Vector2.Zero, Vector2.Zero, false, false, false, true);
            var spec = new Spec(boostScale: 2f, brakeScale: 0.5f, gaugeMax: 1f, gaugeDrainPerSecond: 0.5f);

            var boosted = NewGame(spec);
            var braked = NewGame(spec);
            var plain = NewGame(spec);
            for (var i = 0; i < 10; i++)
            {
                boosted.Step(boost, 0.1f);
                braked.Step(brake, 0.1f);
                plain.Step(InputFrame.None, 0.1f);
            }

            Assert.That(plain.Runner.Distance, Is.EqualTo(10f).Within(1e-3f));
            Assert.That(boosted.Runner.Distance, Is.EqualTo(20f).Within(1e-3f));
            Assert.That(braked.Runner.Distance, Is.EqualTo(5f).Within(1e-3f));
            Assert.That(boosted.Gauge.Current, Is.EqualTo(0.5f).Within(1e-4f));
        }

        [Test]
        public void TheGaugeStartsFull()
        {
            var game = NewGame(_gauge);

            Assert.That(game.Gauge.Current, Is.EqualTo(1f));
            Assert.That(game.Gauge.Spec, Is.SameAs(_gauge.Gauge));
            Assert.That(game.SpeedChange, Is.EqualTo(SpeedChange.None));
            Assert.That(game.SpeedScale, Is.EqualTo(1f));
        }

        [Test]
        public void BoostingAndBrakingDrainTheSameGauge()
        {
            var game = NewGame(_gauge);

            game.Step(_boost, 1f);
            Assert.That(game.Gauge.Current, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(game.SpeedChange, Is.EqualTo(SpeedChange.Boost));
            Assert.That(game.SpeedScale, Is.EqualTo(2f));

            game.Step(_brake, 1f);
            Assert.That(game.Gauge.Current, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(game.SpeedChange, Is.EqualTo(SpeedChange.Brake));
            Assert.That(game.SpeedScale, Is.EqualTo(0.5f));
            Assert.That(game.Runner.Distance, Is.EqualTo(25f).Within(1e-3f));
        }

        [Test]
        public void AnEmptyGaugeWaitsUntilItRecovers()
        {
            var game = NewGame(_gauge);
            game.Step(_boost, 2f);
            Assert.That(game.Gauge.IsDepleted, Is.True);

            // 押したままでも空の間は戻り、gaugeRecover (0.25) に着いた次の歩から使える。
            game.Step(_boost, 0.5f);
            Assert.That(game.SpeedChange, Is.EqualTo(SpeedChange.None));
            Assert.That(game.Gauge.Current, Is.EqualTo(0.125f).Within(1e-5f));

            game.Step(_boost, 0.5f);
            Assert.That(game.SpeedChange, Is.EqualTo(SpeedChange.None));
            Assert.That(game.Gauge.Current, Is.EqualTo(0.25f).Within(1e-5f));

            game.Step(_boost, 0.5f);
            Assert.That(game.SpeedChange, Is.EqualTo(SpeedChange.Boost));
            Assert.That(game.SpeedScale, Is.EqualTo(2f));
        }

        [Test]
        public void TheGaugeRefillsWhileNotUsedUpToItsMax()
        {
            var game = NewGame(_gauge);
            game.Step(_boost, 2f);

            game.Step(InputFrame.None, 2f);
            Assert.That(game.Gauge.Current, Is.EqualTo(0.5f).Within(1e-5f));

            game.Step(InputFrame.None, 10f);
            Assert.That(game.Gauge.Current, Is.EqualTo(1f));
        }

        [Test]
        public void HoldingBothUsesNeither()
        {
            var game = NewGame(_gauge);
            game.Step(_boost, 1f);

            game.Step(new InputFrame(Vector2.Zero, Vector2.Zero, false, false, true, true), 1f);

            Assert.That(game.SpeedChange, Is.EqualTo(SpeedChange.None));
            Assert.That(game.SpeedScale, Is.EqualTo(1f));
            Assert.That(game.Gauge.Current, Is.EqualTo(0.75f).Within(1e-5f));
        }

        [Test]
        public void ANewRollWaitsForTheRollAndItsCooldown()
        {
            var game = NewGame(new Spec(rollSeconds: 0.5f, rollCooldownSeconds: 0.25f));
            var press = InputFrame.None.WithPresses(InputFrame.RollPress);

            game.Step(press, 0.25f);
            Assert.That(game.IsRolling, Is.True);
            Assert.That(game.Roll.Spec, Is.SameAs(game.Spec.Roll));

            game.Step(InputFrame.None, 0.25f);
            Assert.That(game.IsRolling, Is.True, "0.25 s into a 0.5 s roll");

            game.Step(press, 0.25f);
            Assert.That(game.IsRolling, Is.False, "the roll is over and the cooldown has not passed");

            game.Step(press, 0.25f);
            Assert.That(game.IsRolling, Is.True, "0.5 s of roll and 0.25 s of cooldown have passed");
        }

        [Test]
        public void AShotHitsTheNearerOfTwoTargetsItPassesInOneStep()
        {
            var game = NewGame(Spec.Default);
            var far = game.AddTarget(new Vector3(0f, 0f, 40f), 1f, 1);
            var near = game.AddTarget(new Vector3(0f, 0f, 20f), 1f, 1);
            var destroyed = new List<Target>();
            game.TargetDestroyed += destroyed.Add;

            // 0.5 s の歩で弾は 60 進み、どちらの的も 1 歩で越える。
            game.Step(_shot, 0.5f);

            Assert.That(destroyed, Is.EqualTo(new[] { near }));
            Assert.That(far.IsAlive, Is.True);
            Assert.That(game.Shots, Is.Empty);
        }

        [Test]
        public void AShotHitsWithinTheSumOfTheRadii()
        {
            var game = NewGame(new Spec(shotRadius: 0.4f));
            var inside = game.AddTarget(new Vector3(1.3f, 0f, 30f), 1f, 1);
            var outside = game.AddTarget(new Vector3(-1.5f, 0f, 20f), 1f, 1);

            game.Step(_shot, 0.5f);

            Assert.That(inside.IsAlive, Is.False, "1.3 from the line is inside 0.4 + 1");
            Assert.That(outside.IsAlive, Is.True, "1.5 from the line is outside 0.4 + 1");
        }

        [Test]
        public void AShotLosesHealthFromTheTarget()
        {
            var game = NewGame(new Spec(shotDamage: 2));
            var target = game.AddTarget(new Vector3(0f, 0f, 20f), 1f, 5);

            game.Step(_shot, 0.5f);

            Assert.That(target.Health.Max, Is.EqualTo(5));
            Assert.That(target.Health.Current, Is.EqualTo(3));
            Assert.That(target.IsAlive, Is.True);
            Assert.That(game.Targets, Has.Member(target));
        }

        [Test]
        public void AnEnemyShotPassingBesideTheShipMissesOutsideTheReach()
        {
            var game = NewGame(Spec.Default);
            var hits = 0;
            game.PlayerHit += _ => hits++;

            // 当たりの距離は自機の 0.8 と弾の 0.3 を足した 1.1。
            game.FireEnemyShot(game.ShipPosition + new Vector3(1.2f, 0f, 1f), new Vector3(0f, 0f, -30f), 0.3f, 1, 5f);
            game.Step(InputFrame.None, _step);
            Assert.That(hits, Is.EqualTo(0));

            game.FireEnemyShot(game.ShipPosition + new Vector3(1f, 0f, 1f), new Vector3(0f, 0f, -30f), 0.3f, 1, 5f);
            game.Step(InputFrame.None, _step);
            Assert.That(hits, Is.EqualTo(1));
            Assert.That(game.Ship.Health.Current, Is.EqualTo(Spec.Default.Health - 1));
        }

        [Test]
        public void AStillEnemyShotStaysUntilItsSecondsRunOut()
        {
            var game = NewGame(Spec.Default);
            var shot = game.FireEnemyShot(new Vector3(0f, 0f, 500f), Vector3.Zero, 0.5f, 1, 0.25f);

            Assert.That(shot.Projectile.Kind, Is.EqualTo(ShotKind.Placed));
            for (var i = 0; i < 3; i++)
            {
                game.Step(InputFrame.None, 0.0625f);
            }

            Assert.That(game.EnemyShots, Is.EqualTo(new[] { shot }));
            Assert.That(shot.Position, Is.EqualTo(new Vector3(0f, 0f, 500f)));
            Assert.That(shot.SecondsLeft, Is.EqualTo(0.0625f));

            game.Step(InputFrame.None, 0.0625f);
            Assert.That(game.EnemyShots, Is.Empty);
        }

        [Test]
        public void AStillEnemyShotHitsTheShipThatFliesIntoIt()
        {
            var game = NewGame(Spec.Default);
            var hits = 0;
            game.PlayerHit += _ => hits++;

            game.FireEnemyShot(game.ShipPosition + new Vector3(0f, 0f, 3f), Vector3.Zero, 0.3f, 2, 5f);
            game.Step(InputFrame.None, 0.5f);

            Assert.That(hits, Is.EqualTo(1));
            Assert.That(game.Ship.Health.Current, Is.EqualTo(Spec.Default.Health - 2));
        }

        [Test]
        public void TheShipStaysInsideItsRectangleWhileFlying()
        {
            var spec = new Spec(areaHalfWidth: 6f, areaHalfHeight: 4f);
            var game = NewGame(spec);
            var upRight = new InputFrame(new Vector2(1f, 1f), Vector2.Zero, false, false, false, false);

            for (var i = 0; i < 300; i++)
            {
                game.Step(upRight, _step);
            }

            Assert.That(game.Ship.Offset.X, Is.LessThanOrEqualTo(6f));
            Assert.That(game.Ship.Offset.Y, Is.LessThanOrEqualTo(4f));
            Assert.That(game.Ship.Offset.X, Is.EqualTo(6f));
            Assert.That(game.Ship.Offset.Y, Is.EqualTo(4f));
        }

        [Test]
        public void ABrokenStepIsRefused()
        {
            var game = NewGame(Spec.Default);

            Assert.Throws<ArgumentOutOfRangeException>(() => game.Step(InputFrame.None, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => game.Step(InputFrame.None, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => game.FireEnemyShot(Vector3.Zero, Vector3.UnitZ, -1f, 1, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => game.AddTarget(Vector3.Zero, 1f, 0));
        }

        private static readonly Vector3[] _longPoints = { Vector3.Zero, new Vector3(0f, 0f, 1000f) };
        private static readonly float[] _longSpeeds = { 10f };

        public static Game NewGame(Spec spec)
        {
            return new Game(spec, new RailPath("long", _longPoints, _longSpeeds));
        }
    }
}
