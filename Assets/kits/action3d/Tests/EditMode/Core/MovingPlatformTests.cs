using System;
using System.Numerics;
using GameKit.World;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    public sealed class MovingPlatformTests
    {
        private const float _tolerance = 1e-3f;

        private static readonly Vector3 _size = new Vector3(4f, 1f, 4f);

        // 中心の通る道。上面が y = 0 になるよう、中心は厚みの半分だけ下げる。
        private static MovingPlatform Sideways()
        {
            return new MovingPlatform("sideways", _size, new[] { new Vector3(0f, -0.5f, 0f), new Vector3(6f, -0.5f, 0f) }, 2f);
        }

        private static MovingPlatform Lift()
        {
            return new MovingPlatform("lift", _size, new[] { new Vector3(0f, -0.5f, 0f), new Vector3(0f, 2.5f, 0f) }, 2f);
        }

        // 速さ 1 なので、秒数がそのまま進んだ道のり。角を曲がっても止まらず、端でも待たずに折り返す。
        [TestCase(0, 0f, 0f)]
        [TestCase(1, 1f, 0f)]
        [TestCase(2, 2f, 0f)]
        [TestCase(3, 2f, 1f)]
        [TestCase(4, 2f, 2f)]
        [TestCase(5, 2f, 1f)]
        [TestCase(7, 1f, 0f)]
        [TestCase(8, 0f, 0f)]
        [TestCase(9, 1f, 0f)]
        public void ThePlatformGoesOutAlongThePathAndComesBack(int seconds, float x, float z)
        {
            var platform = new MovingPlatform("corner", Vector3.One, new[] { Vector3.Zero, new Vector3(2f, 0f, 0f), new Vector3(2f, 0f, 2f) }, 1f);

            for (var i = 0; i < seconds * 60; i++)
            {
                platform.Step(1f / 60f);
            }

            Assert.That(platform.Length, Is.EqualTo(4f));
            Assert.That(platform.Center.X, Is.EqualTo(x).Within(_tolerance));
            Assert.That(platform.Center.Y, Is.EqualTo(0f));
            Assert.That(platform.Center.Z, Is.EqualTo(z).Within(_tolerance));
        }

        [Test]
        public void ALongStepCarriesThePlatformPastTheCornersWithoutLosingDistance()
        {
            var platform = new MovingPlatform("corner", Vector3.One, new[] { Vector3.Zero, new Vector3(2f, 0f, 0f), new Vector3(2f, 0f, 2f) }, 1f);

            platform.Step(5f);

            Assert.That(platform.Center.X, Is.EqualTo(2f).Within(_tolerance));
            Assert.That(platform.Center.Z, Is.EqualTo(1f).Within(_tolerance));
            Assert.That(platform.LastDelta.X, Is.EqualTo(2f).Within(_tolerance));
            Assert.That(platform.LastDelta.Z, Is.EqualTo(1f).Within(_tolerance));
        }

        [Test]
        public void SteppingMovesBySpeedTimesTimeAndTurnsAtTheEnd()
        {
            var platform = Sideways();

            for (var i = 0; i < 60; i++)
            {
                platform.Step(1f / 60f);
            }

            Assert.That(platform.Center.X, Is.EqualTo(2f).Within(_tolerance));
            Assert.That(platform.LastDelta.X, Is.EqualTo(2f / 60f).Within(_tolerance));

            // 道の長さは 6 で、速さ 2 なら 3 秒で端に着く。4 秒目には 2 だけ戻っている。
            for (var i = 0; i < 180; i++)
            {
                platform.Step(1f / 60f);
            }

            Assert.That(platform.Center.X, Is.EqualTo(4f).Within(_tolerance));
            Assert.That(platform.LastDelta.X, Is.EqualTo(-2f / 60f).Within(_tolerance));

            platform.Reset();

            Assert.That(platform.Center, Is.EqualTo(new Vector3(0f, -0.5f, 0f)));
            Assert.That(platform.LastDelta, Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void ABodyOnASidewaysPlatformMovesAsFarAsThePlatform()
        {
            var platform = Sideways();
            var stage = Stages.Of(Array.Empty<Aabb3>(), new[] { platform });
            var player = PlayerRunTests.Standing(Spec.Default, stage, Vector3.Zero);
            Assert.That(player.Platform, Is.SameAs(platform));
            var platformFrom = platform.Center;
            var feetFrom = player.Feet;

            for (var i = 0; i < 240; i++)
            {
                var platformBefore = platform.Center;
                var feetBefore = player.Feet;

                player.Advance(InputFrame.None, stage, 1);

                Assert.That(player.Platform, Is.SameAs(platform));
                Assert.That(player.Feet.X - feetBefore.X, Is.EqualTo(platform.Center.X - platformBefore.X).Within(_tolerance));
                Assert.That(player.Feet.Z - feetBefore.Z, Is.EqualTo(platform.Center.Z - platformBefore.Z).Within(_tolerance));
                Assert.That(player.Feet.Y, Is.EqualTo(platform.Box.Max.Y).Within(_tolerance));
            }

            // 4 秒で 6 進んで 2 戻る。
            Assert.That(platform.Center.X - platformFrom.X, Is.EqualTo(4f).Within(_tolerance));
            Assert.That(player.Feet.X - feetFrom.X, Is.EqualTo(4f).Within(_tolerance * 10f));
        }

        [Test]
        public void ABodyOnALiftRisesAndSinksWithIt()
        {
            var platform = Lift();
            var stage = Stages.Of(Array.Empty<Aabb3>(), new[] { platform });
            var player = PlayerRunTests.Standing(Spec.Default, stage, Vector3.Zero);

            for (var i = 0; i < 180; i++)
            {
                player.Advance(InputFrame.None, stage, 1);

                Assert.That(player.Grounded, Is.True);
                Assert.That(player.Platform, Is.SameAs(platform));
                Assert.That(player.Feet.Y, Is.EqualTo(platform.Box.Max.Y).Within(_tolerance));
                Assert.That(player.Feet.X, Is.EqualTo(0f).Within(_tolerance));
            }
        }

        [Test]
        public void JumpingOffAPlatformStopsTheCarrying()
        {
            var platform = Sideways();
            var stage = Stages.Of(Array.Empty<Aabb3>(), new[] { platform });
            var player = PlayerRunTests.Standing(Spec.Default, stage, Vector3.Zero);

            player.Advance(new InputFrame(Vector2.Zero, 0f, true, true), stage, 1);

            Assert.That(player.Grounded, Is.False);
            Assert.That(player.Platform, Is.Null);
            var x = player.Feet.X;

            player.Advance(new InputFrame(Vector2.Zero, 0f, false, true), stage, 1);

            Assert.That(player.Feet.X, Is.EqualTo(x));
        }

        [Test]
        public void ABodyLandingOnAPlatformRidesIt()
        {
            var platform = Sideways();
            var stage = Stages.Of(Array.Empty<Aabb3>(), new Vector3(0f, 3f, 0f), new[] { platform });
            var player = new Player(Spec.Default, new Vector3(0f, 3f, 0f));

            for (var i = 0; i < 120 && !player.Grounded; i++)
            {
                player.Advance(InputFrame.None, stage, 1);
            }

            Assert.That(player.Grounded, Is.True);
            Assert.That(player.Platform, Is.SameAs(platform));
            Assert.That(player.Feet.Y, Is.EqualTo(0f).Within(_tolerance));
        }

        [Test]
        public void APathThatCannotMoveIsRefused()
        {
            Assert.Throws<ArgumentException>(() => _ = new MovingPlatform("a", _size, new[] { Vector3.Zero }, 1f));
            Assert.Throws<ArgumentException>(() => _ = new MovingPlatform("a", _size, new[] { Vector3.One, Vector3.One }, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new MovingPlatform("a", _size, new[] { Vector3.Zero, Vector3.One }, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new MovingPlatform("a", Vector3.Zero, new[] { Vector3.Zero, Vector3.One }, 1f));
            Assert.Throws<ArgumentException>(() => _ = new MovingPlatform(" ", _size, new[] { Vector3.Zero, Vector3.One }, 1f));
        }
    }
}
