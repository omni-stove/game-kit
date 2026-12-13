using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CameraFacingRotationTests
    {
        private const float _tolerance = 1e-4f;

        private static readonly float _degrees = (float)(Math.PI / 180.0);

        // 右へ 30 度振り、45 度見下ろし、10 度ロールしたカメラ。Unity の Euler と同じく Z、X、Y の順に回す。
        private static readonly Quaternion _tiltedCamera = Euler(45f, 30f, 10f);

        private static readonly Quaternion _current = Euler(0f, 123f, 0f);

        [Test]
        public void YAxisKeepsTheBarUprightUnderATiltedCamera()
        {
            var rotation = CameraFacingRotation.Rotation(CameraFacing.YAxis, _tiltedCamera, _current);

            AssertDirection(Vector3.Transform(Vector3.UnitY, rotation), Vector3.UnitY);
            var flatCamera = Vector3.Transform(Vector3.UnitZ, _tiltedCamera);
            flatCamera.Y = 0f;
            AssertDirection(Vector3.Transform(Vector3.UnitZ, rotation), Vector3.Normalize(flatCamera));
            AssertDirection(Vector3.Transform(Vector3.UnitZ, rotation), new Vector3((float)Math.Sin(30f * _degrees), 0f, (float)Math.Cos(30f * _degrees)));
        }

        [Test]
        public void YAxisUnderACameraLookingStraightDownFacesTheScreenUp()
        {
            var down = Euler(90f, 30f, 0f);

            var rotation = CameraFacingRotation.Rotation(CameraFacing.YAxis, down, _current);

            AssertDirection(Vector3.Transform(Vector3.UnitY, rotation), Vector3.UnitY);
            var screenUp = Vector3.Transform(Vector3.UnitY, down);
            screenUp.Y = 0f;
            AssertDirection(Vector3.Transform(Vector3.UnitZ, rotation), Vector3.Normalize(screenUp));
        }

        [Test]
        public void MatchCameraTakesTheCameraRotation()
        {
            var rotation = CameraFacingRotation.Rotation(CameraFacing.MatchCamera, _tiltedCamera, _current);

            AssertSameRotation(rotation, _tiltedCamera);
        }

        [Test]
        public void MatchCameraNormalizesAScaledRotation()
        {
            var scaled = Quaternion.Multiply(_tiltedCamera, 2f);

            var rotation = CameraFacingRotation.Rotation(CameraFacing.MatchCamera, scaled, _current);

            AssertSameRotation(rotation, _tiltedCamera);
            Assert.That(rotation.Length(), Is.EqualTo(1f).Within(_tolerance));
        }

        [Test]
        public void NoneKeepsTheCurrentRotation()
        {
            Assert.That(CameraFacingRotation.Rotation(CameraFacing.None, _tiltedCamera, _current), Is.EqualTo(_current));
            Assert.That(CameraFacingRotation.Rotation(CameraFacing.None, default, _current), Is.EqualTo(_current), "the camera is not read");
        }

        [Test]
        public void RefusesAnUnknownFacingOrABrokenCameraRotation()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraFacingRotation.Rotation((CameraFacing)99, _tiltedCamera, _current));
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraFacingRotation.Rotation(CameraFacing.MatchCamera, default, _current));
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraFacingRotation.Rotation(CameraFacing.YAxis, new Quaternion(float.NaN, 0f, 0f, 1f), _current));
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraFacingRotation.Rotation(CameraFacing.YAxis, new Quaternion(float.PositiveInfinity, 0f, 0f, 1f), _current));
        }

        private static Quaternion Euler(float pitch, float yaw, float roll)
        {
            var z = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, roll * _degrees);
            var x = Quaternion.CreateFromAxisAngle(Vector3.UnitX, pitch * _degrees);
            var y = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw * _degrees);

            // Concatenate(a, b) は a の後に b を回す。
            return Quaternion.Concatenate(Quaternion.Concatenate(z, x), y);
        }

        private static void AssertDirection(Vector3 actual, Vector3 expected)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(_tolerance), $"{actual} should be {expected}");
        }

        // q と -q は同じ回転なので、内積の大きさで比べる。
        private static void AssertSameRotation(Quaternion actual, Quaternion expected)
        {
            Assert.That(Math.Abs(Quaternion.Dot(Quaternion.Normalize(actual), Quaternion.Normalize(expected))), Is.EqualTo(1f).Within(_tolerance));
        }
    }
}
