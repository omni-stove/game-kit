using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class FaceViewAnglesTests
    {
        private const float _tolerance = 1e-3f;

        private static readonly Vector3 _face = new Vector3(1f, 2f, 3f);

        [Test]
        public void ACameraInFrontIsZero()
        {
            var view = Of(_face + new Vector3(0f, 0f, 5f));

            Assert.That(view.Yaw, Is.EqualTo(0f).Within(_tolerance));
            Assert.That(view.Pitch, Is.EqualTo(0f).Within(_tolerance));
        }

        [Test]
        public void TheCharactersRightIsPositiveYaw()
        {
            // Unity の座標で +Z を向いた顔の右は +X。
            Assert.That(Of(_face + new Vector3(5f, 0f, 0f)).Yaw, Is.EqualTo(90f).Within(_tolerance));
            Assert.That(Of(_face + new Vector3(-5f, 0f, 0f)).Yaw, Is.EqualTo(-90f).Within(_tolerance));
            Assert.That(Of(_face + new Vector3(5f, 0f, 5f)).Yaw, Is.EqualTo(45f).Within(_tolerance));
            Assert.That(Math.Abs(Of(_face + new Vector3(0f, 0f, -5f)).Yaw), Is.EqualTo(180f).Within(_tolerance));
        }

        [Test]
        public void AboveIsPositivePitch()
        {
            Assert.That(Of(_face + new Vector3(0f, 5f, 5f)).Pitch, Is.EqualTo(45f).Within(_tolerance));
            Assert.That(Of(_face + new Vector3(0f, -5f, 5f)).Pitch, Is.EqualTo(-45f).Within(_tolerance));
            Assert.That(Of(_face + new Vector3(0f, 5f, 0f)).Pitch, Is.EqualTo(90f).Within(_tolerance));
        }

        [Test]
        public void TheAnglesFollowTheFacesTurn()
        {
            // 右 (+X) を向いた顔の正面にカメラを置くと 0、元の正面 (+Z) は顔の左になる。
            var turned = FaceViewAngles.Of(_face, Vector3.UnitX, Vector3.UnitY, _face + new Vector3(4f, 0f, 0f));
            var formerFront = FaceViewAngles.Of(_face, Vector3.UnitX, Vector3.UnitY, _face + new Vector3(0f, 0f, 4f));

            Assert.That(turned.Yaw, Is.EqualTo(0f).Within(_tolerance));
            Assert.That(formerFront.Yaw, Is.EqualTo(-90f).Within(_tolerance));
        }

        [Test]
        public void ATiltedUpIsSquaredToTheForward()
        {
            // 骨の上の軸が前へ少し傾いていても、前に直交する上を作り直して測る。
            var view = FaceViewAngles.Of(_face, Vector3.UnitZ * 2f, new Vector3(0f, 1f, 0.5f), _face + new Vector3(3f, 0f, 3f));

            Assert.That(view.Yaw, Is.EqualTo(45f).Within(_tolerance));
            Assert.That(view.Pitch, Is.EqualTo(0f).Within(_tolerance));
        }

        [Test]
        public void ACameraOnTheFaceIsTheFront()
        {
            Assert.That(Of(_face), Is.EqualTo(FaceViewAngles.Front));
        }

        [Test]
        public void BadDirectionsAreRefused()
        {
            Assert.Throws<ArgumentException>(() => FaceViewAngles.Of(_face, Vector3.Zero, Vector3.UnitY, Vector3.One));
            Assert.Throws<ArgumentException>(() => FaceViewAngles.Of(_face, Vector3.UnitZ, Vector3.UnitZ, Vector3.One));
            Assert.Throws<ArgumentException>(() => FaceViewAngles.Of(_face, new Vector3(float.NaN, 0f, 1f), Vector3.UnitY, Vector3.One));
            Assert.Throws<ArgumentException>(() => FaceViewAngles.Of(_face, Vector3.UnitZ, Vector3.UnitY, new Vector3(float.PositiveInfinity, 0f, 0f)));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FaceViewAngles(181f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FaceViewAngles(0f, -91f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FaceViewAngles(float.NaN, 0f));
        }

        private static FaceViewAngles Of(Vector3 camera)
        {
            return FaceViewAngles.Of(_face, Vector3.UnitZ, Vector3.UnitY, camera);
        }
    }
}
