using System;
using System.Numerics;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    public sealed class StageCollisionTests
    {
        private const float _tolerance = 1e-5f;

        private static readonly Aabb _body = Stages.Box(-0.5f, 1f, -0.5f, 0.5f, 2f, 0.5f);

        [Test]
        public void FallingOntoABlockStopsOnItsTop()
        {
            var stage = Stages.Floor();

            var moved = StageCollision.Move(stage, _body, new Vector3(0f, -3f, 0f), null, out var contacts, out var ground);

            Assert.That(moved.Min.Y, Is.EqualTo(0f));
            Assert.That(contacts, Is.EqualTo(Contact.Ground));
            Assert.That(ground, Is.Null);
        }

        [Test]
        public void RisingIntoABlockStopsUnderIt()
        {
            var stage = Stages.Floor(Stages.Box(-5f, 3f, -5f, 5f, 4f, 5f));

            var moved = StageCollision.Move(stage, _body, new Vector3(0f, 2f, 0f), null, out var contacts, out _);

            Assert.That(moved.Max.Y, Is.EqualTo(3f));
            Assert.That(contacts, Is.EqualTo(Contact.Ceiling));
        }

        [Test]
        public void OnlyTheBlockedAxisStops()
        {
            var stage = Stages.Of(new[] { Stages.Box(1f, 0f, -5f, 2f, 5f, 5f) });

            var moved = StageCollision.Move(stage, _body, new Vector3(2f, 0f, 1f), null, out var contacts, out _);

            Assert.That(moved.Max.X, Is.EqualTo(1f));
            Assert.That(moved.Min.Z, Is.EqualTo(0.5f).Within(_tolerance));
            Assert.That(contacts, Is.EqualTo(Contact.Wall));
        }

        [Test]
        public void ABlockOnlyTouchingAtAnEdgeDoesNotCatch()
        {
            // 床の上面に立って、隣の床へ横に滑る。床の継ぎ目の側面に引っかからない。
            var stage = Stages.Of(new[] { Stages.Box(-5f, -1f, -5f, 0.5f, 0f, 5f), Stages.Box(0.5f, -1f, -5f, 5f, 0f, 5f) });
            var standing = Stages.Box(-0.5f, 0f, -0.5f, 0.3f, 1f, 0.5f);

            var moved = StageCollision.Move(stage, standing, new Vector3(1f, -0.01f, 0f), null, out var contacts, out _);

            Assert.That(moved.Min.X, Is.EqualTo(0.5f).Within(_tolerance));
            Assert.That(contacts, Is.EqualTo(Contact.Ground));
        }

        [Test]
        public void ASlightSinkIsPushedBackOutOnTop()
        {
            var stage = Stages.Floor();
            var sunk = Stages.Box(-0.5f, -StageCollision.Skin / 2f, -0.5f, 0.5f, 1f, 0.5f);

            var moved = StageCollision.Move(stage, sunk, new Vector3(0f, -0.01f, 0f), null, out var contacts, out _);

            Assert.That(moved.Min.Y, Is.EqualTo(0f).Within(_tolerance));
            Assert.That(contacts, Is.EqualTo(Contact.Ground));
        }

        [Test]
        public void LandingWhereABlockAndAPlatformMeetGivesThePlatform()
        {
            var platform = new MovingPlatform("p", new Vector3(2f, 1f, 2f), new[] { new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 3f) }, 1f);
            var stage = Stages.Of(new[] { Stages.Box(-5f, -1f, -5f, 0f, 0f, 5f) }, new[] { platform });

            StageCollision.Move(stage, _body, new Vector3(0f, -3f, 0f), null, out var contacts, out var ground);

            Assert.That(contacts, Is.EqualTo(Contact.Ground));
            Assert.That(ground, Is.SameAs(platform));

            StageCollision.Move(stage, _body, new Vector3(0f, -3f, 0f), platform, out _, out var withoutPlatform);

            Assert.That(withoutPlatform, Is.Null);
        }

        [Test]
        public void BlockedTellsWhetherAShortProbeWouldHit()
        {
            var stage = Stages.Of(new[] { Stages.Box(0.5f, 0f, -5f, 2f, 5f, 5f) });

            Assert.That(StageCollision.Blocked(stage, _body, 0, 0.01f, null), Is.True);
            Assert.That(StageCollision.Blocked(stage, _body, 0, -0.01f, null), Is.False);
            Assert.That(StageCollision.Blocked(stage, _body, 2, 0.01f, null), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => StageCollision.Blocked(stage, _body, 3, 0.01f, null));
        }

        [Test]
        public void AnAabbMustHaveSizeOnEveryAxis()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = Stages.Box(0f, 0f, 0f, 1f, 0f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = Stages.Box(float.NaN, 0f, 0f, 1f, 1f, 1f));
        }

        [Test]
        public void TouchingFacesDoNotOverlap()
        {
            var a = Stages.Box(0f, 0f, 0f, 1f, 1f, 1f);

            Assert.That(a.Overlaps(Stages.Box(1f, 0f, 0f, 2f, 1f, 1f)), Is.False);
            Assert.That(a.Overlaps(Stages.Box(0.5f, 0.5f, 0.5f, 2f, 2f, 2f)), Is.True);
            Assert.That(Aabb.FromFeet(new Vector3(1f, 2f, 3f), 0.5f, 2f).Center, Is.EqualTo(new Vector3(1f, 3f, 3f)));
        }
    }
}
