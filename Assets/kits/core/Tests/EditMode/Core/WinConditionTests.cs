using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class WinConditionTests
    {
        [Test]
        public void OutcomesCarryTheWinner()
        {
            Assert.That(ModeOutcome.Undecided.IsDecided, Is.False);
            Assert.That(ModeOutcome.Draw.IsDecided, Is.True);
            Assert.That(ModeOutcome.Draw.Winner, Is.Null);
            Assert.That(ModeOutcome.Win(new Side(2)).Winner, Is.EqualTo((Side?)new Side(2)));
            Assert.That(ModeOutcome.Decided(null).IsDecided, Is.True);
        }

        [Test]
        public void ScoreLimitOnlyCarriesTheLimit()
        {
            var condition = new ScoreLimitWin(25d);
            var session = Session(new EachAlone(), new NoRespawn());

            Assert.That(condition.ScoreLimit, Is.EqualTo(25d));
            Assert.That(condition.CheckStanding(session).IsDecided, Is.False);
            Assert.That(condition.CheckTimeUp(session).IsDecided, Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => new ScoreLimitWin(0d));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ScoreLimitWin(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ScoreLimitWin(double.PositiveInfinity));
        }

        [Test]
        public void TimeLimitPicksTheLeadingSideOrDraws()
        {
            var condition = new TimeLimitWin();
            var session = Session(new EachAlone(), null);
            session.Join(10);
            session.Join(11);
            session.Join(12);
            session.Start();

            Assert.That(condition.ScoreLimit, Is.Null);
            Assert.That(condition.CheckStanding(session).IsDecided, Is.False);
            Assert.That(condition.CheckTimeUp(session).IsDecided, Is.True);
            Assert.That(condition.CheckTimeUp(session).Winner, Is.Null);

            session.AddScore(new Side(1), 2d);
            session.AddScore(new Side(2), 2d);
            Assert.That(condition.CheckTimeUp(session).IsDecided, Is.True);
            Assert.That(condition.CheckTimeUp(session).Winner, Is.Null);

            session.AddScore(new Side(2), 0.5d);
            Assert.That(condition.CheckTimeUp(session).Winner, Is.EqualTo((Side?)new Side(2)));
        }

        [Test]
        public void TimeLimitRefusesAMissingSession()
        {
            Assert.Throws<ArgumentNullException>(() => new TimeLimitWin().CheckTimeUp(null));
        }

        [Test]
        public void LastSideStandingWaitsUntilOneSideIsLeft()
        {
            var condition = new LastSideStandingWin();
            var session = Session(new EachAlone(), new NoRespawn());
            session.Join(10);
            session.Join(11);
            session.Join(12);
            session.Start();

            Assert.That(condition.ScoreLimit, Is.Null);
            Assert.That(condition.CheckStanding(session).IsDecided, Is.False);

            session.ReportKill(10, 11);
            Assert.That(condition.CheckStanding(session).IsDecided, Is.False);

            session.ReportKill(10, 12);
            var outcome = condition.CheckStanding(session);
            Assert.That(outcome.IsDecided, Is.True);
            Assert.That(outcome.Winner, Is.EqualTo((Side?)new Side(0)));
            Assert.That(condition.CheckTimeUp(session).IsDecided, Is.False);
        }

        [Test]
        public void LastSideStandingDrawsWhenEveryoneIsOut()
        {
            var condition = new LastSideStandingWin();
            var session = Session(new EachAlone(), new NoRespawn());
            session.Join(10);
            session.Join(11);
            session.Start();

            session.ReportDeath(10);
            session.ReportDeath(11);

            var outcome = condition.CheckStanding(session);
            Assert.That(outcome.IsDecided, Is.True);
            Assert.That(outcome.Winner, Is.Null);
        }

        [Test]
        public void LastSideStandingIgnoresPlayersWhoLeftWithoutFixedSides()
        {
            var condition = new LastSideStandingWin();
            var session = Session(new EachAlone(), new NoRespawn());
            session.Join(10);
            session.Join(11);
            session.Start();

            session.RemovePlayer(11);
            session.ReportDeath(10);

            Assert.That(condition.CheckStanding(session).IsDecided, Is.True);
            Assert.That(condition.CheckStanding(session).Winner, Is.Null);
        }

        [Test]
        public void LastSideStandingGivesAnEmptyFixedSideTheWin()
        {
            var condition = new LastSideStandingWin();
            var session = Session(new TwoSides(), new NoRespawn());
            session.Join(10);
            session.Join(11);
            session.Start();

            session.RemovePlayer(11);
            Assert.That(condition.CheckStanding(session).IsDecided, Is.False);

            session.ReportDeath(10);
            Assert.That(condition.CheckStanding(session).Winner, Is.EqualTo((Side?)Side.Bravo));
        }

        [Test]
        public void LastSideStandingNeedsPlayersWhoDoNotReturn()
        {
            var condition = new LastSideStandingWin();
            var session = Session(new TwoSides(), new IndividualRespawn(5f));
            session.Join(10);
            session.Join(11);
            session.Start();

            session.ReportKill(10, 11);

            Assert.That(session.IsDown(11), Is.True);
            Assert.That(condition.CheckStanding(session).IsDecided, Is.False);
        }

        [Test]
        public void LastSideStandingRefusesAMissingSession()
        {
            Assert.Throws<ArgumentNullException>(() => new LastSideStandingWin().CheckStanding(null));
        }

        [Test]
        public void LeaderStandingWinsForTheOnlySideWhoseLeaderIsUp()
        {
            var leaders = new Leaders(Side.Alpha, Side.Bravo);
            var condition = new LeaderStandingWin(leaders);
            var session = Session(new TwoSides(), null);

            Assert.That(condition.ScoreLimit, Is.Null);
            Assert.That(condition.CheckStanding(session).IsDecided, Is.False);
            Assert.That(condition.CheckTimeUp(session).IsDecided, Is.False);

            leaders.Fallen.Add(Side.Alpha);
            var outcome = condition.CheckTimeUp(session);
            Assert.That(outcome.IsDecided, Is.True);
            Assert.That(outcome.Winner, Is.EqualTo((Side?)Side.Bravo));

            leaders.Fallen.Add(Side.Bravo);
            Assert.That(condition.CheckTimeUp(session).IsDecided, Is.False);
        }

        [Test]
        public void LeaderStandingNeedsLeadersOnMoreThanOneSide()
        {
            var session = Session(new TwoSides(), null);

            Assert.That(new LeaderStandingWin(new Leaders(Side.Alpha)).CheckTimeUp(session).IsDecided, Is.False);
            Assert.That(new LeaderStandingWin(new Leaders()).CheckTimeUp(session).IsDecided, Is.False);
        }

        [Test]
        public void LeaderStandingRefusesMissingParts()
        {
            Assert.Throws<ArgumentNullException>(() => new LeaderStandingWin(null));
            Assert.Throws<ArgumentNullException>(() => new LeaderStandingWin(new Leaders()).CheckTimeUp(null));
        }

        private static ModeSession Session(ITeamLayout layout, IRespawnPolicy respawn)
        {
            return new ModeSession(layout, 60f, Array.Empty<IScoreRule>(), respawn, Array.Empty<IWinCondition>());
        }

        // シューターの FreeForAll・TwoTeams は Shooter.Core にあり GameKit.Core のテストから参照できないので、同じ並びの陣営をここに置く
        private sealed class EachAlone : ITeamLayout
        {
            public IReadOnlyList<Side> FixedSides => Array.Empty<Side>();

            public int? Capacity => 1;

            public bool Contains(Side side) => true;

            public Side? Assign(int joinIndex, Func<Side, int> memberCount)
            {
                for (var id = joinIndex; id >= 0; id++)
                {
                    var side = new Side(id);
                    if (memberCount(side) == 0)
                    {
                        return side;
                    }
                }

                return null;
            }
        }

        private sealed class TwoSides : ITeamLayout
        {
            private static readonly Side[] _sides = { Side.Alpha, Side.Bravo };

            public IReadOnlyList<Side> FixedSides => _sides;

            public int? Capacity => null;

            public bool Contains(Side side) => side.IsTeam;

            public Side? Assign(int joinIndex, Func<Side, int> memberCount) => _sides[joinIndex % _sides.Length];
        }

        private sealed class Leaders : ISideLeaders
        {
            private readonly Side[] _sides;

            public Leaders(params Side[] sides)
            {
                _sides = sides;
            }

            public HashSet<Side> Fallen { get; } = new HashSet<Side>();

            public IReadOnlyList<Side> LeaderSides => _sides;

            public bool HasLeaderFallen(Side side) => Fallen.Contains(side);
        }
    }
}
