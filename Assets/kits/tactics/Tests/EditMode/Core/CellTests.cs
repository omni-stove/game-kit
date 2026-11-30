using System.Collections.Generic;
using NUnit.Framework;

namespace Tactics.Core.Tests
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
    }
}
