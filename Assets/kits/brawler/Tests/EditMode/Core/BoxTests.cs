using GameKit.World;
using NUnit.Framework;

namespace Brawler.Core.Tests
{
    public sealed class BoxTests
    {
        private static readonly MoveSpec _move = new MoveSpec("m", 1, 1, 0, 0.5f, 1f, 0.6f, 0.4f, 1, hitstun: 1);

        [Test]
        public void AMoveBoxSitsInFrontOfTheWayTheFighterFaces()
        {
            var right = _move.HitBox(new Fighter(0, 2f, 0f, 1, 10, 10));
            var left = _move.HitBox(new Fighter(0, 2f, 0f, -1, 10, 10));

            Assert.That(right.Left, Is.EqualTo(2.2f).Within(1e-5f));
            Assert.That(right.Right, Is.EqualTo(2.8f).Within(1e-5f));
            Assert.That(left.Left, Is.EqualTo(1.2f).Within(1e-5f));
            Assert.That(left.Right, Is.EqualTo(1.8f).Within(1e-5f));
            Assert.That(right.Bottom, Is.EqualTo(1f));
            Assert.That(right.Top, Is.EqualTo(1.4f).Within(1e-5f));
        }

        [Test]
        public void ABodyBoxStandsOnTheFightersFeet()
        {
            var body = new Tuning(bodyWidth: 0.5f, bodyHeight: 2f).BodyBox(1f, 0f);

            Assert.That(body.Left, Is.EqualTo(0.75f));
            Assert.That(body.Right, Is.EqualTo(1.25f));
            Assert.That(body.Bottom, Is.EqualTo(0f));
            Assert.That(body.Top, Is.EqualTo(2f));
        }

        [Test]
        public void BoxesThatOnlyTouchAtAnEdgeDoNotOverlap()
        {
            var box = new Aabb2(0f, 0f, 1f, 1f);

            Assert.That(box.Overlaps(new Aabb2(0.5f, 0.5f, 1f, 1f)), Is.True);
            Assert.That(box.Overlaps(new Aabb2(1f, 0f, 1f, 1f)), Is.False);
            Assert.That(box.Overlaps(new Aabb2(0f, 1f, 1f, 1f)), Is.False);
        }

        [Test]
        public void AMoveReachesABodyOnlyWhenTheirBoxesOverlap()
        {
            var tuning = new Tuning(bodyWidth: 0.5f, bodyHeight: 2f);
            var attacker = new Fighter(0, 2f, 0f, 1, 10, 10);
            var hit = _move.HitBox(attacker);

            Assert.That(hit.Overlaps(tuning.BodyBox(3f, 0f)), Is.True, "the body's left edge at 2.75 is inside the box");
            Assert.That(hit.Overlaps(tuning.BodyBox(3.1f, 0f)), Is.False, "the body's left edge at 2.85 is past the box");
            Assert.That(hit.Overlaps(tuning.BodyBox(1f, 0f)), Is.False, "behind the attacker");
        }

        [Test]
        public void TheHitDepthIsTheMostTheDepthsMayDiffer()
        {
            var tuning = new Tuning(hitDepth: 0.5f);

            Assert.That(tuning.WithinHitDepth(1f, 1.5f), Is.True);
            Assert.That(tuning.WithinHitDepth(1.5f, 1f), Is.True);
            Assert.That(tuning.WithinHitDepth(1f, 1.75f), Is.False);
        }
    }
}
