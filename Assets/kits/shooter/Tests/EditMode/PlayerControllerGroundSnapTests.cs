using System.Collections.Generic;
using Shooter.Core;
using Shooter.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    public sealed class PlayerControllerGroundSnapTests
    {
        private const float _tickSeconds = 1f / 60f;
        private const int _settleTicks = 30;
        private const int _maxTicks = 600;

        // CharacterController の stepOffset の既定 (0.3) より低い段。既定のダッシュ (8 m/s) で 1 tick に 0.13 m 進み、2 tick ほどで段の縁を越える。
        private const int _stepCount = 8;
        private const float _stepRise = 0.2f;
        private const float _stepRun = 0.3f;

        private const float _cliffDrop = 2f;

        private readonly List<GameObject> _blocks = new List<GameObject>();
        private GameObject _body;
        private CharacterController _characterController;
        private PlayerController _player;
        private InputAction _move;
        private InputAction _sprint;
        private InputAction _crouch;
        private InputAction _jump;

        private static float StairsEndZ => _stepCount * _stepRun;

        private static float StairsBottomY => -_stepCount * _stepRise;

        [SetUp]
        public void SetUp()
        {
            _body = new GameObject("Body");
            _characterController = _body.AddComponent<CharacterController>();
            _characterController.height = 2f;
            _characterController.radius = 0.5f;
            _characterController.center = Vector3.zero;
            _player = _body.AddComponent<PlayerController>();
            _move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            _sprint = new InputAction("Sprint", InputActionType.Button);
            _crouch = new InputAction("Crouch", InputActionType.Button);
            _jump = new InputAction("Jump", InputActionType.Button);

            var look = _body.AddComponent<FirstPersonLook>();
            _player.Initialize(_characterController, look, _move, _sprint, _crouch, _jump, MotorSpec.Default);
        }

        [TearDown]
        public void TearDown()
        {
            _move.Dispose();
            _sprint.Dispose();
            _crouch.Dispose();
            _jump.Dispose();
            Object.DestroyImmediate(_body);
            foreach (var block in _blocks)
            {
                Object.DestroyImmediate(block);
            }

            _blocks.Clear();
        }

        [Test]
        public void SprintingDownStairsStaysGroundedOnEveryTick()
        {
            BuildStairs();
            StandAtTheTop();

            var airborneTicks = 0;
            var snaps = 0;
            for (var i = 0; i < _maxTicks && _body.transform.position.z < StairsEndZ + 1f; i++)
            {
                _player.Tick(Vector2.up, true, false, false, _tickSeconds);
                if (!_player.IsGrounded)
                {
                    airborneTicks++;
                }

                if (_player.SnappedToGround)
                {
                    snaps++;
                }
            }

            Assert.That(_body.transform.position.z, Is.GreaterThanOrEqualTo(StairsEndZ + 1f), "the player never reached the bottom");
            Assert.That(airborneTicks, Is.EqualTo(0));
            Assert.That(snaps, Is.GreaterThan(0));
            Assert.That(FeetY(), Is.EqualTo(StairsBottomY).Within(0.1f));
        }

        [Test]
        public void VelocityKeepsTheSprintSpeedOnSnappedTicks()
        {
            BuildStairs();
            StandAtTheTop();

            var snaps = 0;
            for (var i = 0; i < _maxTicks && _body.transform.position.z < StairsEndZ + 1f; i++)
            {
                var before = _body.transform.position;
                _player.Tick(Vector2.up, true, false, false, _tickSeconds);
                if (!_player.SnappedToGround)
                {
                    continue;
                }

                snaps++;
                var velocity = _player.Velocity;
                var moved = (_body.transform.position - before) / _tickSeconds;
                Assert.That(new Vector2(velocity.x, velocity.z).magnitude, Is.EqualTo(MotorSpec.DefaultSprintSpeed).Within(0.5f));
                Assert.That(velocity.x, Is.EqualTo(moved.x).Within(1e-3f));
                Assert.That(velocity.y, Is.EqualTo(moved.y).Within(1e-3f));
                Assert.That(velocity.z, Is.EqualTo(moved.z).Within(1e-3f));
            }

            Assert.That(snaps, Is.GreaterThan(0));
        }

        [Test]
        public void VelocityFollowsAMoveAfterTheSnap()
        {
            BuildStairs();
            StandAtTheTop();
            for (var i = 0; i < _maxTicks && !_player.SnappedToGround; i++)
            {
                _player.Tick(Vector2.up, true, false, false, _tickSeconds);
            }

            Assert.That(_player.SnappedToGround, Is.True, "the player never snapped on the stairs");

            _characterController.Move(new Vector3(0.1f, 0f, 0f));

            // Equals で比べるのは、エディットモードの Time.deltaTime によっては CharacterController.velocity が NaN になり、== では同じ値でも一致しないため。
            Assert.That(_player.Velocity.Equals(_characterController.velocity), Is.True);
        }

        [Test]
        public void VelocityIsTheControllersWhenNotSnapped()
        {
            AddBlock(new Vector3(0f, -0.5f, 0f), new Vector3(20f, 1f, 20f));
            StandAtTheTop();

            _player.Tick(Vector2.up, true, false, false, _tickSeconds);

            Assert.That(_player.SnappedToGround, Is.False);
            // Equals で比べるのは、エディットモードの Time.deltaTime によっては CharacterController.velocity が NaN になり、== では同じ値でも一致しないため。
            Assert.That(_player.Velocity.Equals(_characterController.velocity), Is.True);
        }

        [Test]
        public void WalkingDownStairsStaysGroundedOnEveryTick()
        {
            BuildStairs();
            StandAtTheTop();

            var airborneTicks = 0;
            for (var i = 0; i < _maxTicks && _body.transform.position.z < StairsEndZ + 1f; i++)
            {
                _player.Tick(Vector2.up, false, false, false, _tickSeconds);
                if (!_player.IsGrounded)
                {
                    airborneTicks++;
                }
            }

            Assert.That(airborneTicks, Is.EqualTo(0));
        }

        [Test]
        public void JumpingOnStairsStillLeavesTheGround()
        {
            BuildStairs();
            StandAtTheTop();
            RunUntilOnTheStairs();

            _player.Tick(Vector2.up, true, false, true, _tickSeconds);

            Assert.That(_player.IsGrounded, Is.False);
            Assert.That(_player.SnappedToGround, Is.False);
            Assert.That(_player.Motor.Velocity.Y, Is.GreaterThan(0f));
        }

        [Test]
        public void RunningOffACliffFalls()
        {
            AddBlock(new Vector3(0f, -0.5f, -5f), new Vector3(20f, 1f, 10f));
            AddBlock(new Vector3(0f, -_cliffDrop - 0.5f, 10f), new Vector3(20f, 1f, 20f));
            StandAtTheTop();

            var leftTheGround = false;
            for (var i = 0; i < _maxTicks && _body.transform.position.z < 1f; i++)
            {
                _player.Tick(Vector2.up, true, false, false, _tickSeconds);
                Assert.That(_player.SnappedToGround, Is.False);
                if (!_player.IsGrounded)
                {
                    leftTheGround = true;
                }
            }

            Assert.That(leftTheGround, Is.True);
            Assert.That(FeetY(), Is.GreaterThan(-_cliffDrop + 0.1f), "the player was pulled down to the lower floor");
        }

        [Test]
        public void RunningOffALowCliffJustAboveTheStepOffsetFalls()
        {
            const float drop = 0.5f;
            AddBlock(new Vector3(0f, -0.5f, -5f), new Vector3(20f, 1f, 10f));
            AddBlock(new Vector3(0f, -drop - 0.5f, 10f), new Vector3(20f, 1f, 20f));
            StandAtTheTop();

            var leftTheGround = false;
            for (var i = 0; i < _maxTicks && _body.transform.position.z < 1f; i++)
            {
                _player.Tick(Vector2.up, true, false, false, _tickSeconds);
                Assert.That(_player.SnappedToGround, Is.False);
                if (!_player.IsGrounded)
                {
                    leftTheGround = true;
                }
            }

            Assert.That(leftTheGround, Is.True);
        }

        [Test]
        public void DoesNotSnapWhileFalling()
        {
            AddBlock(new Vector3(0f, -0.5f, 0f), new Vector3(20f, 1f, 20f));
            _body.transform.position = new Vector3(0f, 1f + _characterController.skinWidth + 0.2f, 0f);
            Physics.SyncTransforms();

            _player.Tick(Vector2.zero, false, false, false, _tickSeconds);

            Assert.That(_player.SnappedToGround, Is.False);
        }

        private void BuildStairs()
        {
            // 上の床・段・下の床を、すき間なく下の床の高さより深くまで埋めた箱で作る。段の縁の下に体が引っかかる穴を作らないため。
            const float depth = 5f;
            AddBlock(new Vector3(0f, -0.5f, -5f), new Vector3(20f, 1f, 10f));
            for (var i = 0; i < _stepCount; i++)
            {
                var top = -(i + 1) * _stepRise;
                AddBlock(new Vector3(0f, top - (depth * 0.5f), (i + 0.5f) * _stepRun), new Vector3(20f, depth, _stepRun));
            }

            AddBlock(new Vector3(0f, StairsBottomY - (depth * 0.5f), StairsEndZ + 10f), new Vector3(20f, depth, 20f));
        }

        private void AddBlock(Vector3 center, Vector3 size)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.transform.position = center;
            block.transform.localScale = size;
            _blocks.Add(block);
        }

        private void StandAtTheTop()
        {
            _body.transform.position = new Vector3(0f, 1f + _characterController.skinWidth, -2f);
            Physics.SyncTransforms();
            for (var i = 0; i < _settleTicks && !_player.IsGrounded; i++)
            {
                _player.Tick(Vector2.zero, false, false, false, _tickSeconds);
            }

            Assert.That(_player.IsGrounded, Is.True, "the player did not settle on the top floor");
        }

        private void RunUntilOnTheStairs()
        {
            for (var i = 0; i < _maxTicks && _body.transform.position.z < StairsEndZ * 0.5f; i++)
            {
                _player.Tick(Vector2.up, true, false, false, _tickSeconds);
            }

            Assert.That(_player.IsGrounded, Is.True, "the player was not on the stairs before jumping");
        }

        private float FeetY()
        {
            return _body.transform.position.y + _characterController.center.y - (_characterController.height * 0.5f);
        }
    }
}
