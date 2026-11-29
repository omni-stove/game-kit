using System;
using NUnit.Framework;
using static Tactics.Core.Tests.TacticsTestContent;

namespace Tactics.Core.Tests
{
    public sealed class TacticsUnitTests
    {
        private static readonly string[] _row = { "....." };

        [Test]
        public void ANewUnitStandsAtItsCellWithTheKindsFullHealth()
        {
            var kind = new TacticsUnitSpec("scout", maxHealth: 7);

            var unit = new TacticsUnit(3, kind, TacticsTeam.Enemy, new TacticsCell(2, 4));

            Assert.That(unit.Index, Is.EqualTo(3));
            Assert.That(unit.Kind, Is.SameAs(kind));
            Assert.That(unit.Team, Is.EqualTo(TacticsTeam.Enemy));
            Assert.That(unit.Cell, Is.EqualTo(new TacticsCell(2, 4)));
            Assert.That(unit.OriginCell, Is.EqualTo(new TacticsCell(2, 4)));
            Assert.That(unit.Health.Max, Is.EqualTo(7), "the kind's maxHealth, not the default 20");
            Assert.That(unit.Health.Current, Is.EqualTo(7));
            Assert.That(unit.HasMoved, Is.False);
            Assert.That(unit.HasActed, Is.False);
            Assert.That(unit.IsDead, Is.False);
        }

        [Test]
        public void AUnitOfOneHealthDiesFromOneDamage()
        {
            var unit = new TacticsUnit(0, new TacticsUnitSpec("glass", maxHealth: 1), TacticsTeam.Player, new TacticsCell(0, 0));

            unit.Health.TakeDamage(0);
            Assert.That(unit.IsDead, Is.False, "no damage leaves it standing");

            unit.Health.TakeDamage(1);
            Assert.That(unit.IsDead, Is.True);
        }

        [Test]
        public void TheFirstIndexIsZero()
        {
            Assert.That(new TacticsUnit(0, new TacticsUnitSpec("scout"), TacticsTeam.Player, new TacticsCell(0, 0)).Index, Is.EqualTo(0));
        }

        [Test]
        public void AWrongIndexKindOrTeamIsRefused()
        {
            var kind = new TacticsUnitSpec("scout");
            var cell = new TacticsCell(0, 0);

            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new TacticsUnit(-1, kind, TacticsTeam.Player, cell)).ParamName, Is.EqualTo("index"));
            Assert.That(Assert.Throws<ArgumentNullException>(() => new TacticsUnit(0, null, TacticsTeam.Player, cell)).ParamName, Is.EqualTo("kind"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new TacticsUnit(0, kind, (TacticsTeam)2, cell)).ParamName, Is.EqualTo("team"));
        }

        [Test]
        public void MovingKeepsTheOriginAndCancellingReturnsToIt()
        {
            var game = Start(Build(_row, null, Player(FighterId, 0, 0), Enemy(FighterId, 4, 0)));
            var unit = game.Units[0];

            Assert.That(game.Move(unit, new TacticsCell(2, 0), out _), Is.True);
            Assert.That(unit.Cell, Is.EqualTo(new TacticsCell(2, 0)));
            Assert.That(unit.OriginCell, Is.EqualTo(new TacticsCell(0, 0)));
            Assert.That(unit.HasMoved, Is.True);
            Assert.That(unit.HasActed, Is.False);

            Assert.That(game.CancelMove(unit), Is.True);
            Assert.That(unit.Cell, Is.EqualTo(new TacticsCell(0, 0)));
            Assert.That(unit.HasMoved, Is.False);
        }

        [Test]
        public void WaitingFinishesTheUnitAndTheNextPhaseFreesItAgainFromWhereItStands()
        {
            var rules = new TacticsRulesSpec(autoEndTurn: false);
            var game = Start(Build(_row, rules, Player(FighterId, 0, 0), Enemy(FighterId, 4, 0)));
            var unit = game.Units[0];

            Assert.That(game.Move(unit, new TacticsCell(1, 0), out _), Is.True);
            Assert.That(game.Wait(unit), Is.True);
            Assert.That(unit.HasMoved, Is.True);
            Assert.That(unit.HasActed, Is.True);
            Assert.That(game.Phase, Is.EqualTo(TacticsPhase.Player), "autoEndTurn false keeps the phase open after the last unit acts");

            Assert.That(game.EndPlayerPhase(), Is.True);
            Assert.That(game.StepEnemy(), Is.True);

            Assert.That(game.Phase, Is.EqualTo(TacticsPhase.Player));
            Assert.That(unit.HasMoved, Is.False);
            Assert.That(unit.HasActed, Is.False);
            Assert.That(unit.OriginCell, Is.EqualTo(new TacticsCell(1, 0)));
        }
    }
}
