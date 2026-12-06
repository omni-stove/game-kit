using System.Collections.Generic;
using System.Numerics;
using GameKit.World;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shooter.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CharacterMotorGroundSnapTests
    {
        private const float _tick = 1f / 60f;
        private const int _settleTicks = 30;
        private const int _walkTicks = 90;

        private static readonly StanceGeometry _stance = new StanceGeometry(2f, 0f, 0.6f, 1.2f, 0.5f);

        [Test]
        public void WalkingOffAStepWithinTheStepOffsetStaysGroundedOnEveryTick()
        {
            // 中央の床の上面が y = 0、両側の低い床の上面が y = -0.2 (stepOffset 0.3 以下)。向きによらず段を降りる。
            var simulation = NewSimulation(0.2f);
            var state = new CharacterMotorState(simulation.SpawnPosition, Vector3.Zero, false, false);
            for (var i = 0; i < _settleTicks; i++)
            {
                state = simulation.Step(state, Input(Vector2.Zero));
            }

            Assert.That(state.IsGrounded, Is.True);
            for (var i = 0; i < _walkTicks; i++)
            {
                state = simulation.Step(state, Input(new Vector2(0f, 1f)));
                Assert.That(state.IsGrounded, Is.True, "tick " + i);
            }

            Assert.That(state.Position.Y, Is.LessThan(0.9f), "the body should have come down to the lower floor");
        }

        [Test]
        public void WalkingOffACliffHigherThanTheStepOffsetStillFalls()
        {
            var simulation = NewSimulation(2f);
            var state = new CharacterMotorState(simulation.SpawnPosition, Vector3.Zero, false, false);
            for (var i = 0; i < _settleTicks; i++)
            {
                state = simulation.Step(state, Input(Vector2.Zero));
            }

            var leftTheGround = false;
            for (var i = 0; i < _walkTicks && !leftTheGround; i++)
            {
                state = simulation.Step(state, Input(new Vector2(0f, 1f)));
                leftTheGround = !state.IsGrounded;
            }

            Assert.That(leftTheGround, Is.True);
        }

        [Test]
        public void ACliffEdgeCornerIsNotFootingForTheSnap()
        {
            // 体の中心が縁 (z = 1) から 0.4 先に出て、細くした球は上の床の角に届く。真下の床は 2 下なので戻さない。
            var body = NewBody(2f);
            var start = new Vector3(0f, 0.98f, 1.4f);
            body.Place(start, false);

            Assert.That(body.SnapToGround(true, PlayerMotor.GroundedVerticalSpeed), Is.False);
            Assert.That(body.Position, Is.EqualTo(start));
        }

        [Test]
        public void AStepEdgeCornerWithTheLowerFloorWithinReachIsFootingForTheSnap()
        {
            var body = NewBody(0.2f);
            body.Place(new Vector3(0f, 0.98f, 1.4f), false);

            Assert.That(body.SnapToGround(true, PlayerMotor.GroundedVerticalSpeed), Is.True);
            Assert.That(body.Position.Y, Is.LessThan(0.98f));
        }

        private static CharacterMotorSimulation NewSimulation(float drop)
        {
            return new CharacterMotorSimulation(NewBody(drop), new PlayerMotor(MotorSpec.Default), _tick, -50f)
            {
                SpawnPosition = new Vector3(0f, 1.2f, 0f),
            };
        }

        private static CharacterBody NewBody(float drop)
        {
            var colliders = new List<WorldCollider>
            {
                WorldCollider.Box(
                    1, 0, WorldCollider.StaticGroup, new Vector3(0f, -0.25f, 0f), new Vector3(4f, 0.25f, 1f), Quaternion.Identity),
                WorldCollider.Box(
                    2, 0, WorldCollider.StaticGroup, new Vector3(0f, -drop - 0.25f, 0f), new Vector3(4f, 0.25f, 40f), Quaternion.Identity),
            };
            return new CharacterBody(new BvhWorldCollision(new WorldMap(colliders)), CapsuleMoverSpec.Default, _stance);
        }

        private static CharacterMotorInput Input(Vector2 move)
        {
            return new CharacterMotorInput(move, 0f, false, false, false, false, false, false, false, false);
        }
    }
}
