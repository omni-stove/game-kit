using System;
using GameKit.Navigation;
using NUnit.Framework;

namespace Tactics.Core.Tests
{
    public sealed class PlacementTests
    {
        [Test]
        public void APlacementKeepsTheKindTheTeamAndTheCell()
        {
            var placement = new Placement("knight", Faction.Enemy, new Cell(3, 7));

            Assert.That(placement.UnitId, Is.EqualTo("knight"));
            Assert.That(placement.Team, Is.EqualTo(Faction.Enemy));
            Assert.That(placement.Cell, Is.EqualTo(new Cell(3, 7)));
        }

        [Test]
        public void TheKindIdIsTrimmed()
        {
            Assert.That(new Placement("  knight\t", Faction.Player, new Cell(0, 0)).UnitId, Is.EqualTo("knight"));
        }

        [Test]
        public void ACellOutsideAnyBoardIsLeftForTheMapToRefuse()
        {
            // 盤の大きさは地図が持つので、配置だけでは負のマスも断らない。
            var placement = new Placement("knight", Faction.Player, new Cell(-1, -1));

            Assert.That(placement.Cell, Is.EqualTo(new Cell(-1, -1)));
        }

        [TestCase((string)null)]
        [TestCase("")]
        [TestCase("   ")]
        public void AnEmptyKindIdIsRefused(string unitId)
        {
            var e = Assert.Throws<ArgumentException>(() => new Placement(unitId, Faction.Player, new Cell(0, 0)));

            Assert.That(e.ParamName, Is.EqualTo("unitId"));
        }

        [TestCase(-1)]
        [TestCase(2)]
        public void AnUndefinedTeamIsRefused(int team)
        {
            var e = Assert.Throws<ArgumentOutOfRangeException>(() => new Placement("knight", (Faction)team, new Cell(0, 0)));

            Assert.That(e.ParamName, Is.EqualTo("team"));
        }
    }
}
