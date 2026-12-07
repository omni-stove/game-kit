using System.Collections.Generic;
using System.Numerics;
using GameKit.Navigation;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class CellTests
    {
        [Test]
        public void CellsAreEqualByTheirCoordinates()
        {
            var a = new Cell(2, 3);
            var b = new Cell(2, 3);
            var c = new Cell(3, 2);

            Assert.That(a == b, Is.True);
            Assert.That(a != c, Is.True);
            Assert.That(a.Equals((object)b), Is.True);
            Assert.That(new HashSet<Cell> { a, b, c }, Has.Count.EqualTo(2));
            Assert.That(a.ToString(), Is.EqualTo("(2, 3)"));
        }

        [TestCase(0, 0, 0, 0, 0)]
        [TestCase(0, 0, 1, 0, 1)]
        [TestCase(0, 0, 1, 1, 2)]
        [TestCase(2, 5, -1, 3, 5)]
        public void TheDistanceCountsOnlyStraightSteps(int ax, int ay, int bx, int by, int expected)
        {
            Assert.That(new Cell(ax, ay).DistanceTo(new Cell(bx, by)), Is.EqualTo(expected));
        }

        [Test]
        public void TheCenterIsHalfACellInFromTheCorner()
        {
            Assert.That(new Cell(3, 4).Center, Is.EqualTo(new Vector2(3.5f, 4.5f)));
        }

        [TestCase(0f, 0f, 0, 0)]
        [TestCase(3.99f, 4.01f, 3, 4)]
        [TestCase(-0.25f, 1f, -1, 1)]
        public void ContainingFloorsThePosition(float x, float y, int expectedX, int expectedY)
        {
            Assert.That(Cell.Containing(new Vector2(x, y)), Is.EqualTo(new Cell(expectedX, expectedY)));
        }

        [Test]
        public void ACellContainsItsOwnCenter()
        {
            var cell = new Cell(-2, 7);

            Assert.That(Cell.Containing(cell.Center), Is.EqualTo(cell));
        }
    }
}
