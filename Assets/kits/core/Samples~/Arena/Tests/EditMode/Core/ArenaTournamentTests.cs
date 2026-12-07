using System;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Samples.Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ArenaTournamentTests
    {
        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly string[] _bastionAndSwift = { RobotCatalog.BastionId, RobotCatalog.SwiftId };

        private static readonly string[] _swift = { RobotCatalog.SwiftId };

        private static readonly string[] _bastion = { RobotCatalog.BastionId };

        private static readonly string[] _unknown = { "robot.none" };

        [Test]
        public void TheDefaultTournamentFitsTheDefaultContentAndRewardsAPartTheStarterLacks()
        {
            Assert.DoesNotThrow(() => ArenaTournament.Check(ArenaTournament.Default, Content.Default));
            Assert.That(ArenaTournament.Default.Rounds, Has.Count.EqualTo(3));
            Assert.That(ArenaTournament.Default.Rounds[0].OpponentIds, Is.EqualTo(_bastion));
            Assert.That(ArenaTournament.Default.Rounds[0].StageId, Is.EqualTo(StageSpec.OpenId));
            Assert.That(ArenaTournament.Default.Rounds[0].RewardItemId, Is.EqualTo(Armory.GlideLegsId));
            Assert.That(Holdings.Starter.Owns(ArenaTournament.Default.Rounds[0].RewardItemId), Is.False);
            Assert.That(ArenaTournament.Default.Rounds[1].OpponentIds, Is.EqualTo(_swift));
            Assert.That(ArenaTournament.Default.Rounds[1].HasReward, Is.False);

            var twoOnTwo = ArenaTournament.Default.Rounds[2];
            Assert.That(twoOnTwo.OpponentIds, Is.EqualTo(_bastionAndSwift));
            Assert.That(twoOnTwo.AllyIds, Is.EqualTo(_swift));
            Assert.That(twoOnTwo.StageId, Is.EqualTo(StageSpec.CrossfireId));
            Assert.That(ArenaTournament.PlayerTeamSize(twoOnTwo), Is.EqualTo(2));
        }

        [Test]
        public void ARoundPutsThePlayerFirstThenTheAlliesThenTheOpponents()
        {
            var build = Content.Default.BuildOf(RobotCatalog.SwiftId);
            var round = new TournamentRound(_bastionAndSwift, _swift, StageSpec.CrossfireId);

            var entrants = ArenaTournament.EntrantsOf(round, RobotCatalog.BastionId, build);

            Assert.That(entrants, Has.Count.EqualTo(4));
            Assert.That(entrants[0].RobotId, Is.EqualTo(RobotCatalog.BastionId));
            Assert.That(entrants[0].Team, Is.EqualTo(Team.Alpha));
            Assert.That(entrants[0].Build, Is.SameAs(build), "the player brings the owned parts");
            Assert.That(entrants[1].RobotId, Is.EqualTo(RobotCatalog.SwiftId));
            Assert.That(entrants[1].Team, Is.EqualTo(Team.Alpha));
            Assert.That(entrants[1].Build, Is.Null, "an ally uses its robots.json parts");
            Assert.That(entrants[2].Team, Is.EqualTo(Team.Bravo));
            Assert.That(entrants[3].Team, Is.EqualTo(Team.Bravo));
            Assert.That(entrants[3].RobotId, Is.EqualTo(RobotCatalog.SwiftId));
        }

        [Test]
        public void TheLookupAsksTheContentForRobotsStagesAndParts()
        {
            var lookup = ArenaTournament.LookupOf(Content.Default);

            Assert.That(lookup.HasOpponent(RobotCatalog.SwiftId), Is.True);
            Assert.That(lookup.HasAlly(RobotCatalog.BastionId), Is.True);
            Assert.That(lookup.HasOpponent("robot.none"), Is.False);
            Assert.That(lookup.HasStage(StageSpec.PillarsId), Is.True);
            Assert.That(lookup.HasStage("stage.none"), Is.False);
            Assert.That(lookup.HasItem(Armory.GlideLegsId), Is.True);
            Assert.That(lookup.HasItem("legs.none"), Is.False);
        }

        [Test]
        public void ARoundThatNeedsMoreSpawnsThanItsStageHasIsRefused()
        {
            var crowded = new Tournament(new[] { new TournamentRound(_bastionAndSwift, null, StageSpec.OpenId) });
            var badAlly = new Tournament(new[] { new TournamentRound(_bastion, _unknown, StageSpec.CrossfireId) });

            Assert.That(
                Assert.Throws<ArgumentException>(() => ArenaTournament.Check(crowded, Content.Default)).Message,
                Does.Contain(StageSpec.OpenId).And.Contain("Bravo"));
            Assert.That(Assert.Throws<ArgumentException>(() => ArenaTournament.Check(badAlly, Content.Default)).Message, Does.Contain("robot.none"));
        }

        [Test]
        public void RoundsThatDoNotFitTheContentAreRefused()
        {
            var badRobot = new Tournament(new[] { new TournamentRound(_unknown, null, StageSpec.OpenId) });
            var badStage = new Tournament(new[] { new TournamentRound(_bastion, null, "stage.none") });
            var badReward = new Tournament(new[] { new TournamentRound(_bastion, null, StageSpec.OpenId, "legs.none") });

            Assert.That(Assert.Throws<ArgumentException>(() => ArenaTournament.Check(badRobot, Content.Default)).Message, Does.Contain("robot.none"));
            Assert.That(Assert.Throws<ArgumentException>(() => ArenaTournament.Check(badStage, Content.Default)).Message, Does.Contain("stage.none"));
            Assert.That(Assert.Throws<ArgumentException>(() => ArenaTournament.Check(badReward, Content.Default)).Message, Does.Contain("legs.none"));
        }

        [TestCase(true, "robotId")]
        [TestCase(false, "opponents[0]")]
        public void TheProblemNamesTheItemAsTheRoundWasWritten(bool singleOpponent, string item)
        {
            var round = new TournamentRound(_unknown, null, StageSpec.OpenId);

            var problem = ArenaTournament.ProblemOf(round, Content.Default, singleOpponent, out var found);

            Assert.That(problem, Does.Contain("robot.none"));
            Assert.That(found, Is.EqualTo(item));
        }

        [Test]
        public void ARoundThatFitsHasNoProblem()
        {
            var problem = ArenaTournament.ProblemOf(ArenaTournament.Default.Rounds[2], Content.Default, false, out var item);

            Assert.That(problem, Is.Null);
            Assert.That(item, Is.Null);
        }

        [Test]
        public void MissingArgumentsAreRefused()
        {
            var round = ArenaTournament.Default.Rounds[0];

            Assert.Throws<ArgumentNullException>(() => ArenaTournament.LookupOf(null));
            Assert.Throws<ArgumentNullException>(() => ArenaTournament.Check(null, Content.Default));
            Assert.Throws<ArgumentNullException>(() => ArenaTournament.Check(ArenaTournament.Default, null));
            Assert.Throws<ArgumentNullException>(() => ArenaTournament.ProblemOf(null, Content.Default, false, out _));
            Assert.Throws<ArgumentNullException>(() => ArenaTournament.ProblemOf(round, null, false, out _));
            Assert.Throws<ArgumentNullException>(() => ArenaTournament.PlayerTeamSize(null));
            Assert.Throws<ArgumentNullException>(() => ArenaTournament.EntrantsOf(null, RobotCatalog.BastionId, null));
        }
    }
}
