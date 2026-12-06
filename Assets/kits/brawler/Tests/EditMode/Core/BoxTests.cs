using NUnit.Framework;

namespace Brawler.Core.Tests
{
    public sealed class BoxTests
    {
        private static readonly MoveSpec _move = new MoveSpec("m", 1, 1, 0, 0.5f, 1f, 0.6f, 0.4f, 1, hitstun: 1);

        [Test]
        public void AMoveBoxSitsInFrontOfTheWayTheFighterFaces()
        {
            var right = Box.OfMove(new Fighter(0, 2f, 0f, 1, 10, 10), _move);
            var left = Box.OfMove(new Fighter(0, 2f, 0f, -1, 10, 10), _move);

            Assert.That(right.MinX, Is.EqualTo(2.2f).Within(1e-5f));
            Assert.That(right.MaxX, Is.EqualTo(2.8f).Within(1e-5f));
            Assert.That(left.MinX, Is.EqualTo(1.2f).Within(1e-5f));
            Assert.That(left.MaxX, Is.EqualTo(1.8f).Within(1e-5f));
            Assert.That(right.MinY, Is.EqualTo(1f));
            Assert.That(right.MaxY, Is.EqualTo(1.4f).Within(1e-5f));
        }

        [Test]
        public void ABodyBoxStandsOnTheFightersFeet()
        {
            var body = Box.OfBody(new Fighter(0, 1f, 0f, 1, 10, 10), new Tuning(bodyWidth: 0.5f, bodyHeight: 2f));

            Assert.That(body.MinX, Is.EqualTo(0.75f));
            Assert.That(body.MaxX, Is.EqualTo(1.25f));
            Assert.That(body.MinY, Is.EqualTo(0f));
            Assert.That(body.MaxY, Is.EqualTo(2f));
        }

        [Test]
        public void BoxesThatOnlyTouchAtAnEdgeDoNotOverlap()
        {
            var box = new Box(0f, 1f, 0f, 1f);

            Assert.That(box.Overlaps(new Box(0.5f, 1.5f, 0.5f, 1.5f)), Is.True);
            Assert.That(box.Overlaps(new Box(1f, 2f, 0f, 1f)), Is.False);
            Assert.That(box.Overlaps(new Box(0f, 1f, 1f, 2f)), Is.False);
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
