using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.World;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    public sealed class CharacterMotorLungeTests
    {
        private const float _tick = 1f / 60f;
        private const int _settleTicks = 30;

        private static readonly StanceGeometry _stance = new StanceGeometry(2f, 0f, 0.6f, 1.2f, 0.5f);
        private static readonly Vector3 _start = new Vector3(0f, 1.2f, 0f);

        // 0.2 秒で 0.6m 踏み込む (秒速 3m)。0.2 秒は 1/60 秒の 12 tick ちょうど。
        private static readonly MeleeSpec _spec = new MeleeSpec(50, 2f, 90f, 0.5f, 0.4f, 0.2f, 0.6f);

        private readonly List<WorldCollider> _colliders = new List<WorldCollider>();

        [SetUp]
        public void SetUp()
        {
            _colliders.Clear();
            AddBox(new Vector3(0f, -1f, 0f), new Vector3(50f, 1f, 50f));
        }

        [Test]
        public void StartingALungeHeadsAlongTheYawAtTheSpecsSpeedUntilTheImpact()
        {
            var lunge = CharacterLungeState.Start(MathF.PI / 2f, _spec);

            Assert.That(lunge.IsLunging, Is.True);
            Assert.That(lunge.Velocity.X, Is.EqualTo(3f).Within(1e-5f));
            Assert.That(lunge.Velocity.Y, Is.EqualTo(0f));
            Assert.That(lunge.Velocity.Z, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(lunge.SecondsLeft, Is.EqualTo(0.2f));
        }

        [Test]
        public void ASwingWithoutALungeStartsNone()
        {
            var still = new MeleeSpec(50, 2f, 90f, 0.5f, 0.4f, 0f, 0f);

            Assert.That(CharacterLungeState.Start(0f, still), Is.EqualTo(CharacterLungeState.None));
            Assert.Throws<ArgumentNullException>(() => CharacterLungeState.Start(0f, null));
        }

        [Test]
        public void ResumingRejectsALungeThatIsNotHorizontalOrHasNoTimeLeft()
        {
            Assert.That(CharacterLungeState.Resume(new Vector3(1f, 0f, 2f), 0.1f).SecondsLeft, Is.EqualTo(0.1f));
            Assert.Throws<ArgumentException>(() => CharacterLungeState.Resume(new Vector3(1f, 1f, 0f), 0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => CharacterLungeState.Resume(Vector3.UnitX, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => CharacterLungeState.Resume(Vector3.UnitX, float.PositiveInfinity));
        }

        [Test]
        public void TheInputsLungeStartsAfterThatStepAndCoversTheDistanceByTheImpact()
        {
            var simulation = NewSimulation();
            var state = Settle(simulation);
            var start = state.Position;

            state = simulation.Step(state, Input().WithLunge(CharacterLungeState.Start(0f, _spec)));

            Assert.That(state.IsLunging, Is.True);
            Assert.That(state.Position.Z, Is.EqualTo(start.Z).Within(1e-4f), "it moves from the next step");

            for (var i = 0; i < 12; i++)
            {
                state = simulation.Step(state, Input());
            }

            Assert.That(state.IsLunging, Is.False);
            Assert.That(state.Position.Z - start.Z, Is.EqualTo(0.6f).Within(1e-3f));
            Assert.That(state.Position.X, Is.EqualTo(start.X).Within(1e-4f));
            Assert.That(state.Velocity.X, Is.EqualTo(0f));
            Assert.That(state.Velocity.Z, Is.EqualTo(0f), "the lunge's speed does not carry into the walk after it");
            Assert.That(state.IsGrounded, Is.True);
        }

        [Test]
        public void ASwingStartedInTheAirDoesNotLungeAndKeepsFallingWithItsJump()
        {
            var simulation = NewSimulation();
            var jump = new Vector3(2f, 0f, 0f);
            var state = new CharacterMotorState(new Vector3(0f, 6f, 0f), jump, false, false);

            state = simulation.Step(state, Input().WithLunge(CharacterLungeState.Start(0f, _spec)));
            var startY = state.Position.Y;
            var fall = state.Velocity.Y;
            for (var i = 0; i < 12; i++)
            {
                state = simulation.Step(state, Input());
            }

            Assert.That(state.IsLunging, Is.False, "an airborne swing does not lunge");
            Assert.That(state.Velocity.Z, Is.EqualTo(0f).Within(1e-4f), "it does not slide along the swing's yaw");
            Assert.That(state.Velocity.X, Is.GreaterThan(0f), "the jump's momentum carries on");
            Assert.That(state.Velocity.Y, Is.LessThan(fall - 1f), "gravity keeps building up");
            Assert.That(state.Position.Y, Is.LessThan(startY - 0.1f), "it does not hang in the air");
        }

        [Test]
        public void ALungeThatRunsOffALedgeKeepsItsMomentumAsItFalls()
        {
            // 床の縁は z = 0.3。0.2 秒で 1.8m 踏み込むので、踏み込み終える前に縁を越えて宙に出る
            _colliders.Clear();
            AddBox(new Vector3(0f, -1f, -49.7f), new Vector3(50f, 1f, 50f));
            var spec = new MeleeSpec(50, 2f, 90f, 0.5f, 0.4f, 0.2f, 1.8f);
            var simulation = NewSimulation();
            var state = simulation.Step(Settle(simulation), Input().WithLunge(CharacterLungeState.Start(0f, spec)));
            for (var i = 0; i < 12; i++)
            {
                state = simulation.Step(state, Input());
            }

            Assert.That(state.IsLunging, Is.False);
            Assert.That(state.IsGrounded, Is.False);
            Assert.That(state.Velocity.Z, Is.EqualTo(spec.LungeSpeed).Within(1e-3f), "it does not drop straight down off the ledge");
        }

        [Test]
        public void ALungeThatEndsBetweenTicksStopsAtItsDistance()
        {
            // 0.21 秒は 1/60 秒の tick で割り切れないので、最後の tick は残りの分だけ進む
            var spec = new MeleeSpec(50, 2f, 90f, 0.5f, 0.4f, 0.21f, 0.42f);
            var simulation = NewSimulation();
            var state = Settle(simulation);
            var start = state.Position;

            state = simulation.Step(state, Input().WithLunge(CharacterLungeState.Start(0f, spec)));
            for (var i = 0; i < 20; i++)
            {
                state = simulation.Step(state, Input());
            }

            Assert.That(state.Position.Z - start.Z, Is.EqualTo(0.42f).Within(1e-3f));
        }

        [Test]
        public void TheLungeIgnoresTheWalkInput()
        {
            var simulation = NewSimulation();
            var state = Settle(simulation);
            var start = state.Position;

            state = simulation.Step(state, Input().WithLunge(CharacterLungeState.Start(0f, _spec)));
            for (var i = 0; i < 12; i++)
            {
                state = simulation.Step(state, Input(new Vector2(1f, 0f)));
            }

            Assert.That(state.Position.X, Is.EqualTo(start.X).Within(1e-4f));
            Assert.That(state.Position.Z - start.Z, Is.EqualTo(0.6f).Within(1e-3f));
        }

        [Test]
        public void AKnockbackOrBeingDownedDropsTheLunge()
        {
            var simulation = NewSimulation();
            var lunging = simulation.Step(Settle(simulation), Input().WithLunge(CharacterLungeState.Start(0f, _spec)));

            var launched = simulation.Step(CharacterMotorSimulation.Launch(lunging, new Vector3(0f, 5f, 0f)), Input());
            var downed = simulation.Step(lunging, new CharacterMotorInput(Vector2.Zero, 0f, false, false, false, true, false, false, false, false));

            Assert.That(launched.IsKnockedBack, Is.True);
            Assert.That(launched.IsLunging, Is.False);
            Assert.That(downed.IsLunging, Is.False);
        }

        [Test]
        public void AWallStopsTheLungeWithoutPassingThrough()
        {
            // 壁の面は z = 0.8。踏み込みの 0.6m を進み切る前に、半径 0.5m の体が面に触れて止まる
            AddBox(new Vector3(0f, 1f, 0.9f), new Vector3(5f, 2f, 0.1f));
            var simulation = NewSimulation();
            var state = simulation.Step(Settle(simulation), Input().WithLunge(CharacterLungeState.Start(0f, _spec)));
            for (var i = 0; i < 12; i++)
            {
                state = simulation.Step(state, Input());
            }

            Assert.That(state.Position.Z, Is.LessThanOrEqualTo(0.8f - 0.5f + 1e-3f), "the capsule's radius stays in front of the wall");
            Assert.That(state.Position.Z, Is.GreaterThan(0.2f), "it lunged up to the wall");
        }

        [Test]
        public void TheStateCarriesTheLungeThroughItsCopies()
        {
            var lunge = CharacterLungeState.Start(0f, _spec);
            var state = new CharacterMotorState(_start, Vector3.Zero, true, false).WithLunge(lunge);

            Assert.That(state.WithSlide(CharacterSlideState.None).Lunge, Is.EqualTo(lunge));
            Assert.That(state.WithParachute(CharacterParachuteState.None).Lunge, Is.EqualTo(lunge));
            Assert.That(state.WithParkour(CharacterParkourState.None).Lunge, Is.EqualTo(lunge));
            Assert.That(state.IsFinite, Is.True);
            Assert.That(state, Is.Not.EqualTo(state.WithLunge(CharacterLungeState.None)));
        }

        [Test]
        public void APredictionThatDisagreesOnLungingIsAlwaysRewound()
        {
            var still = new CharacterMotorState(_start, Vector3.Zero, true, false);
            var lunging = still.WithLunge(CharacterLungeState.Start(0f, _spec));

            Assert.That(CharacterMotorState.PositionError(still, lunging), Is.EqualTo(CharacterMotorState.StanceMismatchError));
            Assert.That(CharacterMotorState.PositionError(lunging, lunging), Is.EqualTo(0f));
        }

        [Test]
        public void TheInputKeepsItsLungeThroughItsCopies()
        {
            var lunge = CharacterLungeState.Start(0f, _spec);
            var input = Input().WithLunge(lunge);

            Assert.That(input.With(cover: true).Lunge, Is.EqualTo(lunge));
            Assert.That(input.WithLean(1).Lunge, Is.EqualTo(lunge));
            Assert.That(Input().Lunge, Is.EqualTo(CharacterLungeState.None));
        }

        private static CharacterMotorInput Input(Vector2 move = default)
        {
            return new CharacterMotorInput(move, 0f, false, false, false, false, false, false, false, false);
        }

        private static CharacterMotorState Settle(CharacterMotorSimulation simulation)
        {
            var state = new CharacterMotorState(_start, Vector3.Zero, false, false);
            for (var i = 0; i < _settleTicks; i++)
            {
                state = simulation.Step(state, Input());
            }

            Assert.That(state.IsGrounded, Is.True, "the body should stand on the floor before the test");
            return state;
        }

        private CharacterMotorSimulation NewSimulation()
        {
            var world = new BvhWorldCollision(new WorldMap(_colliders));
            var body = new CharacterBody(world, CapsuleMoverSpec.Default, _stance);
            return new CharacterMotorSimulation(body, new PlayerMotor(MotorSpec.Default), _tick, -50f) { SpawnPosition = _start };
        }

        private void AddBox(Vector3 center, Vector3 halfExtents)
        {
            _colliders.Add(WorldCollider.Box(_colliders.Count + 1, 0, WorldCollider.StaticGroup, center, halfExtents, Quaternion.Identity));
        }
    }
}
