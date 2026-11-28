using System;
using System.Numerics;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class PlatformRideTests
    {
        [Test]
        public void NoneIsNotRidingAndKeepsNoSpeed()
        {
            var none = PlatformRide.None;

            Assert.That(none.IsRiding, Is.False);
            Assert.That(none.IsBlocked, Is.False);
            Assert.That(none.Turn(1.25f), Is.EqualTo(1.25f));
            Assert.That(none.Velocity(0.5f), Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void ASpinAloneCountsAsRiding()
        {
            var ride = new PlatformRide(Vector3.Zero, 0.25f, false);

            Assert.That(ride.IsRiding, Is.True);
            Assert.That(ride.YawDelta, Is.EqualTo(0.25f));
            Assert.That(ride.Turn(1f), Is.EqualTo(1.25f));
        }

        [Test]
        public void TheSpeedIsTheCarriedDistanceOverTheStep()
        {
            var ride = new PlatformRide(new Vector3(0.5f, 0.25f, -1f), 0f, false);

            Assert.That(ride.IsRiding, Is.True);
            Assert.That(ride.IsBlocked, Is.False);
            Assert.That(ride.Intended, Is.EqualTo(new Vector3(0.5f, 0.25f, -1f)));
            Assert.That(ride.Velocity(0.5f), Is.EqualTo(new Vector3(1f, 0.5f, -2f)));
        }

        [Test]
        public void ARiseUnderACeilingIsBlockedAndKeepsNoUpwardSpeed()
        {
            var blocked = new PlatformRide(new Vector3(0.5f, 0.25f, 0f), 0f, true);

            Assert.That(blocked.IsBlocked, Is.True);
            Assert.That(blocked.Velocity(0.5f), Is.EqualTo(new Vector3(1f, 0f, 0f)));
        }

        [Test]
        public void ACeilingDoesNotBlockAFlatOrFallingRide()
        {
            Assert.That(new PlatformRide(new Vector3(1f, 0f, 0f), 0f, true).IsBlocked, Is.False);
            Assert.That(new PlatformRide(new Vector3(0f, -0.5f, 0f), 0f, true).IsBlocked, Is.False);
        }

        [Test]
        public void BadValuesAreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PlatformRide(new Vector3(float.NaN, 0f, 0f), 0f, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PlatformRide(new Vector3(0f, float.PositiveInfinity, 0f), 0f, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PlatformRide(Vector3.Zero, float.NaN, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PlatformRide(Vector3.Zero, float.NegativeInfinity, false));

            var ride = new PlatformRide(Vector3.UnitX, 0f, false);
            Assert.Throws<ArgumentOutOfRangeException>(() => ride.Velocity(0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => ride.Velocity(float.PositiveInfinity));
        }
    }
}
