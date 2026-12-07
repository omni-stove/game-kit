using System;
using System.Text.RegularExpressions;
using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;
using Shooter.Editor;
using Shooter.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using FootPlacementSettings = GameKit.Runtime.FootPlacementSettings;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    // Animator を動かす部分 (クリップの再生) は Edit Mode では動かないので Play で確かめる。
    public sealed class CharacterAnimatorTests
    {
        private const float DeltaSeconds = 0.016f;

        private GameObject _player;
        private Camera _camera;
        private Transform _eye;
        private PlayerController _mover;
        private Damageable _damageable;
        private AimDownSights _ads;
        private CharacterAnimator _animator;
        private InputAction _move;
        private InputAction _sprint;
        private InputAction _crouch;
        private InputAction _jump;
        private InputAction _aim;
        private GameObject _rigPrefab;

        [SetUp]
        public void SetUp()
        {
            // GameBootstrap と同じく、本体はプリミティブのカプセル (自分のレンダラーを持つ) で、当たりは CharacterController。
            _player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            _player.name = "Player";
            Object.DestroyImmediate(_player.GetComponent<CapsuleCollider>());
            _player.transform.position = new Vector3(0f, 1f, 0f);
            var controller = _player.AddComponent<CharacterController>();
            controller.height = 2f;
            controller.radius = 0.5f;
            controller.center = Vector3.zero;

            _eye = new GameObject("Eye").transform;
            _eye.SetParent(_player.transform, false);
            _eye.localPosition = new Vector3(0f, 0.6f, 0f);
            var cameraObject = new GameObject("Camera");
            cameraObject.transform.SetParent(_eye, false);
            _camera = cameraObject.AddComponent<Camera>();

            _move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            _sprint = new InputAction("Sprint", InputActionType.Button);
            _crouch = new InputAction("Crouch", InputActionType.Button);
            _jump = new InputAction("Jump", InputActionType.Button);
            _aim = new InputAction("Aim", InputActionType.Button);

            var look = _player.AddComponent<FirstPersonLook>();
            _mover = _player.AddComponent<PlayerController>();
            _mover.Initialize(controller, look, _move, _sprint, _crouch, _jump, new MotorSpec(5f, 8f, 1.2f, 20f, 0.1f, 2.5f));
            _damageable = _player.AddComponent<Damageable>();
            _damageable.Initialize("player", 100);
            _ads = _player.AddComponent<AimDownSights>();
            _ads.Initialize(_camera, look, _aim);
            _animator = _player.AddComponent<CharacterAnimator>();

            _rigPrefab = CreateRigPrefab();
        }

        [TearDown]
        public void TearDown()
        {
            if (_animator != null)
            {
                _animator.Dismantle();
            }

            Object.DestroyImmediate(_player);
            Object.DestroyImmediate(_rigPrefab);
            _move.Dispose();
            _sprint.Dispose();
            _crouch.Dispose();
            _jump.Dispose();
            _aim.Dispose();
        }

        // CharacterRigBuilder のプレハブと同じく、根に Animator、子に見た目を持つ。コライダーは外すことを確かめるため付けたままにする。
        private static GameObject CreateRigPrefab()
        {
            var root = new GameObject("FakeRig");
            root.AddComponent<Animator>();
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = "TorsoMesh";
            part.transform.SetParent(root.transform, false);
            part.transform.localPosition = new Vector3(0f, 1f, 0f);
            return root;
        }

        // 足元 (y = 0) から上端まで wallHeight の壁を、体の前 1 m に置いてカバーへ入る。
        private CoverController EnterCoverBehind(float wallHeight, out GameObject floor, out GameObject wall)
        {
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(20f, 1f, 20f);
            wall = new GameObject("Wall");
            wall.transform.position = new Vector3(0f, wallHeight / 2f, 1.2f);
            wall.AddComponent<BoxCollider>().size = new Vector3(4f, wallHeight, 0.4f);

            var cover = _player.AddComponent<CoverController>();
            cover.Configure(GameRules.Default.WithActions(ActionRules.Default.WithCover(Cover.On)));
            cover.Initialize(_mover, null, null, null);
            Physics.SyncTransforms();
            cover.Tick(true, false, Vector2.zero, DeltaSeconds);
            Assert.That(cover.IsInCover, Is.True);
            return cover;
        }

        [Test]
        public void InCoverThePlayerCrouchesToTheWallTop()
        {
            var cover = EnterCoverBehind(1.5f, out var floor, out var wall);
            try
            {
                Assert.That(_animator.TryBind(), Is.True);

                Assert.That(cover.CoverWallHeight, Is.EqualTo(1.5f).Within(0.01f));
                var expected = CoverCrouch.Amount(
                    1.5f, CharacterAnimator.DefaultCoverStandingTop, CharacterAnimator.DefaultCoverLowestTop, CoverCrouch.DefaultHeadClearance);
                Assert.That(_animator.CoverCrouchAmount(), Is.EqualTo(expected).Within(0.02f));
                Assert.That(expected, Is.InRange(0.4f, 0.5f), "a 1.5 m wall needs a little less than half of the way down to the lowest pose");
            }
            finally
            {
                Object.DestroyImmediate(floor);
                Object.DestroyImmediate(wall);
            }
        }

        [Test]
        public void TheCoverTopsCanBeSetFromOutside()
        {
            var cover = EnterCoverBehind(1.5f, out var floor, out var wall);
            try
            {
                Assert.That(_animator.TryBind(), Is.True);
                _animator.CoverStandingTop = 2f;
                _animator.CoverLowestTop = 1f;
                _animator.CoverHeadClearance = 0f;

                Assert.That(_animator.CoverCrouchAmount(), Is.EqualTo(0.5f).Within(0.02f));
                Assert.That(cover.IsInCover, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(floor);
                Object.DestroyImmediate(wall);
            }
        }

        [Test]
        public void InvalidCoverTopsStandOnceWarned()
        {
            EnterCoverBehind(1.5f, out var floor, out var wall);
            try
            {
                Assert.That(_animator.TryBind(), Is.True);
                _animator.CoverStandingTop = 1f;
                _animator.CoverLowestTop = 1.2f;

                LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape(CharacterAnimator.LogTag) + ".*カバーの頭の高さ"));
                Assert.That(_animator.CoverCrouchAmount(), Is.EqualTo(0f));
                Assert.That(_animator.CoverCrouchAmount(), Is.EqualTo(0f), "the second call does not warn again");
            }
            finally
            {
                Object.DestroyImmediate(floor);
                Object.DestroyImmediate(wall);
            }
        }

        [Test]
        public void BehindTheLowWallOfTheDemoThePlayerTakesTheLowestPose()
        {
            EnterCoverBehind(1f, out var floor, out var wall);
            try
            {
                Assert.That(_animator.TryBind(), Is.True);

                Assert.That(_animator.CoverCrouchAmount(), Is.EqualTo(1f));
                Assert.That(CharacterAnimator.DefaultCoverLowestTop, Is.LessThanOrEqualTo(1f), "the head hides behind a 1 m wall");
            }
            finally
            {
                Object.DestroyImmediate(floor);
                Object.DestroyImmediate(wall);
            }
        }

        [Test]
        public void OutOfCoverThePlayerDoesNotCrouchForAWall()
        {
            Assert.That(_animator.TryBind(), Is.True);

            Assert.That(_animator.CoverCrouchAmount(), Is.EqualTo(0f));
        }

        [Test]
        public void BindsThePlayerWhenAPlayerControllerIsOnTheSameObject()
        {
            Assert.That(_animator.TryBind(), Is.True);

            Assert.That(_animator.Source, Is.EqualTo(CharacterAnimatorSource.Player));
            Assert.That(_animator.Pose.WalkSpeed, Is.EqualTo(_mover.WalkSpeed));
            Assert.That(_animator.Pose.SprintSpeed, Is.EqualTo(_mover.SprintSpeed));
            Assert.That(_animator.Pose.CrouchSpeed, Is.EqualTo(_mover.CrouchSpeed));
        }

        [Test]
        public void DoesNothingWithoutAPlayerOrAnEnemy()
        {
            var stranger = new GameObject("Stranger");
            try
            {
                var animator = stranger.AddComponent<CharacterAnimator>();

                Assert.That(animator.TryBind(), Is.False);
                Assert.That(animator.Source, Is.EqualTo(CharacterAnimatorSource.None));
                Assert.Throws<InvalidOperationException>(() => animator.Refresh(DeltaSeconds));
            }
            finally
            {
                Object.DestroyImmediate(stranger);
            }
        }

        [Test]
        public void RefreshRejectsAnInvalidDelta()
        {
            _animator.TryBind();

            Assert.Throws<ArgumentOutOfRangeException>(() => _animator.Refresh(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _animator.Refresh(float.NaN));
        }

        [Test]
        public void IdlePlayerStandsStillWithoutAWeapon()
        {
            _animator.TryBind();

            var parameters = _animator.Refresh(DeltaSeconds);

            Assert.That(_animator.HasParameters, Is.True);
            Assert.That(parameters.Speed, Is.EqualTo(CharacterPose.IdleSpeedValue));
            Assert.That(parameters.Crouch, Is.False);
            Assert.That(parameters.Aim, Is.False);
            Assert.That(parameters.Cover, Is.EqualTo(CharacterPose.CoverNone));
            Assert.That(parameters.Dead, Is.False);
            Assert.That(parameters.WeaponCategory, Is.EqualTo(CharacterPose.NoWeapon));
        }

        [Test]
        public void CrouchingSetsCrouch()
        {
            _animator.TryBind();
            Assert.That(_animator.Refresh(DeltaSeconds).Crouch, Is.False);

            _mover.Tick(Vector2.zero, false, true, false, DeltaSeconds);
            Assert.That(_mover.IsCrouched, Is.True);

            Assert.That(_animator.Refresh(DeltaSeconds).Crouch, Is.True);
        }

        [Test]
        public void AimingDownSightsSetsAim()
        {
            _animator.TryBind();
            Assert.That(_animator.Refresh(DeltaSeconds).Aim, Is.False);

            _ads.Tick(true, true, DeltaSeconds);
            Assert.That(_ads.IsAiming, Is.True);

            Assert.That(_animator.Refresh(DeltaSeconds).Aim, Is.True);
        }

        [Test]
        public void DyingSetsDeadAndDropsTheOtherPoses()
        {
            _animator.TryBind();
            _mover.Tick(Vector2.zero, false, true, false, DeltaSeconds);
            _ads.Tick(true, true, DeltaSeconds);

            _damageable.Kill();
            var parameters = _animator.Refresh(DeltaSeconds);

            Assert.That(parameters.Dead, Is.True);
            Assert.That(parameters.Crouch, Is.False);
            Assert.That(parameters.Aim, Is.False);

            _damageable.ResetHealth();
            Assert.That(_animator.Refresh(DeltaSeconds).Dead, Is.False);
        }

        [Test]
        public void WithoutAMotorStateTheLeanSwimAndWallRunStayDown()
        {
            _animator.TryBind();

            var parameters = _animator.Refresh(DeltaSeconds);

            Assert.That(_animator.MotorSource, Is.Null);
            Assert.That(parameters.Lean, Is.EqualTo(0f));
            Assert.That(parameters.Swimming, Is.False);
            Assert.That(parameters.WallRun, Is.EqualTo(CharacterPose.WallRunNone));
        }

        [Test]
        public void MotorStateOnTheBodyDrivesLeanSwimmingAndWallRun()
        {
            var motor = _player.AddComponent<FakeCharacterMotorStateSource>();
            _animator.TryBind();
            Assert.That(_animator.MotorSource, Is.SameAs(motor));

            motor.State = FakeCharacterMotorStateSource.Motor(lean: -0.5f);
            var leaning = _animator.Refresh(DeltaSeconds);
            Assert.That(leaning.Lean, Is.EqualTo(-0.5f));
            Assert.That(leaning.Swimming, Is.False);
            Assert.That(leaning.WallRun, Is.EqualTo(CharacterPose.WallRunNone));

            motor.State = FakeCharacterMotorStateSource.Motor(swimming: true);
            var swimming = _animator.Refresh(DeltaSeconds);
            Assert.That(swimming.Swimming, Is.True);
            Assert.That(swimming.Lean, Is.EqualTo(0f));

            motor.State = FakeCharacterMotorStateSource.Motor(wallRun: WallRunSide.Left);
            var wallRunning = _animator.Refresh(DeltaSeconds);
            Assert.That(wallRunning.WallRun, Is.EqualTo(CharacterPose.WallRunLeft));
            Assert.That(wallRunning.Swimming, Is.False);

            motor.State = FakeCharacterMotorStateSource.Motor(wallRun: WallRunSide.Right);
            Assert.That(_animator.Refresh(DeltaSeconds).WallRun, Is.EqualTo(CharacterPose.WallRunRight));

            motor.HasState = false;
            Assert.That(_animator.Refresh(DeltaSeconds).WallRun, Is.EqualTo(CharacterPose.WallRunNone), "no state yet means no wall run");
        }

        [Test]
        public void WithoutAMotorStateTheParkourStaysDown()
        {
            _animator.TryBind();

            Assert.That(_animator.Refresh(DeltaSeconds).Parkour, Is.EqualTo(CharacterPose.ParkourNone));
        }

        [TestCase(ParkourMove.WallKick, CharacterPose.ParkourWallKick)]
        [TestCase(ParkourMove.LandingRoll, CharacterPose.ParkourLandingRoll)]
        [TestCase(ParkourMove.WallClimb, CharacterPose.ParkourWallClimb)]
        [TestCase(ParkourMove.LedgeHang, CharacterPose.ParkourLedgeHang)]
        [TestCase(ParkourMove.LedgeShimmy, CharacterPose.ParkourLedgeShimmy)]
        [TestCase(ParkourMove.LedgeClimbUp, CharacterPose.ParkourLedgeClimbUp)]
        public void MotorStateOnTheBodyDrivesTheParkourMove(ParkourMove move, int expected)
        {
            var motor = _player.AddComponent<FakeCharacterMotorStateSource>();
            _animator.TryBind();

            motor.State = FakeCharacterMotorStateSource.Motor(parkour: move);
            var moving = _animator.Refresh(DeltaSeconds);
            Assert.That(moving.Parkour, Is.EqualTo(expected));
            Assert.That(moving.Lean, Is.EqualTo(0f));

            motor.State = FakeCharacterMotorStateSource.Motor();
            Assert.That(_animator.Refresh(DeltaSeconds).Parkour, Is.EqualTo(CharacterPose.ParkourNone), "the move ends when the state drops it");
        }

        [Test]
        public void AParkourMoveOutOfRangeIsSkippedWithOneWarning()
        {
            var motor = _player.AddComponent<FakeCharacterMotorStateSource>();
            motor.State = FakeCharacterMotorStateSource.Motor(lean: 0.5f)
                .WithParkour(new CharacterParkourState((ParkourMove)9, 0f, System.Numerics.Vector3.Zero, System.Numerics.Vector3.Zero));
            _animator.TryBind();
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[CharacterAnimator\] 'Player' の移動の状態のリーンか壁走りかパルクールが範囲の外"));

            var first = _animator.Refresh(DeltaSeconds);
            _animator.Refresh(DeltaSeconds);

            Assert.That(first.Parkour, Is.EqualTo(CharacterPose.ParkourNone));
            Assert.That(first.Lean, Is.EqualTo(0f), "the whole motor state is skipped, not just the move");
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void TheOfflinePlayersParkourStateReachesTheParameters()
        {
            var source = _player.AddComponent<PlayerMotorStateSource>();
            _animator.TryBind();

            Assert.That(_animator.MotorSource, Is.SameAs(source));
            Assert.That(_mover.TryGetMotorState(out var state), Is.True);
            Assert.That(state.Parkour, Is.EqualTo(_mover.Parkour));
            Assert.That(_animator.Refresh(DeltaSeconds).Parkour, Is.EqualTo(CharacterPose.ParkourValue(_mover.Parkour.Move)));
        }

        [Test]
        public void MotorStateOverridesThePoseSourcesValuesAndKeepsTheRest()
        {
            var body = CreateNetworkBody(out var source, out var animator);
            try
            {
                var motor = body.AddComponent<FakeCharacterMotorStateSource>();
                motor.State = FakeCharacterMotorStateSource.Motor(lean: 1f);
                source.Crouching = true;
                animator.TryBind();

                var parameters = animator.Refresh(DeltaSeconds);

                Assert.That(animator.Source, Is.EqualTo(CharacterAnimatorSource.Network));
                Assert.That(parameters.Lean, Is.EqualTo(1f));
                Assert.That(parameters.Crouch, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

        [Test]
        public void AnAssignedMotorSourceIsReadWhenTheBodyHasNone()
        {
            var holder = new GameObject("MotorHolder");
            try
            {
                var motor = holder.AddComponent<FakeCharacterMotorStateSource>();
                motor.State = FakeCharacterMotorStateSource.Motor(swimming: true);
                _animator.MotorSource = motor;
                _animator.TryBind();

                Assert.That(_animator.MotorSource, Is.SameAs(motor));
                Assert.That(_animator.Refresh(DeltaSeconds).Swimming, Is.True);

                Object.DestroyImmediate(holder);
                Assert.That(_animator.MotorSource, Is.Null, "a destroyed source counts as none");
                Assert.That(_animator.Refresh(DeltaSeconds).Swimming, Is.False);
            }
            finally
            {
                if (holder != null)
                {
                    Object.DestroyImmediate(holder);
                }
            }
        }

        [Test]
        public void AMotorStateOutOfRangeIsSkippedWithOneWarning()
        {
            var motor = _player.AddComponent<FakeCharacterMotorStateSource>();
            motor.State = FakeCharacterMotorStateSource.Motor(lean: float.NaN);
            _animator.TryBind();
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[CharacterAnimator\] 'Player' の移動の状態のリーンか壁走りかパルクールが範囲の外"));

            var first = _animator.Refresh(DeltaSeconds);
            _animator.Refresh(DeltaSeconds);

            Assert.That(first.Lean, Is.EqualTo(0f));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void RigTiltsWithTheMotorStateAndStandsUpWhenTurnedOff()
        {
            var motor = _player.AddComponent<FakeCharacterMotorStateSource>();
            motor.Spec = new MotorSpec(5f, 8f, 1.2f, 20f, 0.1f, 2.5f, leanAngleDegrees: 30f);
            motor.State = FakeCharacterMotorStateSource.Motor(lean: 1f);
            _animator.TryBind();
            _animator.RigPrefab = _rigPrefab;
            _animator.BuildRig();

            _animator.Refresh(DeltaSeconds);
            var expected = PlayerMockPose.TraversalLean(FakeCharacterMotorStateSource.Motor(lean: 1f), 30f);
            Assert.That(Quaternion.Angle(_animator.Rig.localRotation, expected), Is.LessThan(0.01f), "the first refresh after placing the rig snaps to the pose");
            Assert.That(_animator.Rig.localPosition, Is.EqualTo(new Vector3(0f, -1f, 0f)), "the rig still stands on the feet");

            motor.State = FakeCharacterMotorStateSource.Motor(wallRun: WallRunSide.Left);
            _animator.Refresh(DeltaSeconds);
            var wallRun = PlayerMockPose.TraversalLean(FakeCharacterMotorStateSource.Motor(wallRun: WallRunSide.Left), 30f);
            Assert.That(Quaternion.Angle(_animator.Rig.localRotation, wallRun), Is.GreaterThan(0.01f), "later changes blend in");
            _animator.Refresh(10f);
            Assert.That(Quaternion.Angle(_animator.Rig.localRotation, wallRun), Is.LessThan(0.01f));

            _animator.TiltsRigWithMotor = false;
            _animator.Refresh(10f);
            Assert.That(Quaternion.Angle(_animator.Rig.localRotation, Quaternion.identity), Is.LessThan(0.01f));
            Assert.That(_animator.Refresh(DeltaSeconds).WallRun, Is.EqualTo(CharacterPose.WallRunLeft), "the parameters still go to the Animator");
        }

        [Test]
        public void InASeatThatCannotFireTheRigFacesTheSeatWhateverWayTheViewTurns()
        {
            var car = new GameObject("Car");
            try
            {
                var seat = new GameObject("Driver").AddComponent<VehicleSeat>();
                seat.transform.SetParent(car.transform, false);
                seat.transform.localPosition = new Vector3(0f, 0.5f, 0f);
                var vehicle = car.AddComponent<Vehicle>();
                vehicle.Configure(new VehicleSpec("car", 100, new[] { new VehicleSeatSpec(VehicleSeatRole.Driver) }));
                var rider = _player.AddComponent<PlayerVehicleRider>();
                rider.Bind(_mover, null);
                _animator.TryBind();
                _animator.RigPrefab = _rigPrefab;
                _animator.BuildRig();

                Assert.That(vehicle.TryEnter(rider, 0, requireInRange: false), Is.True);
                Assert.That(rider.Firing, Is.EqualTo(VehicleSeatFiring.None));
                _player.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                _animator.Refresh(DeltaSeconds);

                Assert.That(
                    Quaternion.Angle(_animator.Rig.rotation, Quaternion.Euler(0f, seat.SitYawDegrees, 0f)),
                    Is.LessThan(0.01f),
                    "looking aside with the chase camera does not turn the seated body");

                vehicle.ForceExit(rider, VehicleLeaveReason.Forced);
                _animator.Refresh(DeltaSeconds);
                Assert.That(Quaternion.Angle(_animator.Rig.localRotation, Quaternion.identity), Is.LessThan(0.01f), "on foot the rig turns with the body again");
            }
            finally
            {
                Object.DestroyImmediate(car);
            }
        }

        [Test]
        public void ChangedMotorSpeedsRebuildThePose()
        {
            _animator.TryBind();
            var before = _animator.Pose;

            _mover.Initialize(
                _player.GetComponent<CharacterController>(),
                _player.GetComponent<FirstPersonLook>(),
                _move,
                _sprint,
                _crouch,
                _jump,
                new MotorSpec(4f, 8f, 1.2f, 20f, 0.1f, 2.5f));
            _animator.Refresh(DeltaSeconds);

            Assert.That(_animator.Pose, Is.Not.SameAs(before));
            Assert.That(_animator.Pose.WalkSpeed, Is.EqualTo(4f));
        }

        [Test]
        public void SettingsThatThePoseRejectsFallBackToADefaultPose()
        {
            _mover.Initialize(
                _player.GetComponent<CharacterController>(),
                _player.GetComponent<FirstPersonLook>(),
                _move,
                _sprint,
                _crouch,
                _jump,
                new MotorSpec(5f, 5f, 1.2f, 20f, 0.1f, 2.5f));
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[CharacterAnimator\] 'Player' の速さが姿勢の計算に使えない"));

            Assert.That(_animator.TryBind(), Is.True);

            var expected = MotorSettings.ResolveOrDefault(null);
            Assert.That(_animator.Pose.WalkSpeed, Is.EqualTo(expected.WalkSpeed));
            Assert.That(_animator.Pose.SprintSpeed, Is.EqualTo(expected.SprintSpeed));
            Assert.That(_animator.Pose.CrouchSpeed, Is.EqualTo(expected.CrouchSpeed));
        }

        [Test]
        public void BuildRigPutsTheRigAtTheFeetWithoutCollidersAndHidesTheCapsule()
        {
            _animator.TryBind();
            _animator.RigPrefab = _rigPrefab;
            var capsule = _player.GetComponent<MeshRenderer>();

            Assert.That(_animator.BuildRig(), Is.True);

            Assert.That(_animator.IsBuilt, Is.True);
            Assert.That(_animator.Rig.parent, Is.SameAs(_player.transform));
            Assert.That(_animator.Rig.name, Is.EqualTo(CharacterAnimator.RigObjectName));
            Assert.That(_animator.Rig.localPosition, Is.EqualTo(new Vector3(0f, -1f, 0f)));
            Assert.That(_animator.Animator, Is.Not.Null);
            Assert.That(_animator.Rig.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(capsule.enabled, Is.False, "the rig replaces the capsule");
            Assert.That(_animator.BuildRig(), Is.True, "a second call is a no-op");
            Assert.That(_player.transform.Find(CharacterAnimator.RigObjectName + "(Clone)"), Is.Null);

            _animator.Dismantle();
            Assert.That(_animator.IsBuilt, Is.False);
            Assert.That(capsule.enabled, Is.True);
        }

        [Test]
        public void BuildRigRejectsAPrefabWithoutAnAnimator()
        {
            _animator.TryBind();
            var broken = new GameObject("Broken");
            try
            {
                _animator.RigPrefab = broken;
                LogAssert.Expect(LogType.Error, new Regex(@"^\[CharacterAnimator\] 'Player': リグのプレハブ 'Broken' の根に Animator がありません"));

                Assert.That(_animator.BuildRig(), Is.False);
                Assert.That(_animator.IsBuilt, Is.False);
                Assert.That(_player.GetComponent<MeshRenderer>().enabled, Is.True, "the capsule stays");
            }
            finally
            {
                Object.DestroyImmediate(broken);
            }
        }

        [Test]
        public void BuildRigHidesTheMockBodyButKeepsItsViewModel()
        {
            var mock = _player.AddComponent<PlayerMockBody>();
            _animator.TryBind();
            _animator.RigPrefab = _rigPrefab;

            _animator.BuildRig();
            Assert.That(mock.ShowsBody, Is.False);

            _animator.Dismantle();
            Assert.That(mock.ShowsBody, Is.True);
        }

        [Test]
        public void FirstPersonLeavesOnlyTheRigsShadowAndThirdPersonDrawsIt()
        {
            var view = _player.AddComponent<ViewRig>();
            view.Initialize(_eye, _camera);
            view.Mode = ViewMode.FirstPerson;
            view.ApplyBodyVisibility(true);
            _animator.TryBind();
            _animator.RigPrefab = _rigPrefab;
            _animator.BuildRig();
            var part = _animator.Rig.GetComponentInChildren<Renderer>();

            _animator.Refresh(DeltaSeconds);
            Assert.That(part.shadowCastingMode, Is.EqualTo(ShadowCastingMode.ShadowsOnly));

            view.Mode = ViewMode.ThirdPerson;
            view.ApplyBodyVisibility(true);
            _animator.Refresh(DeltaSeconds);
            Assert.That(part.shadowCastingMode, Is.EqualTo(ShadowCastingMode.On));
        }

        [Test]
        public void SomeoneElsesFirstPersonBodyIsDrawn()
        {
            var view = _player.AddComponent<ViewRig>();
            view.Initialize(_eye, _camera);
            view.Mode = ViewMode.FirstPerson;
            view.ApplyBodyVisibility(false);
            _animator.TryBind();
            _animator.RigPrefab = _rigPrefab;
            _animator.BuildRig();

            _animator.Refresh(DeltaSeconds);

            Assert.That(_animator.Rig.GetComponentInChildren<Renderer>().shadowCastingMode, Is.EqualTo(ShadowCastingMode.On));
        }

        [Test]
        public void HealthResetRedrawsTheRigHiddenByTheDeathBody()
        {
            _animator.TryBind();
            _animator.RigPrefab = _rigPrefab;
            _animator.BuildRig();
            var part = _animator.Rig.GetComponentInChildren<Renderer>();

            // DeathBodyPresenter は倒れたときに体のレンダラーをすべて止める。
            part.enabled = false;
            _damageable.ResetHealth();

            Assert.That(part.enabled, Is.True);
            Assert.That(_player.GetComponent<MeshRenderer>().enabled, Is.False, "the capsule stays hidden");
        }

        // ネット対戦の本体と同じく、本体にレンダラーは無く、当たりは CharacterController。
        private static GameObject CreateNetworkBody(out FakeCharacterPoseSource source, out CharacterAnimator animator)
        {
            var body = new GameObject("NetBody");
            body.transform.position = new Vector3(0f, 1f, 0f);
            var controller = body.AddComponent<CharacterController>();
            controller.height = 2f;
            controller.radius = 0.5f;
            controller.center = Vector3.zero;
            source = body.AddComponent<FakeCharacterPoseSource>();
            animator = body.AddComponent<CharacterAnimator>();
            return body;
        }

        [Test]
        public void BindsAPoseSourceWhenThereIsNoPlayerOrEnemy()
        {
            var body = CreateNetworkBody(out var source, out var animator);
            try
            {
                source.WalkSpeed = 4f;
                source.SprintSpeed = 7f;
                source.CrouchSpeed = 2f;

                Assert.That(animator.TryBind(), Is.True);

                Assert.That(animator.Source, Is.EqualTo(CharacterAnimatorSource.Network));
                Assert.That(animator.Pose.WalkSpeed, Is.EqualTo(4f));
                Assert.That(animator.Pose.SprintSpeed, Is.EqualTo(7f));
                Assert.That(animator.Pose.CrouchSpeed, Is.EqualTo(2f));
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

        [Test]
        public void PoseSourceGetsTheSpeedFromThePositionChange()
        {
            var body = CreateNetworkBody(out var source, out var animator);
            try
            {
                animator.TryBind();
                animator.Refresh(0f);
                Assert.That(source.LastSpeed, Is.EqualTo(0f));

                // 0.1 秒で 0.5m は歩き (5 m/s)
                body.transform.position += new Vector3(0.5f, 0f, 0f);
                var walking = animator.Refresh(HorizontalSpeedMeter.DefaultWindowSeconds);
                Assert.That(source.LastSpeed, Is.EqualTo(5f).Within(1e-3f));
                Assert.That(walking.Speed, Is.EqualTo(CharacterPose.WalkSpeedValue).Within(1e-3f));

                // 0.1 秒で 0.8m はダッシュ (8 m/s)
                body.transform.position += new Vector3(0f, 0f, 0.8f);
                var running = animator.Refresh(HorizontalSpeedMeter.DefaultWindowSeconds);
                Assert.That(animator.MeasuredSpeed, Is.EqualTo(8f).Within(1e-3f));
                Assert.That(running.Speed, Is.EqualTo(CharacterPose.RunSpeedValue).Within(1e-3f));

                body.transform.position += new Vector3(0f, -1f, 0f);
                Assert.That(animator.Refresh(HorizontalSpeedMeter.DefaultWindowSeconds).Speed, Is.EqualTo(CharacterPose.IdleSpeedValue));
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

        [Test]
        public void PoseSourceMeasuresWithTheConfiguredWindowAndCap()
        {
            var body = CreateNetworkBody(out var source, out var animator);
            try
            {
                animator.SpeedWindowSeconds = 0.2f;
                animator.MaxMeasuredSpeed = 6f;
                animator.TryBind();
                animator.Refresh(0f);

                Assert.That(animator.SpeedWindowSeconds, Is.EqualTo(0.2f));
                Assert.That(animator.MaxMeasuredSpeed, Is.EqualTo(6f));

                // 0.1 秒では窓が埋まらないので、まだ測らない。
                body.transform.position += new Vector3(0.5f, 0f, 0f);
                animator.Refresh(0.1f);
                Assert.That(animator.MeasuredSpeed, Is.EqualTo(0f));

                // 0.2 秒で 1m は 5 m/s
                body.transform.position += new Vector3(0.5f, 0f, 0f);
                animator.Refresh(0.1f);
                Assert.That(source.LastSpeed, Is.EqualTo(5f).Within(1e-3f));

                // 0.2 秒で 1.4m は 7 m/s だが、上限の 6 m/s で止める。
                body.transform.position += new Vector3(0.7f, 0f, 0f);
                animator.Refresh(0.1f);
                body.transform.position += new Vector3(0.7f, 0f, 0f);
                animator.Refresh(0.1f);
                Assert.That(animator.MeasuredSpeed, Is.EqualTo(6f).Within(1e-3f));
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

        [Test]
        public void AnUnusableSpeedWindowOrCapFallsBackToTheDefaults()
        {
            var body = CreateNetworkBody(out _, out var animator);
            try
            {
                animator.SpeedWindowSeconds = 0f;
                animator.MaxMeasuredSpeed = float.NaN;

                Assert.That(animator.SpeedWindowSeconds, Is.EqualTo(HorizontalSpeedMeter.DefaultWindowSeconds));
                Assert.That(animator.MaxMeasuredSpeed, Is.EqualTo(HorizontalSpeedMeter.DefaultMaxSpeed));
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

        [Test]
        public void PoseSourceStateDrivesTheParameters()
        {
            var body = CreateNetworkBody(out var source, out var animator);
            try
            {
                animator.TryBind();
                source.Weapon = WeaponCategory.AssaultRifle;
                source.Crouching = true;
                source.Aiming = true;

                var aiming = animator.Refresh(DeltaSeconds);
                Assert.That(aiming.Crouch, Is.True);
                Assert.That(aiming.Aim, Is.True);
                Assert.That(aiming.WeaponCategory, Is.EqualTo((int)WeaponCategory.AssaultRifle));

                source.Downed = true;
                var downed = animator.Refresh(DeltaSeconds);
                Assert.That(downed.Downed, Is.True);
                Assert.That(downed.Crouch, Is.False);
                Assert.That(downed.Aim, Is.False);

                source.Dead = true;
                Assert.That(animator.Refresh(DeltaSeconds).Dead, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

        [Test]
        public void BuildRigUsesTheRigAlreadyUnderTheBodyAndKeepsIt()
        {
            var body = CreateNetworkBody(out _, out var animator);
            try
            {
                // プレハブに置くリグは名前によらず、PlacedRig の欄で渡す。根に Animator を持つ
                var placed = new GameObject("SoldierArt");
                placed.transform.SetParent(body.transform, false);
                placed.AddComponent<Animator>();
                var part = new GameObject("TorsoMesh");
                part.transform.SetParent(placed.transform, false);
                part.AddComponent<MeshFilter>();
                part.AddComponent<MeshRenderer>();
                animator.TryBind();
                animator.RigPrefab = _rigPrefab;
                animator.PlacedRig = placed.transform;

                Assert.That(animator.BuildRig(), Is.True);

                Assert.That(animator.Rig, Is.SameAs(placed.transform));
                Assert.That(animator.OwnsRig, Is.False);
                Assert.That(animator.Animator, Is.SameAs(placed.GetComponent<Animator>()));
                Assert.That(animator.Rig.localPosition, Is.EqualTo(new Vector3(0f, -1f, 0f)), "the rig stands on the capsule's feet");
                Assert.That(body.transform.childCount, Is.EqualTo(1), "no second rig is placed from the prefab");

                animator.Dismantle();

                Assert.That(animator.IsBuilt, Is.False);
                Assert.That(placed == null, Is.False, "the prefab's own rig is not destroyed");
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

        [Test]
        public void AChildNamedLikeTheRigIsNotAdoptedWithoutTheField()
        {
            var body = CreateNetworkBody(out _, out var animator);
            try
            {
                var named = new GameObject(CharacterAnimator.RigObjectName);
                named.transform.SetParent(body.transform, false);
                named.AddComponent<Animator>();
                animator.TryBind();
                animator.RigPrefab = _rigPrefab;

                Assert.That(animator.BuildRig(), Is.True);

                Assert.That(animator.Rig, Is.Not.SameAs(named.transform));
                Assert.That(animator.OwnsRig, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

        [Test]
        public void BuildRigPlacesThePrefabWhenTheChildHasNoAnimator()
        {
            var body = CreateNetworkBody(out _, out var animator);
            try
            {
                var stray = new GameObject("SoldierArt");
                stray.transform.SetParent(body.transform, false);
                animator.TryBind();
                animator.RigPrefab = _rigPrefab;
                animator.PlacedRig = stray.transform;
                LogAssert.Expect(LogType.Warning, new Regex(@"^\[CharacterAnimator\] 'NetBody' の置いてあるリグ 'SoldierArt' の根に Animator がない"));

                Assert.That(animator.BuildRig(), Is.True);

                Assert.That(animator.Rig, Is.Not.SameAs(stray.transform));
                Assert.That(animator.OwnsRig, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

        [Test]
        public void EnemyStateDrivesTheParameters()
        {
            var rifle = ScriptableObject.CreateInstance<WeaponDefinition>();
            rifle.name = "Rifle";
            WeaponAssets.Configure(rifle, TestWeapons.RifleSpec());
            var enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemy.name = "Enemy";
            try
            {
                var agent = enemy.AddComponent<EnemyAgent>();
                agent.WeaponDefinition = rifle;
                Assert.That(agent.TryInitialize(), Is.True);
                var animator = enemy.AddComponent<CharacterAnimator>();

                Assert.That(animator.TryBind(), Is.True);
                Assert.That(animator.Source, Is.EqualTo(CharacterAnimatorSource.Enemy));
                Assert.That(animator.Pose.WalkSpeed, Is.EqualTo(enemy.GetComponent<NavMeshAgent>().speed));

                var alive = animator.Refresh(DeltaSeconds);
                Assert.That(alive.Dead, Is.False);
                Assert.That(alive.Aim, Is.False, "an idle enemy does not aim");
                Assert.That(alive.WeaponCategory, Is.EqualTo((int)TestWeapons.RifleSpec().Category));

                enemy.GetComponent<Damageable>().Kill();
                Assert.That(agent.State, Is.EqualTo(EnemyState.Dead));

                var dead = animator.Refresh(DeltaSeconds);
                Assert.That(dead.Dead, Is.True);
                Assert.That(dead.Speed, Is.EqualTo(CharacterPose.IdleSpeedValue));
            }
            finally
            {
                Object.DestroyImmediate(enemy);
                Object.DestroyImmediate(rifle);
            }
        }

        [Test]
        public void EnemyRigStandsOnTheNavMeshAgentsFeet()
        {
            var rifle = ScriptableObject.CreateInstance<WeaponDefinition>();
            WeaponAssets.Configure(rifle, TestWeapons.RifleSpec());
            var enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemy.name = "Enemy";
            try
            {
                var agent = enemy.AddComponent<EnemyAgent>();
                agent.WeaponDefinition = rifle;
                enemy.GetComponent<NavMeshAgent>().baseOffset = 1f;
                var animator = enemy.AddComponent<CharacterAnimator>();
                animator.TryBind();
                animator.RigPrefab = _rigPrefab;

                Assert.That(animator.BuildRig(), Is.True);

                Assert.That(animator.Rig.localPosition, Is.EqualTo(new Vector3(0f, -1f, 0f)));
                Assert.That(enemy.GetComponent<MeshRenderer>().enabled, Is.False);
                Assert.That(enemy.GetComponent<CapsuleCollider>(), Is.Not.Null, "the hitbox stays");
            }
            finally
            {
                Object.DestroyImmediate(enemy);
                Object.DestroyImmediate(rifle);
            }
        }

        // CharacterRigBuilder の既定のリグと同じ並びと長さの脚の骨を持つ。
        private static GameObject CreateBonedRigPrefab()
        {
            var root = CreateRigPrefab();
            var hips = AddBone(root.transform, CharacterRigBuilder.HipsBone, new Vector3(0f, CharacterRigClips.StandingHipsHeight, 0f));
            AddLeg(hips, CharacterRigBuilder.LeftThighBone, CharacterRigBuilder.LeftShinBone, CharacterRigBuilder.LeftFootBone, -0.11f);
            AddLeg(hips, CharacterRigBuilder.RightThighBone, CharacterRigBuilder.RightShinBone, CharacterRigBuilder.RightFootBone, 0.11f);
            return root;
        }

        private static void AddLeg(Transform hips, string thigh, string shin, string foot, float side)
        {
            var upper = AddBone(hips, thigh, new Vector3(side, 0f, 0f));
            var lower = AddBone(upper, shin, new Vector3(0f, -0.44f, 0f));
            AddBone(lower, foot, new Vector3(0f, -0.46f, 0f));
        }

        private static Transform AddBone(Transform parent, string name, Vector3 localPosition)
        {
            var bone = new GameObject(name).transform;
            bone.SetParent(parent, false);
            bone.localPosition = localPosition;
            return bone;
        }

        private CharacterFootPlacementSettings BuildRigWithFootSettings(GameObject prefab)
        {
            var settings = ScriptableObject.CreateInstance<CharacterFootPlacementSettings>();
            _animator.FootPlacement = settings;
            _animator.TryBind();
            _animator.RigPrefab = prefab;
            Assert.That(_animator.BuildRig(), Is.True);
            return settings;
        }

        [Test]
        public void TheDefaultBonePathsAreTheBonesOfTheDefaultRig()
        {
            Assert.That(CharacterFootPlacementSettings.DefaultPelvisPath, Is.EqualTo(CharacterRigBuilder.BonePath(CharacterRigBuilder.HipsBone)));
            Assert.That(CharacterFootPlacementSettings.DefaultLeftUpperLegPath, Is.EqualTo(CharacterRigBuilder.BonePath(CharacterRigBuilder.LeftThighBone)));
            Assert.That(CharacterFootPlacementSettings.DefaultLeftLowerLegPath, Is.EqualTo(CharacterRigBuilder.BonePath(CharacterRigBuilder.LeftShinBone)));
            Assert.That(CharacterFootPlacementSettings.DefaultLeftFootPath, Is.EqualTo(CharacterRigBuilder.BonePath(CharacterRigBuilder.LeftFootBone)));
            Assert.That(CharacterFootPlacementSettings.DefaultRightUpperLegPath, Is.EqualTo(CharacterRigBuilder.BonePath(CharacterRigBuilder.RightThighBone)));
            Assert.That(CharacterFootPlacementSettings.DefaultRightLowerLegPath, Is.EqualTo(CharacterRigBuilder.BonePath(CharacterRigBuilder.RightShinBone)));
            Assert.That(CharacterFootPlacementSettings.DefaultRightFootPath, Is.EqualTo(CharacterRigBuilder.BonePath(CharacterRigBuilder.RightFootBone)));

            var footPlacement = CharacterFootPlacementSettings.CreateDefaultFootPlacement();
            try
            {
                Assert.That(footPlacement.PelvisPath, Is.EqualTo("Hips"));
                Assert.That(footPlacement.LeftUpperLegPath, Is.EqualTo("Hips/LeftThigh"));
                Assert.That(footPlacement.LeftLowerLegPath, Is.EqualTo("Hips/LeftThigh/LeftShin"));
                Assert.That(footPlacement.LeftFootPath, Is.EqualTo("Hips/LeftThigh/LeftShin/LeftFoot"));
                Assert.That(footPlacement.RightUpperLegPath, Is.EqualTo("Hips/RightThigh"));
                Assert.That(footPlacement.RightLowerLegPath, Is.EqualTo("Hips/RightThigh/RightShin"));
                Assert.That(footPlacement.RightFootPath, Is.EqualTo("Hips/RightThigh/RightShin/RightFoot"));
                Assert.That(footPlacement.IkCullDistance, Is.EqualTo(FootPlacementSpec.DefaultIkCullDistance), "the tuning starts from the core defaults");
            }
            finally
            {
                Object.DestroyImmediate(footPlacement);
            }
        }

        [Test]
        public void BuildRigPutsTheFootIkOnTheDefaultRigsBones()
        {
            var prefab = CreateBonedRigPrefab();
            try
            {
                _animator.TryBind();
                _animator.RigPrefab = prefab;

                Assert.That(_animator.BuildRig(), Is.True);

                var footRig = _animator.FootRig;
                Assert.That(footRig, Is.Not.Null);
                Assert.That(footRig.transform, Is.SameAs(_animator.Rig));
                Assert.That(footRig.Settings, Is.Not.Null, "without any settings the default rig's bones are used");
                Assert.That(footRig.Settings.LeftFootPath, Is.EqualTo(CharacterFootPlacementSettings.DefaultLeftFootPath));
                Assert.That(footRig.IgnoredCollidersRoot, Is.SameAs(_player.transform), "the body's own controller is not taken for the ground");
                Assert.That(footRig.IsDisabled, Is.False);
                Assert.That(_animator.FootSettings, Is.Not.Null);

                _animator.Dismantle();
                Assert.That(_animator.FootRig, Is.Null);
                Assert.That(_animator.FootSettings, Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(prefab);
            }
        }

        [Test]
        public void TheFootPlacementOfTheSettingsIsUsedForTheRig()
        {
            var footPlacement = ScriptableObject.CreateInstance<FootPlacementSettings>();
            var settings = ScriptableObject.CreateInstance<CharacterFootPlacementSettings>();
            try
            {
                settings.FootPlacement = footPlacement;
                _animator.FootPlacement = settings;
                _animator.TryBind();
                _animator.RigPrefab = _rigPrefab;

                Assert.That(_animator.BuildRig(), Is.True);

                Assert.That(_animator.FootSettings, Is.SameAs(settings));
                Assert.That(_animator.FootRig.Settings, Is.SameAs(footPlacement));
            }
            finally
            {
                _animator.Dismantle();
                Object.DestroyImmediate(settings);
                Object.DestroyImmediate(footPlacement);
            }
        }

        [TestCase(CharacterFootPose.Stand, 1f)]
        [TestCase(CharacterFootPose.Walk, 1f)]
        [TestCase(CharacterFootPose.Run, 1f)]
        [TestCase(CharacterFootPose.Crouch, 1f)]
        [TestCase(CharacterFootPose.Aim, 1f)]
        [TestCase(CharacterFootPose.Cover, 1f)]
        [TestCase(CharacterFootPose.Slide, 0f)]
        [TestCase(CharacterFootPose.Swim, 0f)]
        [TestCase(CharacterFootPose.WallRun, 0f)]
        [TestCase(CharacterFootPose.Parkour, 0f)]
        [TestCase(CharacterFootPose.Downed, 0f)]
        [TestCase(CharacterFootPose.Dead, 0f)]
        [TestCase(CharacterFootPose.Riding, 0f)]
        [TestCase(CharacterFootPose.Emote, 0f)]
        [TestCase(CharacterFootPose.Prone, 0f)]
        public void TheDefaultWeightsPlantTheFeetOnlyInPosesOnTheGround(CharacterFootPose pose, float expected)
        {
            var settings = ScriptableObject.CreateInstance<CharacterFootPlacementSettings>();
            try
            {
                Assert.That(settings.WeightFor(pose), Is.EqualTo(expected));
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void AWeightOutsideZeroToOneIsKeptInRange()
        {
            var settings = ScriptableObject.CreateInstance<CharacterFootPlacementSettings>();
            try
            {
                settings.SetWeight(CharacterFootPose.Stand, 2f);
                settings.SetWeight(CharacterFootPose.Walk, -1f);
                settings.SetWeight(CharacterFootPose.Run, float.NaN);
                settings.SetWeight(CharacterFootPose.Crouch, 0.25f);

                Assert.That(settings.WeightFor(CharacterFootPose.Stand), Is.EqualTo(1f));
                Assert.That(settings.WeightFor(CharacterFootPose.Walk), Is.EqualTo(0f));
                Assert.That(settings.WeightFor(CharacterFootPose.Run), Is.EqualTo(0f), "a weight that is not a number is not applied");
                Assert.That(settings.WeightFor(CharacterFootPose.Crouch), Is.EqualTo(0.25f));

                settings.SetWeight(CharacterFootPose.Prone, 0.5f);
                Assert.That(settings.WeightFor(CharacterFootPose.Prone), Is.EqualTo(0.5f));
                Assert.Throws<ArgumentOutOfRangeException>(() => settings.WeightFor((CharacterFootPose)99));
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        private static CharacterPoseParameters Parameters(
            float speed = CharacterPose.IdleSpeedValue,
            bool crouch = false,
            bool aim = false,
            int cover = CharacterPose.CoverNone,
            bool downed = false,
            bool dead = false,
            bool slide = false,
            bool swimming = false,
            int wallRun = CharacterPose.WallRunNone,
            int parkour = CharacterPose.ParkourNone)
        {
            return new CharacterPoseParameters(speed, crouch, aim, cover, downed, dead, CharacterPose.NoWeapon, slide, 0f, swimming, wallRun, parkour);
        }

        [Test]
        public void EachPoseOfTheParametersIsClassified()
        {
            Assert.That(CharacterFootPoses.Classify(Parameters(), false, false, false), Is.EqualTo(CharacterFootPose.Stand));
            Assert.That(CharacterFootPoses.Classify(Parameters(speed: 0.5f), false, false, false), Is.EqualTo(CharacterFootPose.Walk));
            Assert.That(CharacterFootPoses.Classify(Parameters(speed: CharacterPose.WalkSpeedValue), false, false, false), Is.EqualTo(CharacterFootPose.Walk));
            Assert.That(CharacterFootPoses.Classify(Parameters(speed: 1.5f), false, false, false), Is.EqualTo(CharacterFootPose.Run));
            Assert.That(CharacterFootPoses.Classify(Parameters(crouch: true), false, false, false), Is.EqualTo(CharacterFootPose.Crouch));
            Assert.That(CharacterFootPoses.Classify(Parameters(crouch: true, aim: true), false, false, false), Is.EqualTo(CharacterFootPose.Aim));
            Assert.That(CharacterFootPoses.Classify(Parameters(aim: true, cover: CharacterPose.CoverLow), false, false, false), Is.EqualTo(CharacterFootPose.Cover));
            Assert.That(CharacterFootPoses.Classify(Parameters(crouch: true, slide: true), false, false, false), Is.EqualTo(CharacterFootPose.Slide));
            Assert.That(CharacterFootPoses.Classify(Parameters(swimming: true), false, false, false), Is.EqualTo(CharacterFootPose.Swim));
            Assert.That(CharacterFootPoses.Classify(Parameters(wallRun: CharacterPose.WallRunLeft), false, false, false), Is.EqualTo(CharacterFootPose.WallRun));
            Assert.That(CharacterFootPoses.Classify(Parameters(parkour: CharacterPose.ParkourLedgeHang), false, false, false), Is.EqualTo(CharacterFootPose.Parkour));
            Assert.That(CharacterFootPoses.Classify(Parameters(downed: true), false, false, false), Is.EqualTo(CharacterFootPose.Downed));
            Assert.That(CharacterFootPoses.Classify(Parameters(dead: true), false, true, false), Is.EqualTo(CharacterFootPose.Dead), "death wins over an emote");
            Assert.That(CharacterFootPoses.Classify(Parameters(speed: 0.5f), true, false, false), Is.EqualTo(CharacterFootPose.Riding));
            Assert.That(CharacterFootPoses.Classify(Parameters(speed: 0.5f), true, true, false), Is.EqualTo(CharacterFootPose.Emote));
            Assert.That(CharacterFootPoses.Classify(Parameters(), false, false, true), Is.EqualTo(CharacterFootPose.Prone));
        }

        [Test]
        public void ProneComesAfterTheMovesOffTheGroundAndBeforeThePosesOnIt()
        {
            Assert.That(CharacterFootPoses.Classify(Parameters(speed: 0.5f), false, false, true), Is.EqualTo(CharacterFootPose.Prone), "a crawl is not a walk");
            Assert.That(CharacterFootPoses.Classify(Parameters(speed: 1.5f), false, false, true), Is.EqualTo(CharacterFootPose.Prone));
            Assert.That(CharacterFootPoses.Classify(Parameters(crouch: true), false, false, true), Is.EqualTo(CharacterFootPose.Prone));
            Assert.That(CharacterFootPoses.Classify(Parameters(crouch: true, aim: true), false, false, true), Is.EqualTo(CharacterFootPose.Prone));
            Assert.That(CharacterFootPoses.Classify(Parameters(aim: true, cover: CharacterPose.CoverLow), false, false, true), Is.EqualTo(CharacterFootPose.Prone));

            Assert.That(CharacterFootPoses.Classify(Parameters(slide: true), false, false, true), Is.EqualTo(CharacterFootPose.Slide));
            Assert.That(CharacterFootPoses.Classify(Parameters(parkour: CharacterPose.ParkourLedgeHang), false, false, true), Is.EqualTo(CharacterFootPose.Parkour));
            Assert.That(CharacterFootPoses.Classify(Parameters(wallRun: CharacterPose.WallRunLeft), false, false, true), Is.EqualTo(CharacterFootPose.WallRun));
            Assert.That(CharacterFootPoses.Classify(Parameters(swimming: true), false, false, true), Is.EqualTo(CharacterFootPose.Swim));
            Assert.That(CharacterFootPoses.Classify(Parameters(), true, false, true), Is.EqualTo(CharacterFootPose.Riding));
            Assert.That(CharacterFootPoses.Classify(Parameters(), false, true, true), Is.EqualTo(CharacterFootPose.Emote));
            Assert.That(CharacterFootPoses.Classify(Parameters(downed: true), false, false, true), Is.EqualTo(CharacterFootPose.Downed));
            Assert.That(CharacterFootPoses.Classify(Parameters(dead: true), false, false, true), Is.EqualTo(CharacterFootPose.Dead));
        }

        [Test]
        public void AProneNetworkBodyTurnsTheFootIkOff()
        {
            var body = CreateNetworkBody(out var source, out var animator);
            var settings = ScriptableObject.CreateInstance<CharacterFootPlacementSettings>();
            try
            {
                animator.FootPlacement = settings;
                animator.TryBind();
                animator.RigPrefab = _rigPrefab;
                Assert.That(animator.BuildRig(), Is.True);

                animator.Refresh(DeltaSeconds);
                Assert.That(animator.FootPose, Is.EqualTo(CharacterFootPose.Stand));
                Assert.That(animator.FootTargetWeight, Is.EqualTo(1f));

                source.IsProne = true;
                source.Crouching = true;
                animator.Refresh(DeltaSeconds);
                Assert.That(animator.FootPose, Is.EqualTo(CharacterFootPose.Prone));
                Assert.That(animator.FootTargetWeight, Is.EqualTo(0f));

                source.IsProne = false;
                source.Crouching = false;
                animator.Refresh(DeltaSeconds);
                Assert.That(animator.FootPose, Is.EqualTo(CharacterFootPose.Stand), "the feet are planted again after getting up");
                Assert.That(animator.FootTargetWeight, Is.EqualTo(1f));
            }
            finally
            {
                animator.Dismantle();
                Object.DestroyImmediate(body);
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void ThePoseOfTheBodySetsTheFootWeight()
        {
            var motor = _player.AddComponent<FakeCharacterMotorStateSource>();
            motor.State = FakeCharacterMotorStateSource.Motor();
            var settings = BuildRigWithFootSettings(_rigPrefab);
            try
            {
                _animator.Refresh(DeltaSeconds);
                Assert.That(_animator.FootPose, Is.EqualTo(CharacterFootPose.Stand));
                Assert.That(_animator.FootTargetWeight, Is.EqualTo(1f));

                settings.SetWeight(CharacterFootPose.Stand, 0.25f);
                _animator.Refresh(DeltaSeconds);
                Assert.That(_animator.FootTargetWeight, Is.EqualTo(0.25f), "the weight is read from the settings every frame");

                _mover.Tick(Vector2.zero, false, true, false, DeltaSeconds);
                _animator.Refresh(DeltaSeconds);
                Assert.That(_animator.FootPose, Is.EqualTo(CharacterFootPose.Crouch));
                Assert.That(_animator.FootTargetWeight, Is.EqualTo(1f));

                motor.State = FakeCharacterMotorStateSource.Motor(swimming: true);
                _animator.Refresh(DeltaSeconds);
                Assert.That(_animator.FootPose, Is.EqualTo(CharacterFootPose.Swim));
                Assert.That(_animator.FootTargetWeight, Is.EqualTo(0f));

                motor.State = FakeCharacterMotorStateSource.Motor();
                _damageable.Kill();
                _animator.Refresh(DeltaSeconds);
                Assert.That(_animator.FootPose, Is.EqualTo(CharacterFootPose.Dead));
                Assert.That(_animator.FootTargetWeight, Is.EqualTo(0f));
            }
            finally
            {
                _animator.Dismantle();
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void TheOwnFirstPersonBodyTurnsTheFootIkOff()
        {
            var view = _player.AddComponent<ViewRig>();
            view.Initialize(_eye, _camera);
            view.Mode = ViewMode.FirstPerson;
            view.ApplyBodyVisibility(true);
            var settings = BuildRigWithFootSettings(_rigPrefab);
            try
            {
                _animator.Refresh(DeltaSeconds);
                Assert.That(_animator.FootPose, Is.EqualTo(CharacterFootPose.Stand));
                Assert.That(_animator.FootTargetWeight, Is.EqualTo(0f), "only the shadow of the body is drawn");

                view.Mode = ViewMode.ThirdPerson;
                view.ApplyBodyVisibility(true);
                _animator.Refresh(DeltaSeconds);
                Assert.That(_animator.FootTargetWeight, Is.EqualTo(1f));
            }
            finally
            {
                _animator.Dismantle();
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void ACharacterFarFromTheCameraTurnsTheFootIkOff()
        {
            var settings = BuildRigWithFootSettings(_rigPrefab);
            var viewer = new GameObject("Viewer").AddComponent<Camera>();
            try
            {
                _animator.CullCamera = viewer;
                var cullDistance = _animator.FootRig.Settings.IkCullDistance;

                viewer.transform.position = _player.transform.position + new Vector3(0f, 0f, cullDistance - 1f);
                _animator.Refresh(DeltaSeconds);
                Assert.That(_animator.FootTargetWeight, Is.EqualTo(1f));

                viewer.transform.position = _player.transform.position + new Vector3(0f, 0f, cullDistance + 1f);
                _animator.Refresh(DeltaSeconds);
                Assert.That(_animator.FootPose, Is.EqualTo(CharacterFootPose.Stand));
                Assert.That(_animator.FootTargetWeight, Is.EqualTo(0f));
            }
            finally
            {
                _animator.Dismantle();
                Object.DestroyImmediate(viewer.gameObject);
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void TheRigDoesNotJumpUpAStep()
        {
            var body = CreateNetworkBody(out _, out var animator);
            try
            {
                animator.TryBind();
                animator.RigPrefab = _rigPrefab;
                Assert.That(animator.BuildRig(), Is.True);
                animator.Refresh(DeltaSeconds);
                Assert.That(animator.Rig.position.y, Is.EqualTo(0f).Within(1e-5f));

                // CharacterController の stepOffset やネットの位置の 1 tick で、当たりの体は段の高さを 1 フレームで上る。
                const float step = 0.3f;
                body.transform.position += new Vector3(0f, step, 0f);
                animator.Refresh(DeltaSeconds);

                var followed = step * (1f - Mathf.Exp(-FootPlacementSpec.DefaultHeightFollowSpeed * DeltaSeconds));
                Assert.That(animator.Rig.position.y, Is.EqualTo(followed).Within(1e-4f), "the rig starts to follow instead of jumping");
                Assert.That(animator.Rig.position.y, Is.LessThan(step / 2f));
                Assert.That(animator.VisualHeightOffset, Is.EqualTo(followed - step).Within(1e-4f));

                animator.Refresh(1f);
                Assert.That(animator.Rig.position.y, Is.EqualTo(step).Within(1e-3f), "the rig catches up with the body");

                body.transform.position += new Vector3(0f, FootPlacementSpec.DefaultSnapHeightDifference + 1f, 0f);
                animator.Refresh(DeltaSeconds);
                Assert.That(
                    animator.Rig.position.y,
                    Is.EqualTo(step + FootPlacementSpec.DefaultSnapHeightDifference + 1f).Within(1e-4f),
                    "a teleport is not smoothed");
                Assert.That(animator.Rig.localPosition, Is.EqualTo(new Vector3(0f, -1f, 0f)));
            }
            finally
            {
                animator.Dismantle();
                Object.DestroyImmediate(body);
            }
        }
    }
}
