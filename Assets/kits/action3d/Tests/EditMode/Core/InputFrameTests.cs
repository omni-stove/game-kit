using System.Numerics;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    public sealed class InputFrameTests
    {
        private const float _tolerance = 1e-5f;

        [Test]
        public void AStickPastFullIsShortenedToOne()
        {
            var input = new InputFrame(new Vector2(3f, 4f), 0f, false, false);

            Assert.That(input.Move.X, Is.EqualTo(0.6f).Within(_tolerance));
            Assert.That(input.Move.Y, Is.EqualTo(0.8f).Within(_tolerance));
        }

        [Test]
        public void AHalfTiltKeepsItsLength()
        {
            var input = new InputFrame(new Vector2(0f, 0.5f), 0f, false, false);

            Assert.That(input.Move, Is.EqualTo(new Vector2(0f, 0.5f)));
        }

        [Test]
        public void ANaNStickOrCameraIsTakenAsNothing()
        {
            var input = new InputFrame(new Vector2(float.NaN, 1f), float.NaN, false, false);

            Assert.That(input.Move, Is.EqualTo(Vector2.Zero));
            Assert.That(input.CameraYaw, Is.EqualTo(0f));
        }

        [TestCase(0f, 0f, 1f, 0f, 0f, 1f)]
        [TestCase(90f, 0f, 1f, 1f, 0f, 0f)]
        [TestCase(90f, 1f, 0f, 0f, 0f, -1f)]
        [TestCase(-90f, 0f, 1f, -1f, 0f, 0f)]
        public void TheStickIsTurnedByTheCameraYaw(float cameraYaw, float right, float forward, float x, float y, float z)
        {
            var world = new InputFrame(new Vector2(right, forward), cameraYaw, false, false).WorldMove;

            Assert.That(world.X, Is.EqualTo(x).Within(_tolerance));
            Assert.That(world.Y, Is.EqualTo(y));
            Assert.That(world.Z, Is.EqualTo(z).Within(_tolerance));
        }

        [Test]
        public void PressingCountsAsHoldingAndHeldOnlyDropsThePresses()
        {
            var input = new InputFrame(new Vector2(1f, 0f), 30f, true, false, true);

            Assert.That(input.JumpHeld, Is.True);

            var held = input.HeldOnly();

            Assert.That(held.JumpPressed, Is.False);
            Assert.That(held.PoundPressed, Is.False);
            Assert.That(held.JumpHeld, Is.True);
            Assert.That(held.Move, Is.EqualTo(input.Move));
            Assert.That(held.CameraYaw, Is.EqualTo(30f));
        }
    }
}
