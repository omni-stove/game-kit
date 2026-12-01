using System;
using NUnit.Framework;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothPartSpecTests
    {
        [Test]
        public void SetMotionKeepsACopy()
        {
            var part = new ClothPart("skirt");
            var motion = new ClothMotionSpec { Damping = 0.3f, MaxDistance = 0.5f };

            part.SetMotion(motion);
            motion.Damping = 0.9f;

            Assert.That(part.Motion.Damping, Is.EqualTo(0.3f));
            Assert.That(part.Motion.MaxDistance, Is.EqualTo(0.5f));
            Assert.That(part.Motion, Is.Not.SameAs(motion));
        }

        [Test]
        public void SetCollisionKeepsACopyOfTheColliderIds()
        {
            var part = new ClothPart("skirt");
            var collision = new ClothCollisionSpec { Thickness = 0.02f };
            collision.SetColliderIds(new[] { "hips" });

            part.SetCollision(collision);
            collision.SetColliderIds(new[] { "legs" });

            Assert.That(part.Collision.Thickness, Is.EqualTo(0.02f));
            Assert.That(part.Collision.Uses("hips"), Is.True);
            Assert.That(part.Collision.Uses("legs"), Is.False);
        }

        [Test]
        public void NullSpecsAreRejected()
        {
            var part = new ClothPart("skirt");

            Assert.Throws<ArgumentNullException>(() => part.SetMotion(null));
            Assert.Throws<ArgumentNullException>(() => part.SetCollision(null));
        }
    }
}
