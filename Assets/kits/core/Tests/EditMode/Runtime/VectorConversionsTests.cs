using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed class VectorConversionsTests
    {
        [Test]
        public void NumericsVector3ToUnityKeepsComponents()
        {
            var unity = new System.Numerics.Vector3(1.5f, -2f, 3.25f).ToUnity();

            Assert.That(unity.x, Is.EqualTo(1.5f));
            Assert.That(unity.y, Is.EqualTo(-2f));
            Assert.That(unity.z, Is.EqualTo(3.25f));
        }

        [Test]
        public void PaletteColorToUnityKeepsComponentsAndIsOpaque()
        {
            var unity = new GameKit.Core.PaletteColor(0.2f, 0.5f, 0.95f).ToUnity();

            Assert.That(unity, Is.EqualTo(new UnityEngine.Color(0.2f, 0.5f, 0.95f, 1f)));
        }

        [Test]
        public void UnityVector3ToNumericsKeepsComponents()
        {
            var numerics = new UnityEngine.Vector3(-4f, 0.5f, 7f).ToNumerics();

            Assert.That(numerics.X, Is.EqualTo(-4f));
            Assert.That(numerics.Y, Is.EqualTo(0.5f));
            Assert.That(numerics.Z, Is.EqualTo(7f));
        }

        [Test]
        public void NumericsQuaternionToUnityKeepsComponents()
        {
            var unity = new System.Numerics.Quaternion(0.1f, -0.2f, 0.3f, 0.9f).ToUnity();

            Assert.That(unity.x, Is.EqualTo(0.1f));
            Assert.That(unity.y, Is.EqualTo(-0.2f));
            Assert.That(unity.z, Is.EqualTo(0.3f));
            Assert.That(unity.w, Is.EqualTo(0.9f));
        }

        [Test]
        public void UnityQuaternionToNumericsKeepsComponents()
        {
            var numerics = new UnityEngine.Quaternion(-0.5f, 0.5f, 0.25f, -0.75f).ToNumerics();

            Assert.That(numerics.X, Is.EqualTo(-0.5f));
            Assert.That(numerics.Y, Is.EqualTo(0.5f));
            Assert.That(numerics.Z, Is.EqualTo(0.25f));
            Assert.That(numerics.W, Is.EqualTo(-0.75f));
        }

        [Test]
        public void NumericsVector2ToUnityKeepsComponents()
        {
            var unity = new System.Numerics.Vector2(0.25f, -1f).ToUnity();

            Assert.That(unity.x, Is.EqualTo(0.25f));
            Assert.That(unity.y, Is.EqualTo(-1f));
        }

        [Test]
        public void UnityVector2ToNumericsKeepsComponents()
        {
            var numerics = new UnityEngine.Vector2(-0.75f, 2f).ToNumerics();

            Assert.That(numerics.X, Is.EqualTo(-0.75f));
            Assert.That(numerics.Y, Is.EqualTo(2f));
        }

        [Test]
        public void Vector3RoundTripIsExact()
        {
            var original = new UnityEngine.Vector3(1e-7f, -123456.78f, float.MaxValue);

            Assert.That(original.ToNumerics().ToUnity(), Is.EqualTo(original));
        }

        [Test]
        public void Vector2RoundTripIsExact()
        {
            var original = new System.Numerics.Vector2(float.Epsilon, -9.81f);

            Assert.That(original.ToUnity().ToNumerics(), Is.EqualTo(original));
        }

        [Test]
        public void QuaternionRoundTripIsExact()
        {
            var original = new System.Numerics.Quaternion(1e-7f, -2f, float.MaxValue, 0.5f);

            Assert.That(original.ToUnity().ToNumerics(), Is.EqualTo(original));
        }

        [Test]
        public void YawRotationTurnsAroundTheUpAxisInRadians()
        {
            var rotation = VectorConversions.YawRotation(UnityEngine.Mathf.PI * 0.5f);
            var forward = rotation * UnityEngine.Vector3.forward;

            Assert.That(forward.x, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(forward.y, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(forward.z, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(rotation.eulerAngles.y, Is.EqualTo(90f).Within(1e-3f));
        }

        [Test]
        public void YawRotationOfZeroIsIdentity()
        {
            Assert.That(UnityEngine.Quaternion.Angle(VectorConversions.YawRotation(0f), UnityEngine.Quaternion.identity), Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void NegativeYawTurnsToTheLeft()
        {
            var forward = VectorConversions.YawRotation(-UnityEngine.Mathf.PI * 0.5f) * UnityEngine.Vector3.forward;

            Assert.That(forward.x, Is.EqualTo(-1f).Within(1e-5f));
            Assert.That(forward.z, Is.EqualTo(0f).Within(1e-5f));
        }

        [Test]
        public void ZeroStaysZero()
        {
            Assert.That(System.Numerics.Vector3.Zero.ToUnity(), Is.EqualTo(UnityEngine.Vector3.zero));
            Assert.That(UnityEngine.Vector3.zero.ToNumerics(), Is.EqualTo(System.Numerics.Vector3.Zero));
        }
    }
}
