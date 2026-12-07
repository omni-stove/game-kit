using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class VehicleSpecTests
    {
        private static readonly VehicleSeatSpec[] _threeSeats =
        {
            new VehicleSeatSpec(VehicleSeatRole.Driver),
            new VehicleSeatSpec(VehicleSeatRole.Passenger, VehicleSeatPose.Seated, VehicleCameraView.Seat, 120f),
            new VehicleSeatSpec(VehicleSeatRole.Gunner, VehicleSeatPose.Standing),
        };

        [Test]
        public void KeepsEveryValueItWasBuiltWith()
        {
            var parts = new[] { new VehiclePartSpec("engine", 2f), new VehiclePartSpec("fuel", 3f) };

            var spec = new VehicleSpec("jeep", 800, _threeSeats, parts, 3f, 7f, 2.5f);

            Assert.That(spec.Id, Is.EqualTo("jeep"));
            Assert.That(spec.MaxHealth, Is.EqualTo(800));
            Assert.That(spec.Seats, Is.EqualTo(_threeSeats));
            Assert.That(spec.DriverSeatIndex, Is.EqualTo(0));
            Assert.That(spec.Parts.Count, Is.EqualTo(2));
            Assert.That(spec.FindPart("fuel").DamageMultiplier, Is.EqualTo(3f));
            Assert.That(spec.FindPart("wheel"), Is.Null);
            Assert.That(spec.EnterRange, Is.EqualTo(3f));
            Assert.That(spec.ChaseDistance, Is.EqualTo(7f));
            Assert.That(spec.ChaseHeight, Is.EqualTo(2.5f));
        }

        [Test]
        public void DefaultsLeavePartsEmpty()
        {
            var spec = new VehicleSpec(VehicleSpec.DefaultId, VehicleSpec.DefaultMaxHealth, new[] { new VehicleSeatSpec(VehicleSeatRole.Gunner) });

            Assert.That(spec.Parts, Is.Empty);
            Assert.That(spec.DriverSeatIndex, Is.EqualTo(-1), "a mounted gun has no driver");
            Assert.That(spec.EnterRange, Is.EqualTo(VehicleSpec.DefaultEnterRange));
            Assert.That(spec.ChaseDistance, Is.EqualTo(VehicleSpec.DefaultChaseDistance));
            Assert.That(spec.ChaseHeight, Is.EqualTo(VehicleSpec.DefaultChaseHeight));
        }

        [Test]
        public void GettingInAndOutIsInstantUnlessTheGameGivesItTime()
        {
            var instant = new VehicleSpec("jeep", 800, _threeSeats);
            Assert.That(instant.EnterSeconds, Is.EqualTo(0f));
            Assert.That(instant.ExitSeconds, Is.EqualTo(0f));

            var timed = new VehicleSpec("jeep", 800, _threeSeats, enterSeconds: 1.5f, exitSeconds: 0.75f);
            Assert.That(timed.EnterSeconds, Is.EqualTo(1.5f));
            Assert.That(timed.ExitSeconds, Is.EqualTo(0.75f));

            Assert.Throws<ArgumentOutOfRangeException>(() => new VehicleSpec("jeep", 800, _threeSeats, enterSeconds: -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VehicleSpec("jeep", 800, _threeSeats, enterSeconds: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VehicleSpec("jeep", 800, _threeSeats, exitSeconds: float.PositiveInfinity));
        }

        [Test]
        public void TheSeatListIsCopied()
        {
            var seats = new[] { new VehicleSeatSpec(VehicleSeatRole.Driver) };
            var spec = new VehicleSpec("car", 100, seats);

            seats[0] = new VehicleSeatSpec(VehicleSeatRole.Passenger);

            Assert.That(spec.Seats[0].Role, Is.EqualTo(VehicleSeatRole.Driver));
        }

        [Test]
        public void RejectsInvalidValues()
        {
            var seats = new[] { new VehicleSeatSpec(VehicleSeatRole.Driver) };

            Assert.Throws<ArgumentException>(() => new VehicleSpec("", 100, seats));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VehicleSpec("car", 0, seats));
            Assert.Throws<ArgumentNullException>(() => new VehicleSpec("car", 100, null));
            Assert.Throws<ArgumentException>(() => new VehicleSpec("car", 100, Array.Empty<VehicleSeatSpec>()));
            Assert.Throws<ArgumentException>(() => new VehicleSpec("car", 100, new VehicleSeatSpec[] { null }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VehicleSpec("car", 100, seats, enterRange: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VehicleSpec("car", 100, seats, enterRange: float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VehicleSpec("car", 100, seats, chaseDistance: -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VehicleSpec("car", 100, seats, chaseHeight: float.NaN));
        }

        [Test]
        public void AVehicleHasAtMostOneDriverSeat()
        {
            var seats = new[] { new VehicleSeatSpec(VehicleSeatRole.Driver), new VehicleSeatSpec(VehicleSeatRole.Driver) };

            Assert.Throws<ArgumentException>(() => new VehicleSpec("car", 100, seats));
        }

        [Test]
        public void PartIdsMustNotRepeat()
        {
            var seats = new[] { new VehicleSeatSpec(VehicleSeatRole.Driver) };
            var parts = new[] { new VehiclePartSpec("engine", 1f), new VehiclePartSpec("engine", 2f) };

            Assert.Throws<ArgumentException>(() => new VehicleSpec("car", 100, seats, parts: parts));
            Assert.Throws<ArgumentException>(() => new VehicleSpec("car", 100, seats, parts: new VehiclePartSpec[] { null }));
        }

        [Test]
        public void SeatSpecDefaultsAndValidation()
        {
            var seat = new VehicleSeatSpec(VehicleSeatRole.Passenger);

            Assert.That(seat.Pose, Is.EqualTo(VehicleSeatSpec.DefaultPose));
            Assert.That(seat.CameraView, Is.EqualTo(VehicleSeatSpec.DefaultCameraView));
            Assert.That(seat.OwnWeaponArcDegrees, Is.EqualTo(VehicleSeatSpec.DefaultOwnWeaponArcDegrees));
            Assert.That(seat.CrouchesRider, Is.True);
            Assert.That(new VehicleSeatSpec(VehicleSeatRole.Gunner, VehicleSeatPose.Standing).CrouchesRider, Is.False);
            Assert.That(new VehicleSeatSpec(VehicleSeatRole.Passenger, VehicleSeatPose.Hidden).CrouchesRider, Is.True);

            Assert.Throws<ArgumentOutOfRangeException>(() => new VehicleSeatSpec((VehicleSeatRole)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VehicleSeatSpec(VehicleSeatRole.Driver, (VehicleSeatPose)99));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new VehicleSeatSpec(VehicleSeatRole.Driver, VehicleSeatPose.Seated, (VehicleCameraView)99));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new VehicleSeatSpec(VehicleSeatRole.Passenger, VehicleSeatPose.Seated, VehicleCameraView.Chase, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new VehicleSeatSpec(VehicleSeatRole.Passenger, VehicleSeatPose.Seated, VehicleCameraView.Chase, 361f));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new VehicleSeatSpec(VehicleSeatRole.Passenger, VehicleSeatPose.Seated, VehicleCameraView.Chase, float.NaN));
        }

        [Test]
        public void PartSpecValidation()
        {
            Assert.Throws<ArgumentException>(() => new VehiclePartSpec("", 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VehiclePartSpec("engine", -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VehiclePartSpec("engine", float.NaN));
            Assert.That(new VehiclePartSpec("armor", 0f).DamageMultiplier, Is.Zero);
        }

        [Test]
        public void TheOwnWeaponArcIsCenteredOnTheSeatFront()
        {
            var seat = new VehicleSeatSpec(VehicleSeatRole.Passenger, VehicleSeatPose.Seated, VehicleCameraView.Seat, 120f, 2f);

            Assert.That(seat.CanFireOwnWeapon, Is.True);
            Assert.That(seat.OwnWeaponSpreadMultiplier, Is.EqualTo(2f));
            Assert.That(seat.AllowsOwnWeaponAt(0f), Is.True);
            Assert.That(seat.AllowsOwnWeaponAt(60f), Is.True);
            Assert.That(seat.AllowsOwnWeaponAt(-60f), Is.True);
            Assert.That(seat.AllowsOwnWeaponAt(61f), Is.False);
            Assert.That(seat.AllowsOwnWeaponAt(180f), Is.False);
            Assert.That(seat.AllowsOwnWeaponAt(360f), Is.True, "angles wrap");

            var all = new VehicleSeatSpec(VehicleSeatRole.Passenger, VehicleSeatPose.Seated, VehicleCameraView.Seat, 360f);
            Assert.That(all.AllowsOwnWeaponAt(180f), Is.True);

            var none = new VehicleSeatSpec(VehicleSeatRole.Passenger);
            Assert.That(none.CanFireOwnWeapon, Is.False);
            Assert.That(none.AllowsOwnWeaponAt(0f), Is.False);
            Assert.That(none.OwnWeaponSpreadMultiplier, Is.EqualTo(VehicleSeatSpec.DefaultOwnWeaponSpreadMultiplier));

            var driver = new VehicleSeatSpec(VehicleSeatRole.Driver, VehicleSeatPose.Seated, VehicleCameraView.Chase, 120f);
            Assert.That(driver.CanFireOwnWeapon, Is.False, "the driver keeps both hands on the controls");
            Assert.That(driver.AllowsOwnWeaponAt(0f), Is.False);

            Assert.Throws<ArgumentOutOfRangeException>(() => seat.AllowsOwnWeaponAt(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new VehicleSeatSpec(VehicleSeatRole.Passenger, VehicleSeatPose.Seated, VehicleCameraView.Seat, 90f, 0.5f));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new VehicleSeatSpec(VehicleSeatRole.Passenger, VehicleSeatPose.Seated, VehicleCameraView.Seat, 90f, float.PositiveInfinity));
        }

        [Test]
        public void TheOwnWeaponArcTurnsAroundItsCenter()
        {
            var rear = new VehicleSeatSpec(VehicleSeatRole.Passenger, VehicleSeatPose.Seated, VehicleCameraView.Chase, 300f, 1.5f, 180f);

            Assert.That(rear.OwnWeaponArcCenterDegrees, Is.EqualTo(180f));
            Assert.That(rear.AllowsOwnWeaponAt(180f), Is.True, "behind");
            Assert.That(rear.AllowsOwnWeaponAt(-180f), Is.True, "angles wrap");
            Assert.That(rear.AllowsOwnWeaponAt(90f), Is.True, "beside");
            Assert.That(rear.AllowsOwnWeaponAt(-90f), Is.True);
            Assert.That(rear.AllowsOwnWeaponAt(30f), Is.True, "the arc reaches 150 degrees either way from the center");
            Assert.That(rear.AllowsOwnWeaponAt(29f), Is.False);
            Assert.That(rear.AllowsOwnWeaponAt(-29f), Is.False);
            Assert.That(rear.AllowsOwnWeaponAt(0f), Is.False, "not forward");

            var right = new VehicleSeatSpec(VehicleSeatRole.Passenger, VehicleSeatPose.Seated, VehicleCameraView.Seat, 90f, 1.5f, 90f);
            Assert.That(right.AllowsOwnWeaponAt(45f), Is.True);
            Assert.That(right.AllowsOwnWeaponAt(135f), Is.True);
            Assert.That(right.AllowsOwnWeaponAt(0f), Is.False);
            Assert.That(right.AllowsOwnWeaponAt(-90f), Is.False);

            var all = new VehicleSeatSpec(VehicleSeatRole.Passenger, VehicleSeatPose.Seated, VehicleCameraView.Seat, 360f, 1.5f, 180f);
            Assert.That(all.AllowsOwnWeaponAt(0f), Is.True, "a full circle ignores the center");

            Assert.That(new VehicleSeatSpec(VehicleSeatRole.Passenger).OwnWeaponArcCenterDegrees, Is.EqualTo(VehicleSeatSpec.DefaultOwnWeaponArcCenterDegrees));
            Assert.That(VehicleSeatSpec.DefaultOwnWeaponArcCenterDegrees, Is.EqualTo(0f));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new VehicleSeatSpec(VehicleSeatRole.Passenger, VehicleSeatPose.Seated, VehicleCameraView.Seat, 90f, 1.5f, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new VehicleSeatSpec(VehicleSeatRole.Passenger, VehicleSeatPose.Seated, VehicleCameraView.Seat, 90f, 1.5f, float.PositiveInfinity));
        }
    }
}
