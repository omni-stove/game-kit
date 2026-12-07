using System;
using System.Linq;
using GameKit.Navigation;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class SquadsTests
    {
        private static readonly int[] _tenEleven = { 10, 11 };
        private static readonly int[] _elevenTwelve = { 11, 12 };
        private static readonly int[] _ten = { 10 };
        private static readonly int[] _twelve = { 12 };
        private static readonly int[] _thirteenTwelve = { 13, 12 };
        private static readonly int[] _twelveThirteen = { 12, 13 };
        private static readonly int[] _one = { 1 };

        [Test]
        public void TheDefaultSquadsAreAlphaToDeltaOnTheDigitKeysOneToFour()
        {
            Assert.That(
                RtsVoiceSpec.Default.Squads.Select(squad => (squad.Id, squad.Number, squad.NameKey)),
                Is.EqualTo(new[]
                {
                    ("alpha", 1, "rts.squad.alpha"),
                    ("bravo", 2, "rts.squad.bravo"),
                    ("charlie", 3, "rts.squad.charlie"),
                    ("delta", 4, "rts.squad.delta"),
                }));
        }

        [Test]
        public void ADigitKeyFindsTheSameSquadAsItsName()
        {
            var squads = new Squads(FactionSpec.BlueId, RtsVoiceSpec.Default.Squads);

            Assert.That(squads.FindByNumber(2), Is.SameAs(squads.Find(RtsVoiceSpec.BravoId)));
            Assert.That(squads.FindByNumber(9), Is.Null);
        }

        [Test]
        public void AssigningMovesAUnitOutOfItsFormerSquad()
        {
            var squads = new Squads(FactionSpec.BlueId, RtsVoiceSpec.Default.Squads);
            squads.Assign(RtsVoiceSpec.AlphaId, _tenEleven);

            squads.Assign(RtsVoiceSpec.BravoId, _elevenTwelve);

            Assert.That(squads.IdsOf(RtsVoiceSpec.AlphaId), Is.EqualTo(_ten));
            Assert.That(squads.IdsOf(RtsVoiceSpec.BravoId), Is.EqualTo(_elevenTwelve));
            Assert.That(squads.SquadOf(11), Is.EqualTo(RtsVoiceSpec.BravoId));
        }

        [Test]
        public void AssigningAgainReplacesTheSquadAndAddingKeepsIt()
        {
            var squads = new Squads(FactionSpec.BlueId, RtsVoiceSpec.Default.Squads);
            squads.Assign(RtsVoiceSpec.AlphaId, _tenEleven);

            squads.Assign(RtsVoiceSpec.AlphaId, _twelve);
            squads.Add(RtsVoiceSpec.AlphaId, _thirteenTwelve);

            Assert.That(squads.IdsOf(RtsVoiceSpec.AlphaId), Is.EqualTo(_twelveThirteen));
            Assert.That(squads.SquadOf(10), Is.Null);
        }

        [Test]
        public void UnitsOfListsOnlyLivingUnitsOfTheFactionAndPruneDropsTheDead()
        {
            var game = Battlefield.NewGame(new Battle(), Battlefield.Rows(16, 8), new Cell(0, 0), new Cell(12, 4));
            var mine = Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 5.5f, 1.5f);
            var dead = Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 6.5f, 1.5f);
            var theirs = Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.RedId, 7.5f, 1.5f);
            var squads = new Squads(FactionSpec.BlueId, RtsVoiceSpec.Default.Squads);
            squads.Assign(RtsVoiceSpec.AlphaId, new[] { mine.Id, dead.Id, theirs.Id });
            game.Damage(dead.Id, dead.Health);

            Assert.That(squads.UnitsOf(game, RtsVoiceSpec.AlphaId), Is.EqualTo(new[] { mine }));

            game.Step();
            squads.Prune(game);

            Assert.That(squads.IdsOf(RtsVoiceSpec.AlphaId), Is.EqualTo(new[] { mine.Id, theirs.Id }));
        }

        [Test]
        public void TwoSquadsOnOneDigitKeyAreRefused()
        {
            var specs = new[] { new SquadSpec("alpha", 1), new SquadSpec("bravo", 1) };

            Assert.Throws<ArgumentException>(() => new Squads(FactionSpec.BlueId, specs));
            Assert.Throws<ArgumentException>(() => new RtsVoiceSpec(specs));
        }

        [TestCase(-1)]
        [TestCase(10)]
        public void ANumberOffTheDigitKeysIsRefused(int number)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SquadSpec("alpha", number));
        }

        [Test]
        public void ASquadIdMayNotTakeTheMarkOfAllOrLast()
        {
            Assert.Throws<ArgumentException>(() => new SquadSpec(VoiceSlots.AllId, 1));
        }

        [Test]
        public void AnUnknownSquadIsRefused()
        {
            var squads = new Squads(FactionSpec.BlueId, RtsVoiceSpec.Default.Squads);

            Assert.Throws<ArgumentOutOfRangeException>(() => squads.Assign("echo", _one));
        }
    }
}
