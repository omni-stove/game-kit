using System.Globalization;
using System.Linq;
using System.Numerics;
using GameKit.Core;
using GameKit.Navigation;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    // 出荷する voice.json の文法で、言った文が班への RTS の命令と返事になるかを確かめる。
    public sealed class VoiceCommanderTests
    {
        private const string _accepted = "rts.voice.reply.accepted";
        private const string _refused = "rts.voice.reply.refused.";

        private static readonly string[] _soldierAtHeadquarters = { "rts.unit.soldier", "rts.building.headquarters" };
        private static readonly string[] _workerName = { "rts.unit.worker" };
        private static readonly string[] _twoWorkers = { UnitSpec.WorkerId, UnitSpec.WorkerId };
        private static readonly string[] _unitKinds = { UnitSpec.WorkerId, UnitSpec.SoldierId, UnitSpec.ArcherId, UnitSpec.RiderId };
        private static readonly string[] _squadCandidates =
        {
            RtsVoiceSpec.AlphaId, RtsVoiceSpec.BravoId, RtsVoiceSpec.CharlieId, RtsVoiceSpec.DeltaId, VoiceSlots.AllId, VoiceSlots.LastId,
        };

        [Test]
        public void BravoAttackTheNorthBridgeIsAnAttackMoveOfTheBravoSquad()
        {
            var field = VoiceField.New();
            var commander = field.Commander();
            var bravo = field.Spawn(commander, RtsVoiceSpec.BravoId, 3, 3.5f, 9.5f);
            field.Spawn(commander, RtsVoiceSpec.AlphaId, 2, 3.5f, 7.5f);

            var result = commander.Hear("ブラボー、北の橋を攻めろ");

            Assert.That(result.IsAccepted, Is.True, result.Refusal.ToString());
            Assert.That(result.IntentId, Is.EqualTo(VoiceSlots.AttackIntent));
            Assert.That(result.SquadId, Is.EqualTo(RtsVoiceSpec.BravoId));
            Assert.That(result.Commands, Has.Count.EqualTo(1));
            var command = result.Commands[0];
            Assert.That(command.FactionId, Is.EqualTo(FactionSpec.BlueId));
            Assert.That(command.UnitIds, Is.EqualTo(bravo.Select(unit => unit.Id).ToArray()), "only the bravo squad, not alpha");
            Assert.That(command.Order.KindId, Is.EqualTo(BattleOrders.AttackMoveId));
            Assert.That(command.Order.Target.Kind, Is.EqualTo(OrderTargetKind.Point));
            Assert.That(command.Order.Target.Point, Is.EqualTo(VoiceField.NorthBridge.Center));

            field.Game.Step();

            Assert.That(bravo.Select(unit => unit.CurrentOrder?.KindId), Is.All.EqualTo(BattleOrders.AttackMoveId));
            Assert.That(commander.LastSquadId, Is.EqualTo(RtsVoiceSpec.BravoId));
            Assert.That(commander.LastTarget.Point, Is.EqualTo(VoiceField.NorthBridge.Center));
            var reply = commander.TakeReplies().Single();
            Assert.That(reply.Kind, Is.EqualTo(VoiceReplyKind.Accepted));
            Assert.That(reply.SpeakerKey, Is.EqualTo("rts.squad.bravo"));
            Assert.That(reply.TextKey, Is.EqualTo(_accepted));
            Assert.That(reply.SquadId, Is.EqualTo(RtsVoiceSpec.BravoId));
        }

        [Test]
        public void TheSquadJustSpokenToIsWhomTheLastSquadPointsAt()
        {
            var field = VoiceField.New();
            var commander = field.Commander();
            var bravo = field.Spawn(commander, RtsVoiceSpec.BravoId, 2, 3.5f, 9.5f);
            field.Spawn(commander, RtsVoiceSpec.AlphaId, 2, 3.5f, 7.5f);
            commander.Hear("ブラボー、北の橋を攻めろ");

            var result = commander.Hear("さっきの班を戻せ");

            Assert.That(result.IsAccepted, Is.True, result.Refusal.ToString());
            Assert.That(result.IntentId, Is.EqualTo(VoiceSlots.RetreatIntent));
            Assert.That(result.SquadId, Is.EqualTo(RtsVoiceSpec.BravoId));
            var command = result.Commands.Single();
            Assert.That(command.UnitIds, Is.EqualTo(bravo.Select(unit => unit.Id).ToArray()), "bravo, not alpha");
            Assert.That(command.Order.KindId, Is.EqualTo(BattleOrders.MoveId));
            Assert.That(command.Order.Target.Point, Is.EqualTo(field.Base(FactionSpec.BlueId).Center), "back to the blue headquarters at (1, 12), 3x3");
        }

        [Test]
        public void TheSquadPickedByTheMouseIsWhomTheLastSquadPointsAt()
        {
            var field = VoiceField.New();
            var commander = field.Commander();
            field.Spawn(commander, RtsVoiceSpec.BravoId, 2, 3.5f, 9.5f);
            var alpha = field.Spawn(commander, RtsVoiceSpec.AlphaId, 2, 3.5f, 7.5f);
            commander.Hear("ブラボー、止まれ");

            commander.NoteSquad(RtsVoiceSpec.AlphaId);
            var result = commander.Hear("さっきの班を戻せ");

            Assert.That(result.SquadId, Is.EqualTo(RtsVoiceSpec.AlphaId));
            Assert.That(result.Commands.Single().UnitIds, Is.EqualTo(alpha.Select(unit => unit.Id).ToArray()));
        }

        [Test]
        public void TheLastSquadIsRefusedWithAReasonBeforeAnySquadWasNamed()
        {
            var field = VoiceField.New();
            var commander = field.Commander();
            field.Spawn(commander, RtsVoiceSpec.BravoId, 2, 3.5f, 9.5f);

            var result = commander.Hear("さっきの班を戻せ");

            Assert.That(result.Refusal, Is.EqualTo(VoiceOrderRefusal.NoLastSquad));
            Assert.That(result.Commands, Is.Empty);
            var reply = commander.TakeReplies().Single();
            Assert.That(reply.Kind, Is.EqualTo(VoiceReplyKind.Refused));
            Assert.That(reply.TextKey, Is.EqualTo(_refused + "noLastSquad"));
            Assert.That(reply.SpeakerKey, Is.EqualTo(RtsVoiceSpec.DefaultCommanderKey));
        }

        [Test]
        public void AskingForAUnitTheBuildingCannotMakeIsRefusedWithTheReason()
        {
            var field = VoiceField.New();
            var commander = field.Commander();
            var stock = field.Game.FindFaction(FactionSpec.BlueId).StockOf(ResourceSpec.OreId);

            var result = commander.Hear("本部で兵士を作れ");

            Assert.That(result.IntentId, Is.EqualTo(VoiceSlots.ProduceIntent));
            Assert.That(result.Refusal, Is.EqualTo(VoiceOrderRefusal.CannotProduce), "the headquarters makes only workers");
            Assert.That(result.Produced, Is.Zero);
            Assert.That(field.Game.FindFaction(FactionSpec.BlueId).StockOf(ResourceSpec.OreId), Is.EqualTo(stock), "nothing was paid");
            var reply = commander.TakeReplies().Single();
            Assert.That(reply.Kind, Is.EqualTo(VoiceReplyKind.Refused));
            Assert.That(reply.Refusal, Is.EqualTo(VoiceOrderRefusal.CannotProduce));
            Assert.That(reply.TextKey, Is.EqualTo(_refused + "cannotProduce"));
            Assert.That(reply.SpeakerKey, Is.EqualTo("rts.building.headquarters"));
            Assert.That(reply.ArgKeys, Is.EqualTo(_soldierAtHeadquarters));
        }

        [Test]
        public void AskingABuildingTheFactionDoesNotHaveIsRefusedWithTheReason()
        {
            var field = VoiceField.New();
            var commander = field.Commander();

            var result = commander.Hear("兵舎で兵士を3体作れ");

            Assert.That(result.Refusal, Is.EqualTo(VoiceOrderRefusal.NoBuilding));
            Assert.That(commander.TakeReplies().Single().TextKey, Is.EqualTo(_refused + "noBuilding"));
        }

        [Test]
        public void TheHeadquartersQueuesTheNumberOfWorkersAsked()
        {
            var field = VoiceField.New();
            var commander = field.Commander();
            var home = field.Base(FactionSpec.BlueId);

            var result = commander.Hear("本部で作業員を二体作れ");

            Assert.That(result.IsAccepted, Is.True, result.Refusal.ToString());
            Assert.That(result.Produced, Is.EqualTo(2));
            Assert.That(result.BuildingId, Is.EqualTo(home.Id));
            Assert.That(field.Economy.QueueOf(home.Id), Is.EqualTo(_twoWorkers));
            Assert.That(commander.LastBuildingId, Is.EqualTo(home.Id));
            var reply = commander.TakeReplies().Single();
            Assert.That(reply.SpeakerKey, Is.EqualTo("rts.building.headquarters"));
            Assert.That(reply.ArgKeys, Is.EqualTo(_workerName));
        }

        [Test]
        public void TheNumberStopsAtWhatTheStockPays()
        {
            var field = VoiceField.New();
            var commander = field.Commander();

            var result = commander.Hear("本部で作業員を5体作れ");

            Assert.That(result.IsAccepted, Is.True);
            Assert.That(result.Produced, Is.EqualTo(RulesSpec.DefaultStartingOre / RtsEconomySpec.DefaultWorkerCost), "200 ore pays for 4 workers of 50");
        }

        [Test]
        public void AllForcesFallBackToTheHeadquarters()
        {
            var field = VoiceField.New();
            var commander = field.Commander();
            var bravo = field.Spawn(commander, RtsVoiceSpec.BravoId, 2, 3.5f, 9.5f);
            var loner = Battlefield.Spawn(field.Game, UnitSpec.SoldierId, FactionSpec.BlueId, 8.5f, 5.5f);

            var result = commander.Hear("全軍、退け");

            Assert.That(result.IsAccepted, Is.True, result.Refusal.ToString());
            Assert.That(result.SquadId, Is.Null);
            var command = result.Commands.Single();
            Assert.That(command.UnitIds, Is.EquivalentTo(bravo.Select(unit => unit.Id).Append(loner.Id)));
            Assert.That(command.Order.Target.Point, Is.EqualTo(field.Base(FactionSpec.BlueId).Center));
            Assert.That(commander.TakeReplies().Single().SpeakerKey, Is.EqualTo(RtsVoiceSpec.DefaultCommanderKey));
        }

        [Test]
        public void AnEmptySquadIsRefusedWithTheReason()
        {
            var field = VoiceField.New();
            var commander = field.Commander();

            var result = commander.Hear("チャーリー、止まれ");

            Assert.That(result.Refusal, Is.EqualTo(VoiceOrderRefusal.NoUnits));
            var reply = commander.TakeReplies().Single();
            Assert.That(reply.TextKey, Is.EqualTo(_refused + "noUnits"));
            Assert.That(reply.SpeakerKey, Is.EqualTo("rts.squad.charlie"));
        }

        [Test]
        public void AVisibleEnemyKindIsACandidateAndAnAttackOnItTargetsTheNearestOne()
        {
            var field = VoiceField.New();
            var commander = field.Commander();
            field.Spawn(commander, RtsVoiceSpec.BravoId, 2, 3.5f, 9.5f);
            var near = Battlefield.Spawn(field.Game, UnitSpec.SoldierId, FactionSpec.RedId, 7.5f, 9.5f);
            Battlefield.Spawn(field.Game, UnitSpec.SoldierId, FactionSpec.RedId, 8.5f, 9.5f);

            var result = commander.Hear("ブラボー、兵士を攻めろ");

            Assert.That(commander.Candidates.Get(VoiceSlots.Target).Select(c => c.Id), Does.Contain(VoiceSlots.UnitPrefix + UnitSpec.SoldierId));
            Assert.That(result.IsAccepted, Is.True, result.Refusal.ToString());
            var order = result.Commands.Single().Order;
            Assert.That(order.KindId, Is.EqualTo(BattleOrders.AttackId));
            Assert.That(order.Target.EntityId, Is.EqualTo(near.Id));
            Assert.That(commander.LastTarget.EntityId, Is.EqualTo(near.Id));

            var again = commander.Hear("ブラボー、あれを攻めろ");

            Assert.That(again.Commands.Single().Order.Target.EntityId, Is.EqualTo(near.Id), "that means the enemy attacked last");
        }

        [Test]
        public void AnEnemyKindOutOfSightIsNotACandidate()
        {
            var field = VoiceField.New();
            var commander = field.Commander();
            field.Spawn(commander, RtsVoiceSpec.BravoId, 2, 3.5f, 9.5f);
            Battlefield.Spawn(field.Game, UnitSpec.SoldierId, FactionSpec.RedId, 16.5f, 2.5f);

            var result = commander.Hear("ブラボー、兵士を攻めろ");

            Assert.That(commander.Candidates.Get(VoiceSlots.Target).Select(c => c.Id), Does.Not.Contain(VoiceSlots.UnitPrefix + UnitSpec.SoldierId));
            Assert.That(commander.Candidates.Get(VoiceSlots.Target).Select(c => c.Id), Does.Contain(VoiceSlots.LandmarkPrefix + "north_bridge"));
            Assert.That(result.Refusal, Is.EqualTo(VoiceOrderRefusal.NotUnderstood));
        }

        [Test]
        public void TheCandidatesHoldTheSquadNamesAndTheWordsForAllAndTheLast()
        {
            var field = VoiceField.New();
            var commander = field.Commander();

            commander.RefreshCandidates();

            Assert.That(commander.Candidates.Get(VoiceSlots.Squad).Select(c => c.Id), Is.EqualTo(_squadCandidates));
            Assert.That(commander.Candidates.Get(VoiceSlots.Count).Select(c => c.Id), Is.EqualTo(Enumerable.Range(1, 10).Select(i => i.ToString(CultureInfo.InvariantCulture))));
            Assert.That(commander.Candidates.Get(VoiceSlots.Unit).Select(c => c.Id), Is.EqualTo(_unitKinds));
        }

        [Test]
        public void AnUnclearSentenceIsAnsweredByTheCommander()
        {
            var field = VoiceField.New();
            var commander = field.Commander();

            var result = commander.Hear("今日の天気は");

            Assert.That(result.Refusal, Is.EqualTo(VoiceOrderRefusal.NotUnderstood));
            Assert.That(result.IntentId, Is.Null);
            var reply = commander.TakeReplies().Single();
            Assert.That(reply.TextKey, Is.EqualTo(_refused + "notUnderstood"));
            Assert.That(reply.SpeakerKey, Is.EqualTo(RtsVoiceSpec.DefaultCommanderKey));
        }

        [Test]
        public void TheSquadSaysItArrivedWhenTheMoveIsDone()
        {
            var field = VoiceField.New(Battlefield.Peaceful());
            var commander = field.Commander();
            var bravo = field.Spawn(commander, RtsVoiceSpec.BravoId, 2, 3.5f, 9.5f);
            commander.Hear("ブラボー、北の橋へ行け");
            commander.TakeReplies();

            for (var i = 0; i < 2000 && commander.Replies.Count == 0; i++)
            {
                field.Game.Step();
                commander.Update();
            }

            var reply = commander.TakeReplies().Single();
            Assert.That(reply.Kind, Is.EqualTo(VoiceReplyKind.Arrived));
            Assert.That(reply.TextKey, Is.EqualTo("rts.voice.reply.arrived"));
            Assert.That(reply.SquadId, Is.EqualTo(RtsVoiceSpec.BravoId));
            Assert.That(bravo.Select(unit => unit.CurrentOrder), Is.All.Null);
            Assert.That(bravo.Min(unit => Vector2.Distance(unit.Position, VoiceField.NorthBridge.Center)), Is.LessThan(2f));
        }

        [Test]
        public void AMoveTheMouseReplacesDoesNotSayArrived()
        {
            var field = VoiceField.New(Battlefield.Peaceful());
            var commander = field.Commander();
            var bravo = field.Spawn(commander, RtsVoiceSpec.BravoId, 2, 3.5f, 9.5f);
            commander.Hear("ブラボー、北の橋へ行け");
            commander.TakeReplies();
            field.Game.Step();
            commander.Update();

            Battlefield.Issue(field.Game, bravo, BattleOrders.Stop());
            for (var i = 0; i < 40; i++)
            {
                field.Game.Step();
                commander.Update();
            }

            Assert.That(commander.Replies, Is.Empty);
        }

        [Test]
        public void UnderAttackIsSaidOnceAndAgainOnlyAfterTheRepeatSeconds()
        {
            var field = VoiceField.New(Battlefield.Peaceful());
            var shipped = VoiceField.ShippedSpec(field.Content);
            var spec = new RtsVoiceSpec(shipped.Squads, shipped.Languages, replyGapSeconds: 1f, alertRepeatSeconds: 5f);
            var commander = field.Commander(spec: spec);
            var bravo = field.Spawn(commander, RtsVoiceSpec.BravoId, 2, 3.5f, 9.5f);
            var ticksPerSecond = field.Game.Content.Rules.TicksPerSecond;
            commander.Update();

            field.Game.Damage(bravo[0].Id, 1);
            commander.Update();
            field.Game.Damage(bravo[1].Id, 1);
            commander.Update();

            var first = commander.TakeReplies().Single();
            Assert.That(first.Kind, Is.EqualTo(VoiceReplyKind.UnderAttack));
            Assert.That(first.TextKey, Is.EqualTo("rts.voice.reply.underAttack"));
            Assert.That(first.SpeakerKey, Is.EqualTo("rts.squad.bravo"));

            Step(field, commander, 2 * ticksPerSecond);
            field.Game.Damage(bravo[0].Id, 1);
            commander.Update();
            Assert.That(commander.Replies, Is.Empty, "2 seconds is past the reply gap but not the 5 seconds between alerts");

            Step(field, commander, 4 * ticksPerSecond);
            field.Game.Damage(bravo[0].Id, 1);
            commander.Update();
            Assert.That(commander.TakeReplies().Single().Kind, Is.EqualTo(VoiceReplyKind.UnderAttack));
        }

        [Test]
        public void UnderAttackWaitsForTheReplyGapAfterAnAnswer()
        {
            var field = VoiceField.New(Battlefield.Peaceful());
            var commander = field.Commander();
            var bravo = field.Spawn(commander, RtsVoiceSpec.BravoId, 2, 3.5f, 9.5f);
            commander.Update();
            commander.Hear("ブラボー、止まれ");
            commander.TakeReplies();

            field.Game.Damage(bravo[0].Id, 1);
            commander.Update();

            Assert.That(commander.Replies, Is.Empty, "the accepted reply was just said");
        }

        [Test]
        public void EnglishBravoAttackTheBridgeIsAnAttackMove()
        {
            var field = VoiceField.Crossing();
            var commander = field.Commander("en");
            var soldier = field.Game.Units.Single(unit => unit.FactionId == FactionSpec.BlueId && unit.TypeId == UnitSpec.SoldierId);
            commander.Squads.Assign(RtsVoiceSpec.BravoId, new[] { soldier.Id });
            field.Game.Map.TryFindLandmark("bridge", out var bridge);

            var result = commander.Hear("Bravo, attack the bridge");

            Assert.That(result.IsAccepted, Is.True, result.Refusal.ToString());
            Assert.That(result.Commands.Single().Order.KindId, Is.EqualTo(BattleOrders.AttackMoveId));
            Assert.That(result.Commands.Single().Order.Target.Point, Is.EqualTo(bridge.Cell.Center));
        }

        [Test]
        public void EnglishTrainTwoWorkersAtTheHqQueuesTwo()
        {
            var field = VoiceField.Crossing();
            var commander = field.Commander("en");

            var result = commander.Hear("Train two workers at the HQ");

            Assert.That(result.IsAccepted, Is.True, result.Refusal.ToString());
            Assert.That(result.Produced, Is.EqualTo(2));
        }

        [Test]
        public void ALanguageWithoutAGrammarIsRefused()
        {
            var field = VoiceField.New();

            Assert.Throws<System.ArgumentException>(() => field.Commander("fr"));
        }

        [Test]
        public void AMatchFromTheLlmIsCarriedOutTheSameWay()
        {
            var field = VoiceField.New();
            var commander = field.Commander();
            var bravo = field.Spawn(commander, RtsVoiceSpec.BravoId, 2, 3.5f, 9.5f);
            var match = VoiceMatch.Accepted(
                VoiceMatchSource.Llm,
                "ぶらぼーをはしのところまで",
                VoiceSlots.MoveIntent,
                new[] { new VoiceSlotValue(VoiceSlots.Squad, RtsVoiceSpec.BravoId, 0.9f), new VoiceSlotValue(VoiceSlots.Target, VoiceSlots.LandmarkPrefix + "north_bridge", 0.9f) },
                0.9f);

            var result = commander.Execute(match);

            Assert.That(result.IsAccepted, Is.True);
            Assert.That(result.Commands.Single().UnitIds, Is.EqualTo(bravo.Select(unit => unit.Id).ToArray()));
            Assert.That(result.Commands.Single().Order.KindId, Is.EqualTo(BattleOrders.MoveId));
        }

        private static void Step(VoiceField field, VoiceCommander commander, int ticks)
        {
            for (var i = 0; i < ticks; i++)
            {
                field.Game.Step();
                commander.Update();
            }
        }
    }
}
