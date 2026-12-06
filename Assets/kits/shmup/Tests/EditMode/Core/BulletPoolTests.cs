using System;
using System.Numerics;
using NUnit.Framework;

namespace Shmup.Core.Tests
{
    public sealed class BulletPoolTests
    {
        private const float _tolerance = 1e-4f;

        private static readonly PlayArea _wide = new PlayArea(new Vector2(-1000f, -1000f), new Vector2(1000f, 1000f));

        [Test]
        public void AStepTurnsAndSpeedsUpBeforeMoving()
        {
            var pool = new BulletPool(4, _wide, 0.5f);
            pool.Spawn(Vector2.Zero, 0f, 10f, 2f, 0f, 1f, "b");

            pool.Step();

            Assert.That(pool.SpeedOf(0), Is.EqualTo(11f).Within(_tolerance));
            Assert.That(pool.PositionOf(0).X, Is.EqualTo(5.5f).Within(_tolerance));
            Assert.That(pool.PositionOf(0).Y, Is.EqualTo(0f).Within(_tolerance));

            pool.Step();

            Assert.That(pool.SpeedOf(0), Is.EqualTo(12f).Within(_tolerance));
            Assert.That(pool.PositionOf(0).X, Is.EqualTo(11.5f).Within(_tolerance));
        }

        [Test]
        public void AngularVelocityBendsTheBullet()
        {
            var pool = new BulletPool(4, _wide, 0.5f);
            pool.Spawn(Vector2.Zero, 0f, 10f, 0f, 180f, 1f, "b");

            pool.Step();

            Assert.That(pool.HeadingDegreesOf(0), Is.EqualTo(90f).Within(_tolerance));
            Assert.That(pool.PositionOf(0).X, Is.EqualTo(0f).Within(_tolerance));
            Assert.That(pool.PositionOf(0).Y, Is.EqualTo(5f).Within(_tolerance));
        }

        [Test]
        public void ABulletIsRemovedOnceItsCircleIsWhollyOutsideTheArea()
        {
            var pool = new BulletPool(4, new PlayArea(new Vector2(-10f, -10f), new Vector2(10f, 10f)), 0.5f);
            pool.Spawn(new Vector2(9f, 0f), 0f, 4f, 0f, 0f, 1f, "b");

            pool.Step();
            Assert.That(pool.Count, Is.EqualTo(1), "at x 11 the circle still touches the edge at 10");

            pool.Step();
            Assert.That(pool.Count, Is.Zero, "at x 13 the circle is past the edge");
        }

        [Test]
        public void TheMarginKeepsBulletsJustOffScreen()
        {
            var pool = new BulletPool(4, new PlayArea(new Vector2(-10f, -10f), new Vector2(10f, 10f), 5f), 0.5f);
            pool.Spawn(new Vector2(9f, 0f), 0f, 8f, 0f, 0f, 1f, "b");

            pool.Step();

            Assert.That(pool.Count, Is.EqualTo(1));
            Assert.That(pool.PositionOf(0).X, Is.EqualTo(13f).Within(_tolerance));
        }

        [Test]
        public void ARemovedBulletsSlotIsFilledByTheLastBullet()
        {
            var pool = new BulletPool(4, new PlayArea(new Vector2(-10f, -10f), new Vector2(10f, 10f)), 0.5f);
            pool.Spawn(new Vector2(9f, 0f), 0f, 100f, 0f, 0f, 1f, "leaving");
            pool.Spawn(Vector2.Zero, 0f, 0f, 0f, 0f, 1f, "staying");

            pool.Step();

            Assert.That(pool.Count, Is.EqualTo(1));
            Assert.That(pool.VisualIdOf(0), Is.EqualTo("staying"));
        }

        [Test]
        public void AFullPoolRefusesAndCountsTheBullet()
        {
            var pool = new BulletPool(2, _wide);

            Assert.That(pool.Spawn(Vector2.Zero, 0f, 1f, 0f, 0f, 1f, "a"), Is.True);
            Assert.That(pool.Spawn(Vector2.Zero, 0f, 1f, 0f, 0f, 1f, "b"), Is.True);
            Assert.That(pool.Spawn(Vector2.Zero, 0f, 1f, 0f, 0f, 1f, "c"), Is.False);

            Assert.That(pool.Count, Is.EqualTo(2));
            Assert.That(pool.Dropped, Is.EqualTo(1));
        }

        [Test]
        public void ClearEmptiesThePoolForReuse()
        {
            var pool = new BulletPool(2, _wide);
            pool.Spawn(Vector2.Zero, 0f, 1f, 0f, 0f, 1f, "a");
            pool.Spawn(Vector2.Zero, 0f, 1f, 0f, 0f, 1f, "b");

            pool.Clear();

            Assert.That(pool.Count, Is.Zero);
            Assert.That(pool.Spawn(Vector2.Zero, 0f, 1f, 0f, 0f, 1f, "c"), Is.True);
            Assert.That(pool.VisualIdOf(0), Is.EqualTo("c"));
        }

        [Test]
        public void ABulletInsideTheHitCircleHitsAndIsRemoved()
        {
            var pool = new BulletPool(4, _wide);
            pool.Spawn(new Vector2(2.5f, 0f), 0f, 0f, 0f, 0f, 1f, "b");

            var contact = pool.Collide(Vector2.Zero, 2f, 10f);

            Assert.That(contact.Hit, Is.True);
            Assert.That(contact.Hits, Is.EqualTo(1));
            Assert.That(contact.Grazes, Is.Zero, "a hit is not also a graze");
            Assert.That(pool.Count, Is.Zero);
        }

        [Test]
        public void ABulletJustTouchingTheHitCircleOnlyGrazes()
        {
            var pool = new BulletPool(4, _wide);
            pool.Spawn(new Vector2(3f, 0f), 0f, 0f, 0f, 0f, 1f, "b");

            var contact = pool.Collide(Vector2.Zero, 2f, 10f);

            Assert.That(contact.Hit, Is.False);
            Assert.That(contact.Grazes, Is.EqualTo(1));
        }

        [Test]
        public void ABulletGrazesOnlyOnce()
        {
            var pool = new BulletPool(4, _wide);
            pool.Spawn(new Vector2(8f, 0f), 0f, 0f, 0f, 0f, 1f, "near");
            pool.Spawn(new Vector2(12f, 0f), 0f, 0f, 0f, 0f, 1f, "far");

            var first = pool.Collide(Vector2.Zero, 2f, 10f);
            var second = pool.Collide(Vector2.Zero, 2f, 10f);

            Assert.That(first.Grazes, Is.EqualTo(1), "only the bullet within 10 + 1 grazes");
            Assert.That(first.Hit, Is.False);
            Assert.That(second.Grazes, Is.Zero, "the same bullet is not counted again");
            Assert.That(pool.Count, Is.EqualTo(2));
            Assert.That(pool.GrazedOf(0), Is.True);
            Assert.That(pool.GrazedOf(1), Is.False);
        }

        [Test]
        public void AGrazeRadiusBelowTheHitRadiusIsRefused()
        {
            var pool = new BulletPool(4, _wide);

            Assert.Throws<ArgumentOutOfRangeException>(() => pool.Collide(Vector2.Zero, 5f, 4f));
        }

        [Test]
        public void ThousandsOfBulletsFitWithoutGrowing()
        {
            var pool = new BulletPool(5000, _wide);
            for (var i = 0; i < 5000; i++)
            {
                pool.Spawn(Vector2.Zero, i * 0.072f, 50f, 0f, 0f, 2f, "b");
            }

            for (var i = 0; i < 60; i++)
            {
                pool.Step();
            }

            Assert.That(pool.Count, Is.EqualTo(5000));
            Assert.That(pool.Dropped, Is.Zero);
            Assert.That(pool.PositionOf(0).X, Is.EqualTo(50f).Within(1e-2f), "one second at 50 per second");
        }

        [Test]
        public void ACapacityBelowOneIsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new BulletPool(0, _wide));
        }
    }
}
