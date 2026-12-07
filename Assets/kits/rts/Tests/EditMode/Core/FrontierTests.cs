using System;
using System.Linq;
using GameKit.Core;
using GameKit.Navigation;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    // キットの戦場 (frontier) を、出荷する文法の声だけで採集から攻めるまで進められるかを確かめる。
    public sealed class FrontierTests
    {
        private static readonly string[] _landmarkIds =
        {
            "north_bridge", "south_bridge", "east_hill", "west_woods", "west_mine", "center_mine", "home_base", "enemy_base",
        };

        private static readonly string[] _unitTypes = { UnitSpec.WorkerId, UnitSpec.SoldierId, UnitSpec.ArcherId, UnitSpec.RiderId };

        private static readonly string[] _factionWithoutStart = { "green" };

        [Test]
        public void TheFrontierIsAOneOnOneWithNamedPlacesTwoResourcesAndFourUnitTypes()
        {
            var map = Content.Default.FindMap(MapSpec.FrontierId);

            Assert.That(Content.Default.Maps[0].Id, Is.EqualTo(MapSpec.DefaultId), "the first map stays the crossing");
            Assert.That(map.Landmarks.Select(l => l.Id), Is.EqualTo(_landmarkIds));
            Assert.That(map.Sites.Select(s => s.ResourceId).Distinct(), Is.EquivalentTo(new[] { ResourceSpec.OreId, ResourceSpec.WoodId }));
            Assert.That(map.Starts.Select(s => s.FactionId), Is.EqualTo(new[] { FactionSpec.BlueId, FactionSpec.RedId }));
            foreach (var start in map.Starts)
            {
                Assert.That(start.Units.Select(u => u.TypeId).Distinct(), Is.EquivalentTo(_unitTypes), start.FactionId);
                Assert.That(start.Buildings.Select(b => b.TypeId), Is.EqualTo(new[] { BuildingSpec.HeadquartersId, BuildingSpec.BarracksId }), start.FactionId);
            }
        }

        [Test]
        public void TheCodeMapsKeepNoReadingsAndTheShippedMapsGiveEveryLandmarkOne()
        {
            foreach (var map in Content.Default.Maps)
            {
                foreach (var landmark in map.Landmarks)
                {
                    Assert.That(landmark.Voice, Is.Null, map.Id + "." + landmark.Id);
                    Assert.That(landmark.Reading, Is.Empty, map.Id + "." + landmark.Id);
                    Assert.That(landmark.Aliases, Is.Empty, map.Id + "." + landmark.Id);
                }
            }

            foreach (var map in VoiceField.ShippedMaps().Maps)
            {
                foreach (var landmark in map.Landmarks)
                {
                    Assert.That(landmark.Voice, Is.Not.Null, map.Id + "." + landmark.Id);
                    Assert.That(landmark.Reading, Is.Not.Empty, map.Id + "." + landmark.Id);
                }
            }
        }

        [Test]
        public void TheBarracksMakesEverySoldierType()
        {
            Assert.That(RtsEconomySpec.Default.TryFindBuilding(BuildingSpec.BarracksId, out var barracks), Is.True);
            Assert.That(barracks.Produces, Is.EqualTo(new[] { UnitSpec.SoldierId, UnitSpec.ArcherId, UnitSpec.RiderId }));
        }

        [Test]
        public void AWorkerSquadToldToGatherAtTheWoodsBringsWoodHome()
        {
            var match = new StandardMatch(VoiceField.ShippedMaps(), mapId: MapSpec.FrontierId);
            var commander = Commander(match);
            var workers = Blue(match, UnitSpec.WorkerId);
            commander.Squads.Assign(RtsVoiceSpec.AlphaId, workers.Select(u => u.Id).ToArray());
            var woods = match.Game.Sites.Single(s => s.Cell == new Cell(7, 14));

            var result = commander.Hear("アルファ、西の森で採れ");

            Assert.That(result.IsAccepted, Is.True, result.Refusal.ToString());
            Assert.That(result.IntentId, Is.EqualTo(VoiceSlots.GatherIntent));
            Assert.That(result.Commands[0].Order.KindId, Is.EqualTo(RtsEconomy.GatherKindId));
            Assert.That(result.Commands[0].Order.Target.EntityId, Is.EqualTo(woods.Id), "the wood nearest the west woods");
            Assert.That(result.Commands[0].UnitIds, Is.EquivalentTo(workers.Select(u => u.Id)));

            var blue = match.Game.FindFaction(FactionSpec.BlueId);
            for (var i = 0; i < 1200 && blue.StockOf(ResourceSpec.WoodId) == 0; i++)
            {
                match.Game.Step();
            }

            Assert.That(blue.StockOf(ResourceSpec.WoodId), Is.GreaterThan(0));
        }

        [Test]
        public void AMixedSquadSendsOnlyItsWorkersToGather()
        {
            var match = new StandardMatch(Content.Default, mapId: MapSpec.FrontierId);
            var commander = Commander(match);
            var worker = Blue(match, UnitSpec.WorkerId)[0];
            var soldier = Blue(match, UnitSpec.SoldierId)[0];
            commander.Squads.Assign(RtsVoiceSpec.AlphaId, new[] { worker.Id, soldier.Id });

            var result = commander.Hear("アルファ、資源を集めろ");

            Assert.That(result.IsAccepted, Is.True, result.Refusal.ToString());
            Assert.That(result.Commands[0].UnitIds, Is.EqualTo(new[] { worker.Id }));
            Assert.That(match.Game.TryFindSite(result.Commands[0].Order.Target.EntityId, out _), Is.True);
        }

        [Test]
        public void ASquadWithoutWorkersIsRefusedGathering()
        {
            var match = new StandardMatch(Content.Default, mapId: MapSpec.FrontierId);
            var commander = Commander(match);
            commander.Squads.Assign(RtsVoiceSpec.BravoId, Blue(match, UnitSpec.SoldierId).Select(u => u.Id).ToArray());

            var result = commander.Hear("ブラボー、資源を集めろ");

            Assert.That(result.Refusal, Is.EqualTo(VoiceOrderRefusal.NoWorkers));
            Assert.That(result.Commands, Is.Empty);
            Assert.That(commander.TakeReplies().Single().TextKey, Is.EqualTo(RtsVoiceSpec.DefaultRefusedKeyPrefix + "noWorkers"));
        }

        [Test]
        public void GatheringWithNoSeenResourceIsRefused()
        {
            var field = VoiceField.New();
            var commander = field.Commander();
            var worker = Battlefield.Spawn(field.Game, UnitSpec.WorkerId, FactionSpec.BlueId, 3.5f, 10.5f);
            commander.Squads.Assign(RtsVoiceSpec.AlphaId, new[] { worker.Id });

            var result = commander.Hear("アルファ、採掘しろ");

            Assert.That(result.Refusal, Is.EqualTo(VoiceOrderRefusal.NoResource));
            Assert.That(commander.TakeReplies().Single().TextKey, Is.EqualTo(RtsVoiceSpec.DefaultRefusedKeyPrefix + "noResource"));
        }

        [Test]
        public void TheBarracksMakesSoldiersByVoiceAndAsksForWoodForArchers()
        {
            var match = new StandardMatch(Content.Default, mapId: MapSpec.FrontierId);
            var commander = Commander(match);
            var barracks = match.Game.Buildings.Single(b => b.FactionId == FactionSpec.BlueId && b.TypeId == BuildingSpec.BarracksId);

            var soldier = commander.Hear("兵舎で兵士を作れ");
            var archer = commander.Hear("兵舎で弓兵を作れ");

            Assert.That(soldier.IsAccepted, Is.True, soldier.Refusal.ToString());
            Assert.That(soldier.BuildingId, Is.EqualTo(barracks.Id));
            Assert.That(match.Economy.QueueOf(barracks.Id), Is.EqualTo(new[] { UnitSpec.SoldierId }));
            Assert.That(archer.Refusal, Is.EqualTo(VoiceOrderRefusal.NotEnoughResources), "archers cost wood, and the match starts with none");
        }

        [Test]
        public void ASquadToldToAttackTheEnemyBaseMarchesOnIt()
        {
            var match = new StandardMatch(VoiceField.ShippedMaps(), mapId: MapSpec.FrontierId);
            var commander = Commander(match);
            var army = match.Game.Units.Where(u => u.FactionId == FactionSpec.BlueId && u.TypeId != UnitSpec.WorkerId).Select(u => u.Id).ToArray();
            commander.Squads.Assign(RtsVoiceSpec.BravoId, army);

            var result = commander.Hear("ブラボー、敵の本拠を攻めろ");

            Assert.That(result.IsAccepted, Is.True, result.Refusal.ToString());
            Assert.That(result.Commands[0].Order.KindId, Is.EqualTo(BattleOrders.AttackMoveId));
            Assert.That(Cell.Containing(result.Commands[0].Order.Target.Point), Is.EqualTo(new Cell(26, 10)));
        }

        [Test]
        public void TheRedAiPlaysTheFrontierAfterTheBattleAndTheEconomy()
        {
            var match = new StandardMatch(
                Content.Default, mapId: MapSpec.FrontierId, ai: AiSpec.Default.Find(), aiFactionIds: new[] { FactionSpec.RedId });

            Assert.That(match.Ais.Select(a => a.FactionId), Is.EqualTo(new[] { FactionSpec.RedId }));
            Assert.That(match.Game.Setup.Systems, Is.EqualTo(new IMatchSystem[] { match.Battle, match.Economy, match.Ais[0] }));

            var redGathers = false;
            for (var i = 0; i < 600 && !redGathers; i++)
            {
                match.Game.Step();
                redGathers = match.Game.Units.Any(
                    u => u.FactionId == FactionSpec.RedId && u.CurrentOrder != null && u.CurrentOrder.KindId == RtsEconomy.GatherKindId);
            }

            Assert.That(redGathers, Is.True, "the ai sends its idle workers to the resources it sees");
        }

        [Test]
        public void NoAiIsMadeWithoutADifficultyOrForAFactionWithoutAStart()
        {
            Assert.That(new StandardMatch(Content.Default, mapId: MapSpec.FrontierId).Ais, Is.Empty);
            Assert.That(new StandardMatch(Content.Default, mapId: MapSpec.FrontierId, aiFactionIds: new[] { FactionSpec.RedId }).Ais, Is.Empty);
            Assert.Throws<ArgumentException>(
                () => new StandardMatch(Content.Default, mapId: MapSpec.FrontierId, ai: AiSpec.Default.Find(), aiFactionIds: _factionWithoutStart));
        }

        [Test]
        public void TheOtherStartsAreEveryFactionButThePlayers()
        {
            var map = Content.Default.FindMap(MapSpec.FrontierId);

            Assert.That(StandardMatch.OtherStarts(map, FactionSpec.BlueId), Is.EqualTo(new[] { FactionSpec.RedId }));
            Assert.That(StandardMatch.OtherStarts(map, FactionSpec.RedId), Is.EqualTo(new[] { FactionSpec.BlueId }));
            Assert.Throws<ArgumentNullException>(() => StandardMatch.OtherStarts(null, FactionSpec.BlueId));
        }

        private static VoiceCommander Commander(StandardMatch match)
        {
            return new VoiceCommander(
                match.Game, FactionSpec.BlueId, VoiceField.ShippedSpec(match.Game.Content), new GameLanguage("ja"), battle: match.Battle, economy: match.Economy);
        }

        private static Unit[] Blue(StandardMatch match, string typeId)
        {
            return match.Game.Units.Where(u => u.FactionId == FactionSpec.BlueId && u.TypeId == typeId).ToArray();
        }
    }
}
