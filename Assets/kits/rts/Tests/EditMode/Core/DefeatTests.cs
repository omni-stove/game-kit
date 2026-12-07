using System;
using System.Collections.Generic;
using System.Linq;
using GameKit.Navigation;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class DefeatTests
    {
        [Test]
        public void LosingEveryBaseLosesTheMatch()
        {
            var game = GameTests.NewGame(0);
            var redBase = game.Buildings.Single(building => building.FactionId == FactionSpec.RedId);

            game.Step();
            Assert.That(game.Ended, Is.False);

            game.Damage(redBase.Id, redBase.Spec.MaxHealth);
            game.Step();

            Assert.That(game.FindFaction(FactionSpec.RedId).Defeated, Is.True);
            Assert.That(game.FindFaction(FactionSpec.RedId).DefeatedTick, Is.EqualTo(2));
            Assert.That(game.FindFaction(FactionSpec.BlueId).Defeated, Is.False);
            Assert.That(game.Ended, Is.True);
            Assert.That(game.WinnerId, Is.EqualTo(FactionSpec.BlueId));
            Assert.That(game.Events.Select(e => (e.Kind, e.FactionId)), Is.EqualTo(new[]
            {
                (MatchEventKind.BuildingDestroyed, FactionSpec.RedId),
                (MatchEventKind.FactionDefeated, FactionSpec.RedId),
                (MatchEventKind.Ended, FactionSpec.BlueId),
            }));
        }

        [Test]
        public void AFactionKeepsPlayingWhileItHasABaseLeft()
        {
            var game = GameTests.NewGame(0);
            var extra = game.PlaceBuilding(BuildingSpec.HeadquartersId, FactionSpec.RedId, new Cell(14, 1));
            var first = game.Buildings.First(building => building.FactionId == FactionSpec.RedId);

            game.Damage(first.Id, first.Spec.MaxHealth);
            game.Step();
            Assert.That(game.Ended, Is.False);

            game.Damage(extra.Id, extra.Spec.MaxHealth);
            game.Step();
            Assert.That(game.WinnerId, Is.EqualTo(FactionSpec.BlueId));
        }

        [Test]
        public void ABuildingThatIsNotABaseDoesNotKeepAFactionIn()
        {
            var game = GameTests.NewGame(0);
            game.PlaceBuilding(BuildingSpec.BarracksId, FactionSpec.RedId, new Cell(14, 1));
            var redBase = game.Buildings.First(building => building.FactionId == FactionSpec.RedId);

            game.Damage(redBase.Id, redBase.Spec.MaxHealth);
            game.Step();

            Assert.That(game.WinnerId, Is.EqualTo(FactionSpec.BlueId));
        }

        [Test]
        public void LosingEveryBaseOnTheSameTickIsADraw()
        {
            var game = GameTests.NewGame(0);
            foreach (var building in game.Buildings.ToArray())
            {
                game.Damage(building.Id, building.Spec.MaxHealth);
            }

            game.Step();

            Assert.That(game.Ended, Is.True);
            Assert.That(game.WinnerId, Is.Null);
            Assert.That(game.Factions.All(faction => faction.Defeated), Is.True);
            Assert.That(game.Events[game.Events.Count - 1].Kind, Is.EqualTo(MatchEventKind.Ended));
        }

        [Test]
        public void AnEndedMatchDoesNotTickAnyMore()
        {
            var game = GameTests.NewGame(0);
            var redBase = game.Buildings.Single(building => building.FactionId == FactionSpec.RedId);
            game.Damage(redBase.Id, redBase.Spec.MaxHealth);
            game.Step();

            game.Step();
            Assert.That(game.Advance(1f), Is.Zero);

            Assert.That(game.Tick, Is.EqualTo(1));
        }

        [Test]
        public void ARulesFileCanAddTheTypesLostCondition()
        {
            var problems = new List<string>();
            var content = ContentJsonTests.Read(problems, rules: Json.Of("{ 'defeat': [ { 'kind': 'basesLost' }, { 'kind': 'typesLost', 'ids': ['soldier'] } ] }"));
            Assert.That(problems, Is.Empty);
            var game = new Game(content, new MatchSetup());
            var redSoldier = game.Units.Single(unit => unit.FactionId == FactionSpec.RedId && unit.TypeId == UnitSpec.SoldierId);

            game.Damage(redSoldier.Id, redSoldier.Spec.MaxHealth);
            game.Step();

            Assert.That(game.WinnerId, Is.EqualTo(FactionSpec.BlueId));
        }

        [Test]
        public void TheEverythingLostConditionWaitsForTheLastUnit()
        {
            var problems = new List<string>();
            var content = ContentJsonTests.Read(problems, rules: Json.Of("{ 'defeat': [ { 'kind': 'everythingLost' } ] }"));
            Assert.That(problems, Is.Empty);
            var game = new Game(content, new MatchSetup());
            var red = game.Buildings.Where(building => building.FactionId == FactionSpec.RedId).Select(building => building.Id)
                .Concat(game.Units.Where(unit => unit.FactionId == FactionSpec.RedId).Select(unit => unit.Id))
                .ToArray();

            foreach (var id in red.Take(red.Length - 1))
            {
                game.Damage(id, 10000);
            }

            game.Step();
            Assert.That(game.Ended, Is.False);

            game.Damage(red[red.Length - 1], 10000);
            game.Step();
            Assert.That(game.WinnerId, Is.EqualTo(FactionSpec.BlueId));
        }

        [Test]
        public void AGameCanRegisterItsOwnConditionAndNameItInTheRules()
        {
            var kinds = DefeatKinds.Standard().Register("broke", spec => new Broke());
            var problems = new List<string>();
            var content = ContentJsonTests.Read(problems, rules: Json.Of("{ 'defeat': [ { 'kind': 'broke' } ] }"), defeatKinds: kinds);
            Assert.That(problems, Is.Empty);
            var game = new Game(content, new MatchSetup(defeats: kinds));

            game.Step();
            Assert.That(game.Ended, Is.False);

            Assert.That(game.TrySpend(FactionSpec.RedId, new Dictionary<string, int> { { ResourceSpec.OreId, RulesSpec.DefaultStartingOre } }), Is.True);
            game.Step();
            Assert.That(game.WinnerId, Is.EqualTo(FactionSpec.BlueId));
        }

        [Test]
        public void AConditionKindTheSetupDoesNotKnowIsRefusedWhenTheMatchIsMade()
        {
            var kinds = DefeatKinds.Standard().Register("broke", spec => new Broke());
            var content = ContentJsonTests.Read(new List<string>(), rules: Json.Of("{ 'defeat': [ { 'kind': 'broke' } ] }"), defeatKinds: kinds);

            var e = Assert.Throws<ArgumentException>(() => new Game(content, new MatchSetup()));
            Assert.That(e.Message, Does.Contain("'broke'"));
        }

        [Test]
        public void TheStandardKindsCheckTheirIds()
        {
            var kinds = DefeatKinds.Standard();

            Assert.That(kinds.Ids, Is.EqualTo(new[] { DefeatKinds.BasesLostId, DefeatKinds.EverythingLostId, DefeatKinds.TypesLostId }));
            Assert.Throws<ArgumentException>(() => kinds.Create(new DefeatSpec(DefeatKinds.BasesLostId, new[] { UnitSpec.SoldierId })));
            Assert.Throws<ArgumentException>(() => kinds.Create(new DefeatSpec(DefeatKinds.TypesLostId)));
            Assert.Throws<ArgumentException>(() => kinds.Register(DefeatKinds.BasesLostId, spec => new Broke()));
        }

        private sealed class Broke : IDefeatCondition
        {
            public bool IsDefeated(Game game, string factionId)
            {
                return game.FindFaction(factionId).StockOf(ResourceSpec.OreId) == 0;
            }
        }
    }
}
