using System;
using System.Numerics;
using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    public sealed class ShipTests
    {
        private const float _tolerance = 1e-4f;

        [Test]
        public void TheShipMovesAtItsSpeed()
        {
            var ship = new Ship(new Spec(moveSpeed: 10f));

            ship.Move(new Vector2(1f, 0f), Vector2.Zero, 0.25f);

            Assert.That(ship.Offset.X, Is.EqualTo(2.5f).Within(_tolerance));
            Assert.That(ship.Offset.Y, Is.EqualTo(0f));
        }

        [Test]
        public void TheShipDoesNotLeaveItsRectangle()
        {
            var ship = new Ship(new Spec(areaHalfWidth: 6f, areaHalfHeight: 4f));

            ship.Move(new Vector2(1f, 1f), Vector2.Zero, 100f);
            Assert.That(ship.Offset, Is.EqualTo(new Vector2(6f, 4f)));

            ship.Move(new Vector2(-1f, -1f), Vector2.Zero, 100f);
            Assert.That(ship.Offset, Is.EqualTo(new Vector2(-6f, -4f)));
        }

        [Test]
        public void NoInputEverTakesTheShipOutOfItsRectangle()
        {
            var spec = new Spec(areaHalfWidth: 6f, areaHalfHeight: 4f);
            var ship = new Ship(spec);
            var random = new Random(7);

            for (var i = 0; i < 2000; i++)
            {
                var move = new Vector2((float)((random.NextDouble() * 2.0) - 1.0), (float)((random.NextDouble() * 2.0) - 1.0));
                ship.Move(move, Vector2.Zero, (float)random.NextDouble());

                Assert.That(Math.Abs(ship.Offset.X), Is.LessThanOrEqualTo(spec.AreaHalfWidth), "step " + i);
                Assert.That(Math.Abs(ship.Offset.Y), Is.LessThanOrEqualTo(spec.AreaHalfHeight), "step " + i);
            }
        }

        [Test]
        public void TheAimMovesWithTheShip()
        {
            var ship = new Ship(Spec.Default);

            ship.Move(new Vector2(1f, -1f), Vector2.Zero, 0.2f);

            Assert.That(ship.AimShift, Is.EqualTo(Vector2.Zero));
            Assert.That(ship.AimOffset, Is.EqualTo(ship.Offset));
        }

        [Test]
        public void TheAimInputMovesOnlyTheAim()
        {
            var ship = new Ship(new Spec(aimSpeed: 16f));

            ship.Move(Vector2.Zero, new Vector2(0f, 1f), 0.1f);

            Assert.That(ship.Offset, Is.EqualTo(Vector2.Zero));
            Assert.That(ship.AimShift.Y, Is.EqualTo(1.6f).Within(_tolerance));
            Assert.That(ship.AimOffset.Y, Is.EqualTo(1.6f).Within(_tolerance));
        }

        [Test]
        public void ShiftingTheAimIsNotCutToUnitLength()
        {
            var ship = new Ship(new Spec(aimSpeed: 16f));

            ship.ShiftAim(new Vector2(0f, 0.1f));

            Assert.That(ship.Offset, Is.EqualTo(Vector2.Zero));
            Assert.That(ship.AimShift.Y, Is.EqualTo(1.6f).Within(_tolerance));
        }

        [Test]
        public void TheAimStaysWithinItsReachOfTheShip()
        {
            var ship = new Ship(new Spec(aimHalfWidth: 8f, aimHalfHeight: 5f));

            ship.Move(Vector2.Zero, new Vector2(-1f, 1f), 100f);

            Assert.That(ship.AimShift, Is.EqualTo(new Vector2(-8f, 5f)));
        }

        [Test]
        public void TheAimIsAheadOfTheShipAtTheAimDistance()
        {
            var spec = new Spec(aimDistance: 30f);
            var ship = new Ship(spec);
            var pose = RailPathTests.Straight(100f, 10f, 10f).PoseAt(10f);
            ship.Move(new Vector2(1f, 0f), new Vector2(0f, 1f), 0.1f);

            var shipAt = ship.WorldPosition(pose);
            var aimAt = ship.AimPosition(pose);

            RailPathTests.AssertNear(shipAt, new Vector3(ship.Offset.X, 0f, 10f));
            RailPathTests.AssertNear(aimAt, new Vector3(ship.Offset.X, ship.AimShift.Y, 40f));
        }

        [Test]
        public void DamageStopsAtZero()
        {
            var ship = new Ship(new Spec(health: 3));

            Assert.That(ship.Health.Max, Is.EqualTo(3));
            ship.Health.TakeDamage(2);
            Assert.That(ship.Health.Current, Is.EqualTo(1));
            Assert.That(ship.IsDown, Is.False);
            ship.Health.TakeDamage(5);
            Assert.That(ship.Health.Current, Is.EqualTo(0));
            Assert.That(ship.IsDown, Is.True);
            Assert.Throws<ArgumentOutOfRangeException>(() => ship.Health.TakeDamage(-1));
        }

        [Test]
        public void HealingStopsAtTheStartingHealth()
        {
            var ship = new Ship(new Spec(health: 10));
            ship.Health.TakeDamage(4);

            Assert.That(ship.Heal(3), Is.EqualTo(3));
            Assert.That(ship.Health.Current, Is.EqualTo(9));
            Assert.That(ship.Heal(3), Is.EqualTo(1), "only what fits under the starting health comes back");
            Assert.That(ship.Health.Current, Is.EqualTo(10));
            Assert.That(ship.Heal(3), Is.EqualTo(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ship.Heal(-1));
        }
    }
}
