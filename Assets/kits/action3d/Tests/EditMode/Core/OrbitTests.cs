using System;
using System.Numerics;
using GameKit.World;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    public sealed class OrbitTests
    {
        private const float _tolerance = 1e-4f;

        private static readonly Vector3 _focus = new Vector3(0f, 1f, 0f);

        // 真後ろを水平に見る。焦点からカメラへの向きは -Z になる。
        private static readonly OrbitSpec _level = new OrbitSpec(startPitch: 0f);

        private static Stage StageWith(params Aabb3[] blocks)
        {
            return new Stage(blocks, null, null, Vector3.Zero, -20f);
        }

        private static Aabb3 Box(float minX, float minY, float minZ, float maxX, float maxY, float maxZ)
        {
            return new Aabb3(new Vector3(minX, minY, minZ), new Vector3(maxX, maxY, maxZ));
        }

        [TestCase(0f, 0f)]
        [TestCase(180f, 180f)]
        [TestCase(-180f, 180f)]
        [TestCase(190f, -170f)]
        [TestCase(-190f, 170f)]
        [TestCase(720f, 0f)]
        [TestCase(-450f, -90f)]
        public void TheCameraYawIsWrappedLikeThePlayerFacing(float yaw, float wrapped)
        {
            var orbit = new Orbit(OrbitSpec.Default);
            var player = new Player(Spec.Default, Vector3.Zero, yaw);

            orbit.Reset(yaw);

            Assert.That(Player.NormalizeAngle(yaw), Is.EqualTo(wrapped).Within(_tolerance));
            Assert.That(orbit.Yaw, Is.EqualTo(wrapped).Within(_tolerance));
            Assert.That(player.Facing, Is.EqualTo(wrapped).Within(_tolerance));
        }

        [Test]
        public void ANewOrbitLooksAlongPlusZFromTheStartPitch()
        {
            var orbit = new Orbit(OrbitSpec.Default);

            Assert.That(orbit.Yaw, Is.EqualTo(0f));
            Assert.That(orbit.Pitch, Is.EqualTo(20f));
            Assert.That(orbit.Forward.Z, Is.EqualTo(1f).Within(_tolerance));
            Assert.Throws<ArgumentNullException>(() => new Orbit(null));
        }

        [Test]
        public void AFullStickTurnsByTheRateTimesTheSeconds()
        {
            var orbit = new Orbit(OrbitSpec.Default);

            orbit.Turn(new Vector2(1f, 0f), Vector2.Zero, 0.5f);

            Assert.That(orbit.Yaw, Is.EqualTo(90f).Within(_tolerance), "180 degrees a second for half a second");
            Assert.That(orbit.Pitch, Is.EqualTo(20f));
        }

        [Test]
        public void ThePointerTurnsByItsMovementWithoutTheSeconds()
        {
            var orbit = new Orbit(OrbitSpec.Default);

            orbit.Turn(Vector2.Zero, new Vector2(100f, 0f), 0.5f);
            Assert.That(orbit.Yaw, Is.EqualTo(15f).Within(_tolerance), "0.15 degrees for each unit the mouse moved");

            orbit.Turn(Vector2.Zero, new Vector2(100f, 0f), 0f);
            Assert.That(orbit.Yaw, Is.EqualTo(30f).Within(_tolerance), "a frame of no time still turns by what the mouse moved");
        }

        [Test]
        public void PushingUpLooksUpUnlessThePitchIsInverted()
        {
            var orbit = new Orbit(OrbitSpec.Default);
            orbit.Turn(new Vector2(0f, 1f), Vector2.Zero, 0.05f);
            Assert.That(orbit.Pitch, Is.EqualTo(11f).Within(_tolerance), "9 degrees lower than the start of 20");

            var inverted = new Orbit(new OrbitSpec(invertPitch: true));
            inverted.Turn(new Vector2(0f, 1f), Vector2.Zero, 0.05f);
            Assert.That(inverted.Pitch, Is.EqualTo(29f).Within(_tolerance));
        }

        [Test]
        public void ThePitchStopsAtItsLimitsAndTheYawWrapsAround()
        {
            var orbit = new Orbit(OrbitSpec.Default);

            orbit.Turn(new Vector2(0f, -1f), Vector2.Zero, 1f);
            Assert.That(orbit.Pitch, Is.EqualTo(70f));
            orbit.Turn(new Vector2(0f, 1f), Vector2.Zero, 1f);
            Assert.That(orbit.Pitch, Is.EqualTo(-20f));

            orbit.Reset(170f);
            Assert.That(orbit.Pitch, Is.EqualTo(20f), "resetting puts the pitch back to the start");
            orbit.Turn(Vector2.Zero, new Vector2(200f, 0f), 0f);
            Assert.That(orbit.Yaw, Is.EqualTo(-160f).Within(_tolerance), "170 + 30 is 200, which is -160");
        }

        [Test]
        public void InputThatIsNotANumberDoesNotTurn()
        {
            var orbit = new Orbit(OrbitSpec.Default);

            orbit.Turn(new Vector2(float.NaN, 1f), new Vector2(float.PositiveInfinity, 0f), 1f);
            orbit.Turn(new Vector2(1f, 0f), Vector2.Zero, float.PositiveInfinity);
            orbit.Reset(float.NaN);

            Assert.That(orbit.Yaw, Is.EqualTo(0f));
            Assert.That(orbit.Pitch, Is.EqualTo(20f));
        }

        [Test]
        public void TheCameraSitsBehindAndAboveTheFocus()
        {
            var orbit = new Orbit(new OrbitSpec(startPitch: 30f));

            var offset = orbit.Offset(_focus, StageWith());

            Assert.That(offset.Length(), Is.EqualTo(6f).Within(_tolerance));
            Assert.That(offset.Z, Is.EqualTo(-6f * (float)Math.Cos(Math.PI / 6.0)).Within(_tolerance));
            Assert.That(offset.Y, Is.EqualTo(3f).Within(_tolerance));
            Assert.That(offset.X, Is.EqualTo(0f).Within(_tolerance));
        }

        [Test]
        public void AWallBehindPullsTheCameraInFrontOfIt()
        {
            var orbit = new Orbit(_level);

            var reach = orbit.Reach(_focus, StageWith(Box(-5f, -1f, -4f, 5f, 5f, -3f)));

            Assert.That(reach, Is.EqualTo(2.75f).Within(_tolerance), "the wall is 3 behind and the margin is 0.25");
        }

        [Test]
        public void TheNearestOfSeveralWallsIsUsed()
        {
            var orbit = new Orbit(_level);

            var reach = orbit.Reach(_focus, StageWith(Box(-5f, -1f, -5f, 5f, 5f, -4.5f), Box(-5f, -1f, -2.5f, 5f, 5f, -2f)));

            Assert.That(reach, Is.EqualTo(1.75f).Within(_tolerance));
        }

        [Test]
        public void AWallRightBehindStillKeepsTheShortestDistance()
        {
            var orbit = new Orbit(_level);

            var reach = orbit.Reach(_focus, StageWith(Box(-5f, -1f, -1f, 5f, 5f, -0.5f)));

            Assert.That(reach, Is.EqualTo(0.6f));
        }

        [Test]
        public void BoxesBesideTheLineOrAroundTheFocusDoNotPullTheCameraIn()
        {
            var orbit = new Orbit(_level);

            Assert.That(orbit.Reach(_focus, StageWith(Box(2f, -1f, -10f, 4f, 5f, -1f))), Is.EqualTo(6f), "beside the line");
            Assert.That(orbit.Reach(_focus, StageWith(Box(-1f, 0f, -1f, 1f, 2f, 1f))), Is.EqualTo(6f), "around the focus");
            Assert.That(orbit.Reach(_focus, StageWith(Box(-5f, -1f, -20f, 5f, 5f, -10f))), Is.EqualTo(6f), "farther than the camera");
        }

        [Test]
        public void AMovingPlatformBehindPullsTheCameraIn()
        {
            var orbit = new Orbit(_level);
            var platform = new MovingPlatform("lift", new Vector3(2f, 2f, 1f), new[] { new Vector3(0f, 1f, -2f), new Vector3(0f, 5f, -2f) }, 1f);
            var stage = new Stage(null, new[] { platform }, null, Vector3.Zero, -20f);

            Assert.That(orbit.Reach(_focus, stage), Is.EqualTo(1.25f).Within(_tolerance));
        }

        [Test]
        public void CastFindsTheNearFaceOfABox()
        {
            var box = Box(-1f, -1f, 2f, 1f, 1f, 4f);

            Assert.That(Orbit.Cast(Vector3.Zero, Vector3.UnitZ, box, out var hit), Is.True);
            Assert.That(hit, Is.EqualTo(2f).Within(_tolerance));
            Assert.That(Orbit.Cast(Vector3.Zero, -Vector3.UnitZ, box, out _), Is.False, "the box is the other way");
            Assert.That(Orbit.Cast(new Vector3(0f, 0f, 3f), Vector3.UnitZ, box, out _), Is.False, "starting inside the box");
            Assert.That(Orbit.Cast(new Vector3(1f, 0f, 0f), Vector3.UnitZ, box, out _), Is.False, "grazing a face is not a hit");
        }
    }
}
