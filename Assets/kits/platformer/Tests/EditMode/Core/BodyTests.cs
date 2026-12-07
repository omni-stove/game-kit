using System.Numerics;
using GameKit.World;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    public sealed class BodyTests
    {
        [Test]
        public void LandingStopsTheFallButKeepsTheRun()
        {
            var grid = Grids.From(
                "....",
                "....",
                "####");
            var body = new Body(new Aabb2(1f, 1.2f, 0.5f, 0.5f)) { Velocity = new Vector2(2f, -10f) };

            body.Move(grid, 0.1f, -1f);

            Assert.That(body.Box.Bottom, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(body.Velocity, Is.EqualTo(new Vector2(2f, 0f)));
            Assert.That(body.Touches(BoxContacts.Below), Is.True);
        }

        [Test]
        public void HittingAWallStopsTheRunButKeepsTheFall()
        {
            var grid = Grids.From(
                "..#",
                "..#",
                "...");
            var body = new Body(new Aabb2(1f, 1.2f, 0.5f, 0.5f)) { Velocity = new Vector2(5f, -1f) };

            body.Move(grid, 1f, -0.1f);

            Assert.That(body.Velocity, Is.EqualTo(new Vector2(0f, -1f)));
            Assert.That(body.Touches(BoxContacts.Right), Is.True);
            Assert.That(body.Touches(BoxContacts.Below), Is.False);
        }

        [Test]
        public void TheContactsAreOnlyThoseOfTheLastMove()
        {
            var grid = Grids.From(
                "....",
                "####");
            var body = new Body(new Aabb2(1f, 1f, 0.5f, 0.5f));

            body.Move(grid, 0f, -0.1f);
            body.Move(grid, 0f, 0.5f);

            Assert.That(body.Contacts, Is.EqualTo(BoxContacts.None));
        }

        [Test]
        public void TheSpikeTouchIsOnlyThatOfTheLastMove()
        {
            var grid = Grids.From(
                "....",
                ".^..",
                "####");
            var body = new Body(new Aabb2(1.2f, 3f, 0.5f, 0.5f));

            body.Move(grid, 0f, -2f);

            Assert.That(body.TouchedSpike, Is.True);
            Assert.That(body.Touches(BoxContacts.Below), Is.True);

            body.Move(grid, 0f, 0.5f);

            Assert.That(body.TouchedSpike, Is.False);
        }

        [Test]
        public void LeaveGroundDropsOnlyTheFloorContact()
        {
            var grid = Grids.From(
                "..#",
                "..#",
                "###");
            var body = new Body(new Aabb2(1f, 1.2f, 0.5f, 0.5f)) { Velocity = new Vector2(5f, -1f) };
            body.Move(grid, 1f, -1f);
            Assert.That(body.Contacts, Is.EqualTo(BoxContacts.Below | BoxContacts.Right));

            body.LeaveGround();

            Assert.That(body.Contacts, Is.EqualTo(BoxContacts.Right));
        }

        [Test]
        public void PlaceSetsTheFeetAndStopsTheBody()
        {
            var grid = Grids.From(
                "....",
                ".^..",
                "####");
            var body = new Body(new Aabb2(1.2f, 3f, 0.5f, 0.5f)) { Velocity = new Vector2(3f, 4f) };
            body.Move(grid, 0f, -2f);

            body.Place(new Vector2(5f, 1f));

            Assert.That(body.Feet, Is.EqualTo(new Vector2(5f, 1f)));
            Assert.That(body.Box.Left, Is.EqualTo(4.75f));
            Assert.That(body.Velocity, Is.EqualTo(Vector2.Zero));
            Assert.That(body.Contacts, Is.EqualTo(BoxContacts.None));
            Assert.That(body.TouchedSpike, Is.False);
        }
    }
}
