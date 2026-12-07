using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Samples.Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CareerTests
    {
        private const float _step = 0.0625f;
        private const string _spareSlotId = "spare";

        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly string[] _nimbleCarried = { Armory.SturdyFrameId };
        private static readonly string[] _sturdyAndSpring = { Armory.SturdyFrameId, Armory.SpringLegsId };
        private static readonly string[] _nimbleOnly = { Armory.NimbleFrameId };
        private static readonly string[] _unknownPart = { "00000000-0000-4000-8000-000000000000" };
        private static readonly string[] _legsOrSpare = { Armory.LegsSlotId, _spareSlotId };
        private static readonly string[] _swift = { RobotCatalog.SwiftId };
        private static readonly string[] _gone = { "robot.gone" };
        private static readonly string[] _bastion = { RobotCatalog.BastionId };
        private static readonly Side?[] _wonLostWonWon = { Side.Alpha, Side.Bravo, Side.Alpha, Side.Alpha };
        private static readonly TournamentOutcome[] _advancedRetryAdvancedChampion =
        {
            TournamentOutcome.Advanced, TournamentOutcome.Retry, TournamentOutcome.Advanced, TournamentOutcome.Champion,
        };
        private static readonly string[] _onlyParts =
        {
            Armory.NimbleFrameId, Armory.GlideLegsId, Armory.NeedleGunId, Armory.LobBombId, Armory.DrifterPodId,
        };

        private static readonly Holdings _nimble = new Holdings(_nimbleCarried, new[]
        {
            new EquippedItem(Armory.FrameSlotId, Armory.NimbleFrameId),
            new EquippedItem(Armory.LegsSlotId, Armory.SpringLegsId),
            new EquippedItem(Armory.GunSlotId, Armory.NeedleGunId),
            new EquippedItem(Armory.BombSlotId, Armory.LobBombId),
            new EquippedItem(Armory.PodSlotId, Armory.DrifterPodId),
        });

        [Test]
        public void ANewCareerFightsTheFirstRoundWithTheOwnedParts()
        {
            var career = new Career(Content.Default, ArenaTournament.Default, _nimble);

            var game = career.StartRound(RobotCatalog.BastionId);

            Assert.That(career.IsPlaying, Is.True);
            Assert.That(career.Progress.Cleared, Is.Zero);
            Assert.That(game.Robots, Has.Count.EqualTo(2), "the first round is one on one");
            Assert.That(game.RobotSpecOf(Career.PlayerRobotId).Id, Is.EqualTo(RobotCatalog.BastionId));
            Assert.That(game.RobotSpecOf(DuelSeats.SecondId).Id, Is.EqualTo(ArenaTournament.Default.Rounds[0].OpponentIds[0]));
            Assert.That(game.SideOf(Career.PlayerRobotId), Is.EqualTo(Career.PlayerSide));
            Assert.That(game.Stage.Spec.Id, Is.EqualTo(ArenaTournament.Default.Rounds[0].StageId));
            Assert.That(game.First().Health.Max, Is.EqualTo(500), "the owned nimble frame, not the sturdy frame of the bastion");
            Assert.That(game.Second().Health.Max, Is.EqualTo(800), "the opponent uses its robots.json parts");
            Assert.That(career.PlayerBuild.MaxHealth, Is.EqualTo(500));
        }

        [Test]
        public void TheOwnedPartsAreHeldInAnInventoryAndAnEquipmentThatModifiesTheStats()
        {
            var career = new Career(Content.Default, ArenaTournament.Default, _nimble);

            Assert.That(career.Inventory.CountOf(Armory.SturdyFrameId), Is.EqualTo(1), "the frame not in a slot is carried");
            Assert.That(career.Inventory.CountOf(Armory.NimbleFrameId), Is.Zero);
            Assert.That(career.Equipment.ItemIn(Armory.FrameSlotId), Is.EqualTo(Armory.NimbleFrameId));
            Assert.That(career.Stats.Value(ArenaStats.MaxHealth), Is.EqualTo(500f), "600 and the nimble frame's -100");
            Assert.That(career.Owned.SameAs(_nimble), Is.True);

            Assert.That(career.Equipment.TryEquip(Armory.SturdyFrameId, Armory.FrameSlotId), Is.EqualTo(EquipmentResult.Done));

            Assert.That(career.Stats.Value(ArenaStats.MaxHealth), Is.EqualTo(800f), "the equipment swapped the modifiers on the sheet");
            Assert.That(career.PlayerBuild.MaxHealth, Is.EqualTo(800));
            Assert.That(career.Owned.ItemIn(Armory.FrameSlotId), Is.EqualTo(Armory.SturdyFrameId));
            Assert.That(career.Owned.Carried, Is.EqualTo(_nimbleOnly));
        }

        [Test]
        public void AWinAddsTheRewardToTheInventoryAndTheNextRoundUsesTheNextOpponent()
        {
            var career = new Career(Content.Default, ArenaTournament.Default, Holdings.Starter);
            Assert.That(career.Owns(Armory.GlideLegsId), Is.False);
            var game = Started(career);

            Defeat(game, DuelSeats.SecondId);
            var result = career.Finish(game.Winner);

            Assert.That(result.Outcome, Is.EqualTo(TournamentOutcome.Advanced));
            Assert.That(result.RewardItemId, Is.EqualTo(Armory.GlideLegsId));
            Assert.That(result.RewardIsNew, Is.True);
            Assert.That(career.IsPlaying, Is.False);
            Assert.That(career.Owns(Armory.GlideLegsId), Is.True);
            Assert.That(career.Owned.Owns(Armory.GlideLegsId), Is.True);
            Assert.That(career.Inventory.CountOf(Armory.GlideLegsId), Is.EqualTo(1), "the reward is carried, not equipped");
            Assert.That(career.Equipment.ItemIn(Armory.LegsSlotId), Is.EqualTo(Armory.SpringLegsId));
            Assert.That(career.Owned.ChoicesIn(Content.Default.Armory, Armory.LegsSlotId), Has.Count.EqualTo(2));
            Assert.That(career.NextRound, Is.SameAs(ArenaTournament.Default.Rounds[1]));

            var next = career.StartRound(RobotCatalog.BastionId);

            Assert.That(next.RobotSpecOf(DuelSeats.SecondId).Id, Is.EqualTo(RobotCatalog.SwiftId));
            Assert.That(next.Stage.Spec.Id, Is.EqualTo(StageSpec.PillarsId));
        }

        [Test]
        public void ARewardAlreadyCarriedIsNotNewAndIsNotAddedAgain()
        {
            var owned = Holdings.Starter.WithItem(Armory.GlideLegsId);
            var career = new Career(Content.Default, ArenaTournament.Default, owned);
            var game = Started(career);

            Defeat(game, DuelSeats.SecondId);
            var result = career.Finish(game.Winner);

            Assert.That(result.RewardItemId, Is.EqualTo(Armory.GlideLegsId));
            Assert.That(result.RewardIsNew, Is.False);
            Assert.That(career.Inventory.CountOf(Armory.GlideLegsId), Is.EqualTo(1));
            Assert.That(career.Owned.SameAs(owned), Is.True);
        }

        [Test]
        public void ARewardAlreadyInASlotIsNotNewAndIsNotCarriedToo()
        {
            var owned = Holdings.Starter.WithItem(Armory.GlideLegsId).Equip(Armory.LegsSlotId, Armory.GlideLegsId);
            var career = new Career(Content.Default, ArenaTournament.Default, owned);
            Assert.That(career.Inventory.CountOf(Armory.GlideLegsId), Is.Zero, "a part in a slot is out of the inventory");
            Assert.That(career.Owns(Armory.GlideLegsId), Is.True);
            var game = Started(career);

            Defeat(game, DuelSeats.SecondId);
            var result = career.Finish(game.Winner);

            Assert.That(result.RewardIsNew, Is.False);
            Assert.That(career.Inventory.CountOf(Armory.GlideLegsId), Is.Zero);
            Assert.That(career.Equipment.ItemIn(Armory.LegsSlotId), Is.EqualTo(Armory.GlideLegsId));
        }

        [Test]
        public void ALossOrADrawRetriesTheSameRound()
        {
            var career = new Career(Content.Default, ArenaTournament.Default, Holdings.Starter);
            var lost = Started(career);
            Defeat(lost, Career.PlayerRobotId);

            var result = career.Finish(lost.Winner);
            Assert.That(result.Outcome, Is.EqualTo(TournamentOutcome.Retry));
            Assert.That(result.RewardItemId, Is.Empty);
            Assert.Throws<InvalidOperationException>(() => career.Finish(null), "the round is already finished");
            Assert.That(career.Progress.Cleared, Is.Zero);

            Started(career);
            Assert.That(career.Finish(null).Outcome, Is.EqualTo(TournamentOutcome.Retry), "a draw");
            Assert.That(career.Progress.Cleared, Is.Zero);
            Assert.That(career.Owned.SameAs(Holdings.Starter), Is.True);
            Assert.That(career.Owns(Armory.GlideLegsId), Is.False);
        }

        [Test]
        public void AfterTheChampionshipTheNextRoundStartsOver()
        {
            var tournament = ArenaTournament.Default;
            var career = new Career(Content.Default, tournament, Holdings.Starter, new TournamentProgress(tournament, tournament.Rounds.Count - 1));

            Started(career);
            var result = career.Finish(Side.Alpha);

            Assert.That(result.Outcome, Is.EqualTo(TournamentOutcome.Champion));
            Assert.That(career.Progress.IsChampion, Is.True);
            Assert.That(career.NextRound, Is.SameAs(tournament.Rounds[0]));

            career.StartRound(RobotCatalog.BastionId);

            Assert.That(career.Progress.Cleared, Is.Zero);
        }

        [Test]
        public void WinningLosingThenWinningTheRestReachesTheChampionship()
        {
            var tournament = ArenaTournament.Default;
            var career = new Career(Content.Default, tournament, Holdings.Starter);
            var outcomes = new List<TournamentOutcome>();

            foreach (var winner in _wonLostWonWon)
            {
                career.StartRound(RobotCatalog.BastionId);
                outcomes.Add(career.Finish(winner).Outcome);
            }

            Assert.That(outcomes, Is.EqualTo(_advancedRetryAdvancedChampion));
            Assert.That(career.Progress.IsChampion, Is.True);
            Assert.That(career.Owns(Armory.GlideLegsId), Is.True);
        }

        [Test]
        public void ATwoOnTwoRoundIsWonByThePlayerTeamEvenAfterThePlayerFalls()
        {
            var tournament = ArenaTournament.Default;
            var last = tournament.Rounds.Count - 1;
            var career = new Career(Content.Default, tournament, Holdings.Starter, new TournamentProgress(tournament, last));

            var game = Started(career);

            Assert.That(game.Robots, Has.Count.EqualTo(4));
            Assert.That(game.SideOf(Career.PlayerRobotId), Is.EqualTo(Side.Alpha));
            Assert.That(game.SideOf(1), Is.EqualTo(Side.Alpha), "the ally comes right after the player");
            Assert.That(game.RobotSpecOf(1).Id, Is.EqualTo(tournament.Rounds[last].AllyIds[0]));
            Assert.That(game.SideOf(2), Is.EqualTo(Side.Bravo));
            Assert.That(game.SideOf(3), Is.EqualTo(Side.Bravo));

            Fell(game, Career.PlayerRobotId);
            Assert.That(game.State, Is.EqualTo(GameModeState.Playing), "the ally still stands");
            Fell(game, 2);
            Fell(game, 3);

            Assert.That(game.Winner, Is.EqualTo(Side.Alpha));
            Assert.That(career.Finish(game.Winner).Outcome, Is.EqualTo(TournamentOutcome.Champion));
        }

        [Test]
        public void TheOwnedPartsChangeOnlyBetweenRounds()
        {
            var career = new Career(Content.Default, ArenaTournament.Default, Holdings.Starter);
            var draft = career.Owned.Cycle(Content.Default.Armory, Armory.FrameSlotId, 1);
            Assert.That(draft.ItemIn(Armory.FrameSlotId), Is.EqualTo(Armory.NimbleFrameId));
            Assert.That(career.Equipment.ItemIn(Armory.FrameSlotId), Is.EqualTo(Armory.SturdyFrameId), "a draft changes nothing until it is equipped");

            career.Equip(draft);
            Assert.That(career.Equipment.ItemIn(Armory.FrameSlotId), Is.EqualTo(Armory.NimbleFrameId));
            Assert.That(career.Stats.Value(ArenaStats.MaxHealth), Is.EqualTo(500f));

            career.StartRound(RobotCatalog.BastionId);
            Assert.Throws<InvalidOperationException>(() => career.Equip(Holdings.Starter));
            Assert.Throws<InvalidOperationException>(() => career.StartRound(RobotCatalog.BastionId));

            career.Abandon();
            Assert.That(career.IsPlaying, Is.False);
            Assert.That(career.Progress.Cleared, Is.Zero, "leaving is not counted");
            career.Equip(Holdings.Starter);
            Assert.That(career.Stats.Value(ArenaStats.MaxHealth), Is.EqualTo(800f));
            Assert.Throws<ArgumentNullException>(() => career.Equip(null));
        }

        [Test]
        public void AnEmptySlotIsAllowedAndItsModifiersGoAway()
        {
            var bare = new Holdings(_sturdyAndSpring, new[] { new EquippedItem(Armory.GunSlotId, Armory.NeedleGunId) });
            var career = new Career(Content.Default, ArenaTournament.Default, bare);

            Assert.That(career.Equipment.ItemIn(Armory.FrameSlotId), Is.Null);
            Assert.That(career.Stats.Value(ArenaStats.MaxHealth), Is.EqualTo(ArenaStats.DefaultMaxHealth));
            Assert.That(career.PlayerBuild.ShotIn(Armory.BombSlotId), Is.Null);
            Assert.DoesNotThrow(() => career.StartRound(RobotCatalog.BastionId));
        }

        [Test]
        public void RefusesWhatDoesNotFitTheContent()
        {
            var content = Content.Default;
            var other = new Tournament(new[] { new TournamentRound(_swift, null, StageSpec.OpenId) });
            var unknownCarried = new Holdings(_unknownPart, null);
            var wrongSlot = new Holdings(null, new[] { new EquippedItem(Armory.LegsSlotId, Armory.NimbleFrameId) });
            var unknownSlot = new Holdings(null, new[] { new EquippedItem("wings", Armory.NimbleFrameId) });
            var missingRound = new Tournament(new[] { new TournamentRound(_gone, null, StageSpec.OpenId) });
            var crowdedRound = new Tournament(new[] { new TournamentRound(_bastion, _swift, StageSpec.OpenId) });

            Assert.Throws<ArgumentNullException>(() => new Career(null, ArenaTournament.Default, Holdings.Starter));
            Assert.Throws<ArgumentNullException>(() => new Career(content, null, Holdings.Starter));
            Assert.Throws<ArgumentNullException>(() => new Career(content, ArenaTournament.Default, null));
            Assert.Throws<ArgumentException>(() => new Career(content, ArenaTournament.Default, unknownCarried));
            Assert.Throws<ArgumentException>(() => new Career(content, ArenaTournament.Default, wrongSlot));
            Assert.Throws<ArgumentException>(() => new Career(content, ArenaTournament.Default, unknownSlot));
            Assert.That(Assert.Throws<ArgumentException>(() => new Career(content, missingRound, Holdings.Starter)).Message, Does.Contain("robot.gone"));
            Assert.That(
                Assert.Throws<ArgumentException>(() => new Career(content, crowdedRound, Holdings.Starter)).Message,
                Does.Contain(StageSpec.OpenId).And.Contain("Alpha"),
                "the open stage has one spawn for the player team");
            Assert.Throws<ArgumentException>(() => new Career(content, ArenaTournament.Default, Holdings.Starter, new TournamentProgress(other)));

            var career = new Career(content, ArenaTournament.Default, Holdings.Starter);
            Assert.Throws<ArgumentException>(() => career.Equip(wrongSlot));
            Assert.That(career.Owned.SameAs(Holdings.Starter), Is.True, "a refused draft leaves the parts as they were");
            Assert.That(career.Owns(null), Is.False);
        }

        [Test]
        public void TheTournamentAndTheStarterAreReadFromTheirJson()
        {
            var problems = new List<string>();

            var tournament = Career.ReadTournament(
                new ContentSource("{ \"rounds\": [ { \"robotId\": \"robot.swift\", \"stageId\": \"stage.open\", \"rewardPartId\": \"" + Armory.GlideLegsId + "\" } ] }", "tournament.json"),
                Content.Default,
                problems);
            var starter = Career.ReadStarter(
                new ContentSource(
                    "{ \"items\": [\"" + Armory.SturdyFrameId + "\"], \"equipped\": ["
                    + "{ \"slotId\": \"frame\", \"itemId\": \"" + Armory.NimbleFrameId + "\" }, "
                    + "{ \"slotId\": \"gun\", \"itemId\": \"" + Armory.NeedleGunId + "\" } ] }",
                    "starter.json"),
                Content.Default,
                problems);

            Assert.That(problems, Is.Empty);
            Assert.That(tournament.Rounds, Has.Count.EqualTo(1));
            Assert.That(tournament.Rounds[0].OpponentIds, Is.EqualTo(_swift));
            Assert.That(tournament.Rounds[0].RewardItemId, Is.EqualTo(Armory.GlideLegsId));
            Assert.That(starter.Carried, Is.EqualTo(_nimbleCarried));
            Assert.That(starter.ItemIn(Armory.FrameSlotId), Is.EqualTo(Armory.NimbleFrameId));
            Assert.That(starter.ItemIn(Armory.GunSlotId), Is.EqualTo(Armory.NeedleGunId));
            Assert.That(starter.ItemIn(Armory.LegsSlotId), Is.Null);
        }

        [Test]
        public void AMissingOrBrokenFileIsReportedAndTheBuiltInIsUsed()
        {
            var problems = new List<string>();

            var missing = Career.ReadTournament(new ContentSource(null, "Resources/GameKitArena/tournament.json"), Content.Default, problems);
            var broken = Career.ReadStarter(new ContentSource("{ not json", "starter.json"), Content.Default, problems);

            Assert.That(missing, Is.SameAs(ArenaTournament.Default));
            Assert.That(broken, Is.SameAs(Holdings.Starter));
            Assert.That(problems, Has.Count.EqualTo(2));
            Assert.That(problems[0], Is.EqualTo("[Arena] no 'Resources/GameKitArena/tournament.json' was found; using the built-in defaults"));
            Assert.That(problems[1], Does.StartWith(Log.Tag + " ").And.Contain("starter.json").And.EndWith("; using the built-in defaults"));
        }

        [Test]
        public void TheBuiltInsThatDoNotFitTheGameJsonFallBackToItsRobots()
        {
            var items = new List<ItemSpec>();
            var equipment = new List<EquipmentItemSpec>();
            foreach (var id in _onlyParts)
            {
                items.Add(Armory.Default.FindItem(id));
                equipment.Add(Armory.Default.Equipment.FindItem(id));
            }

            var armory = new Armory(items, new EquipmentSpec(Armory.DefaultSourcePrefix, Armory.Default.Slots, equipment), Armory.DefaultFireSlots);
            var only = new RobotSpec("robot.only", "game.robot.only", new[]
            {
                new EquippedItem(Armory.FrameSlotId, Armory.NimbleFrameId),
                new EquippedItem(Armory.LegsSlotId, Armory.GlideLegsId),
                new EquippedItem(Armory.GunSlotId, Armory.NeedleGunId),
            });
            var content = new Content(Spec.Default, armory, new RobotCatalog(new[] { only }), StageSpec.Defaults);

            var tournament = Career.FallbackTournament(content);
            var owned = Career.FallbackOwned(content);

            Assert.That(tournament.Rounds, Has.Count.EqualTo(1));
            Assert.That(tournament.Rounds[0].OpponentIds, Has.Count.EqualTo(1));
            Assert.That(tournament.Rounds[0].OpponentIds[0], Is.EqualTo("robot.only"));
            Assert.That(tournament.Rounds[0].AllyIds, Is.Empty);
            Assert.That(tournament.Rounds[0].StageId, Is.EqualTo(StageSpec.Defaults[0].Id));
            Assert.That(tournament.Rounds[0].HasReward, Is.False);
            Assert.That(owned.Carried, Is.Empty);
            Assert.That(owned.Equipped, Is.EqualTo(only.Equipped));
            Assert.DoesNotThrow(() => new Career(content, tournament, owned).StartRound("robot.only"));
        }

        [Test]
        public void TheFallbackEquipsAPartTheRobotUsesTwiceOnlyOnce()
        {
            // 既定の所持が組めないよう、脚 1 つだけの表にする。脚は legs と spare のどちらにも入る。
            var legs = Armory.Default.Equipment.FindItem(Armory.SpringLegsId);
            var slots = new List<EquipmentSlotSpec>(Armory.Default.Slots) { new EquipmentSlotSpec(_spareSlotId) };
            var armory = new Armory(
                new[] { Armory.Default.FindItem(Armory.SpringLegsId) },
                new EquipmentSpec(Armory.DefaultSourcePrefix, slots, new[] { new EquipmentItemSpec(legs.ItemId, _legsOrSpare, legs.Modifiers) }),
                Armory.DefaultFireSlots);
            var robot = new RobotSpec("robot.twin", "game.robot.twin", new[]
            {
                new EquippedItem(Armory.LegsSlotId, Armory.SpringLegsId),
                new EquippedItem(_spareSlotId, Armory.SpringLegsId),
            });
            var content = new Content(Spec.Default, armory, new RobotCatalog(new[] { robot }), StageSpec.Defaults);

            var owned = Career.FallbackOwned(content);

            Assert.That(owned.Equipped, Has.Count.EqualTo(1));
            Assert.That(owned.ItemIn(Armory.LegsSlotId), Is.EqualTo(Armory.SpringLegsId));
            Assert.That(owned.ItemIn(_spareSlotId), Is.Null);
            Assert.DoesNotThrow(() => new Career(content, Career.FallbackTournament(content), owned));
        }

        private static Game Started(Career career)
        {
            var game = career.StartRound(RobotCatalog.BastionId);
            game.Start();
            return game;
        }

        // 決着は体力からしか決まらないので、負かす機体の体力を空にして 1 刻み進める。
        private static void Defeat(Game game, int robotId)
        {
            var health = game.RobotOf(robotId).Health;
            health.TakeDamage(health.Max);
            game.Step(new InputFrame[game.Robots.Count], _step);
            Assert.That(game.State, Is.EqualTo(GameModeState.Ended));
        }

        private static void Fell(Game game, int robotId)
        {
            var health = game.RobotOf(robotId).Health;
            health.TakeDamage(health.Max);
            game.Step(new InputFrame[game.Robots.Count], _step);
        }
    }
}
