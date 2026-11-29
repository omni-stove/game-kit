using System;
using NUnit.Framework;

namespace Tactics.Core.Tests
{
    public sealed class TacticsPlacementTests
    {
        [Test]
        public void APlacementKeepsTheKindTheTeamAndTheCell()
        {
            var placement = new TacticsPlacement("knight", TacticsTeam.Enemy, new TacticsCell(3, 7));

            Assert.That(placement.UnitId, Is.EqualTo("knight"));
            Assert.That(placement.Team, Is.EqualTo(TacticsTeam.Enemy));
            Assert.That(placement.Cell, Is.EqualTo(new TacticsCell(3, 7)));
        }

        [Test]
        public void TheKindIdIsTrimmed()
        {
            Assert.That(new TacticsPlacement("  knight\t", TacticsTeam.Player, new TacticsCell(0, 0)).UnitId, Is.EqualTo("knight"));
        }

        [Test]
        public void ACellOutsideAnyBoardIsLeftForTheMapToRefuse()
        {
            // 盤の大きさは地図が持つので、配置だけでは負のマスも断らない。
            var placement = new TacticsPlacement("knight", TacticsTeam.Player, new TacticsCell(-1, -1));

            Assert.That(placement.Cell, Is.EqualTo(new TacticsCell(-1, -1)));
        }

        [TestCase((string)null)]
        [TestCase("")]
        [TestCase("   ")]
        public void AnEmptyKindIdIsRefused(string unitId)
        {
            var e = Assert.Throws<ArgumentException>(() => new TacticsPlacement(unitId, TacticsTeam.Player, new TacticsCell(0, 0)));

            Assert.That(e.ParamName, Is.EqualTo("unitId"));
        }

        [TestCase(-1)]
        [TestCase(2)]
        public void AnUndefinedTeamIsRefused(int team)
        {
            var e = Assert.Throws<ArgumentOutOfRangeException>(() => new TacticsPlacement("knight", (TacticsTeam)team, new TacticsCell(0, 0)));

            Assert.That(e.ParamName, Is.EqualTo("team"));
        }
    }
}
