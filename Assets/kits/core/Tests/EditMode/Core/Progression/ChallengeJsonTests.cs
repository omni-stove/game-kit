using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ChallengeJsonTests
    {
        private const string _source = "challenges.json";

        private static readonly string[] _expectedItemNames = { "challenges", "dailyCount", "weeklyCount", "seed", "weekStart", "seasons" };

        private static readonly string[] _expectedChallengeItemNames =
        {
            "id", "nameKey", "descriptionKey", "cadence", "stat", "target", "rewardXp", "seasonId",
        };

        private static readonly string[] _expectedSeasonItemNames = { "id", "nameKey", "start", "end" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = ChallengeJson.Parse(
                "{\"dailyCount\": 2, \"weeklyCount\": 1, \"seed\": -42, \"weekStart\": \"Sunday\","
                + " \"challenges\": ["
                + "{\"id\": \"brawl\", \"nameKey\": \"c.brawl\", \"descriptionKey\": \"c.brawl.text\", \"cadence\": \"Daily\","
                + " \"stat\": \"melee-kills\", \"target\": 4, \"rewardXp\": 300},"
                + "{\"id\": \"grind\", \"cadence\": \"Weekly\", \"stat\": \"matches-played\", \"target\": 20},"
                + "{\"id\": \"s1-wins\", \"cadence\": \"Season\", \"stat\": \"matches-won\", \"target\": 50, \"rewardXp\": 5000, \"seasonId\": \"s1\"}],"
                + " \"seasons\": ["
                + "{\"id\": \"s2\", \"nameKey\": \"season.2\", \"start\": \"2027-03-01T17:00:00Z\", \"end\": \"2027-06-01\"},"
                + "{\"id\": \"s1\", \"start\": \"2026-12-01\", \"end\": \"2027-03-01T17:00:00Z\"}]}",
                _source);

            Assert.That(spec.DailyCount, Is.EqualTo(2));
            Assert.That(spec.WeeklyCount, Is.EqualTo(1));
            Assert.That(spec.Seed, Is.EqualTo(-42));
            Assert.That(spec.WeekStart, Is.EqualTo(DayOfWeek.Sunday));
            Assert.That(spec.Challenges.Count, Is.EqualTo(3));

            var brawl = spec.Challenges[0];
            Assert.That(brawl.Id, Is.EqualTo("brawl"));
            Assert.That(brawl.DisplayNameKey, Is.EqualTo("c.brawl"));
            Assert.That(brawl.DescriptionKey, Is.EqualTo("c.brawl.text"));
            Assert.That(brawl.Cadence, Is.EqualTo(ChallengeCadence.Daily));
            Assert.That(brawl.Stat, Is.EqualTo("melee-kills"), "a stat the game counts is kept by its id");
            Assert.That(brawl.Target, Is.EqualTo(4));
            Assert.That(brawl.RewardXp, Is.EqualTo(300));
            Assert.That(brawl.SeasonId, Is.EqualTo(string.Empty));

            var grind = spec.Find("grind");
            Assert.That(grind.Cadence, Is.EqualTo(ChallengeCadence.Weekly));
            Assert.That(grind.Stat, Is.EqualTo(PlayerStat.MatchesPlayed));
            Assert.That(grind.DisplayNameKey, Is.EqualTo(string.Empty));
            Assert.That(grind.RewardXp, Is.EqualTo(0));
            Assert.That(spec.Find("s1-wins").SeasonId, Is.EqualTo("s1"));
            Assert.That(spec.Find("missing"), Is.Null);

            Assert.That(spec.Seasons.Count, Is.EqualTo(2));
            Assert.That(spec.Seasons[0].Id, Is.EqualTo("s1"), "seasons sort by start");
            Assert.That(spec.Seasons[0].DisplayNameKey, Is.EqualTo(string.Empty));
            Assert.That(spec.Seasons[0].StartUtc, Is.EqualTo(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)));
            Assert.That(spec.Seasons[0].StartUtc.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(spec.Seasons[0].EndUtc, Is.EqualTo(new DateTime(2027, 3, 1, 17, 0, 0, DateTimeKind.Utc)));
            Assert.That(spec.FindSeason("s2").DisplayNameKey, Is.EqualTo("season.2"));
            Assert.That(spec.FindSeason("s2").StartUtc, Is.EqualTo(new DateTime(2027, 3, 1, 17, 0, 0, DateTimeKind.Utc)));
            Assert.That(spec.FindSeason("s2").EndUtc, Is.EqualTo(new DateTime(2027, 6, 1, 0, 0, 0, DateTimeKind.Utc)));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var spec = ChallengeJson.Parse("{}", _source);

            Assert.That(spec.Challenges, Is.SameAs(ChallengeSpec.DefaultChallenges));
            Assert.That(spec.Seasons, Is.SameAs(ChallengeSpec.DefaultSeasons));
            Assert.That(spec.DailyCount, Is.EqualTo(3));
            Assert.That(spec.WeeklyCount, Is.EqualTo(2));
            Assert.That(spec.Seed, Is.EqualTo(0));
            Assert.That(spec.WeekStart, Is.EqualTo(DayOfWeek.Monday));
            Assert.That(spec.Challenges.Count, Is.EqualTo(6));
            Assert.That(spec.Challenges[0].Id, Is.EqualTo("daily-kills"));
            Assert.That(spec.Challenges[0].DisplayNameKey, Is.EqualTo("challenge.daily-kills"));
            Assert.That(spec.Challenges[0].DescriptionKey, Is.EqualTo("challenge.daily-kills.description"));
            Assert.That(spec.Challenges[0].Stat, Is.EqualTo(PlayerStat.Kills));
            Assert.That(spec.Challenges[0].Target, Is.EqualTo(10));
            Assert.That(spec.Challenges[0].RewardXp, Is.EqualTo(500));
            Assert.That(spec.Challenges[5].Id, Is.EqualTo("weekly-wins"));
            Assert.That(spec.Challenges[5].Cadence, Is.EqualTo(ChallengeCadence.Weekly));
            Assert.That(spec.Challenges[5].Stat, Is.EqualTo(PlayerStat.MatchesWon));
            Assert.That(spec.Challenges[5].Target, Is.EqualTo(10));
            Assert.That(spec.Challenges[5].RewardXp, Is.EqualTo(4000));
            Assert.That(spec.ToString(), Is.EqualTo("challenges=6 daily=3 weekly=2 seed=0 weekStart=Monday seasons=0"));
        }

        [Test]
        public void AnEmptyListTurnsTheChallengesOff()
        {
            Assert.That(ChallengeJson.Parse("{\"challenges\": []}", _source).Challenges, Is.Empty);
            Assert.That(ChallengeJson.Parse("{\"seasons\": []}", _source).Seasons, Is.Empty);
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(ChallengeJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(ChallengeJson.ChallengeItemNames, Is.EqualTo(_expectedChallengeItemNames));
            Assert.That(ChallengeJson.SeasonItemNames, Is.EqualTo(_expectedSeasonItemNames));
            Assert.That(ChallengeJson.ResourcePath, Is.EqualTo("Tuning/challenges"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var target = Reject("{\"challenges\": [{\"id\": \"a\", \"cadence\": \"Daily\", \"stat\": \"kills\", \"target\": 0}]}");
            var reward = Reject("{\"challenges\": [{\"id\": \"a\", \"cadence\": \"Daily\", \"stat\": \"kills\", \"target\": 1, \"rewardXp\": -1}]}");
            var cadence = Reject("{\"challenges\": [{\"id\": \"a\", \"cadence\": \"Monthly\", \"stat\": \"kills\", \"target\": 1}]}");
            var noCadence = Reject("{\"challenges\": [{\"id\": \"a\", \"stat\": \"kills\", \"target\": 1}]}");
            var dailySeason = Reject("{\"challenges\": [{\"id\": \"a\", \"cadence\": \"Daily\", \"stat\": \"kills\", \"target\": 1, \"seasonId\": \"s\"}]}");
            var unknownSeason = Reject("{\"challenges\": [{\"id\": \"a\", \"cadence\": \"Season\", \"stat\": \"kills\", \"target\": 1, \"seasonId\": \"s\"}]}");
            var twice = Reject(
                "{\"challenges\": [{\"id\": \"a\", \"cadence\": \"Daily\", \"stat\": \"kills\", \"target\": 1},"
                + " {\"id\": \"a\", \"cadence\": \"Weekly\", \"stat\": \"kills\", \"target\": 1}]}");
            var blankStat = Reject("{\"challenges\": [{\"id\": \"a\", \"cadence\": \"Daily\", \"stat\": \" \", \"target\": 1}]}");
            var noStat = Reject("{\"challenges\": [{\"id\": \"a\", \"cadence\": \"Daily\", \"target\": 1}]}");
            var dailyCount = Reject("{\"dailyCount\": -1}");
            var weekStart = Reject("{\"weekStart\": \"Someday\"}");
            var badDate = Reject("{\"seasons\": [{\"id\": \"s\", \"start\": \"12/01/2026\", \"end\": \"2027-01-01\"}]}");
            var zoned = Reject("{\"seasons\": [{\"id\": \"s\", \"start\": \"2026-12-01T09:00:00+09:00\", \"end\": \"2027-01-01\"}]}");
            var backwards = Reject("{\"seasons\": [{\"id\": \"s\", \"start\": \"2027-01-01\", \"end\": \"2026-12-01\"}]}");
            var overlap = Reject(
                "{\"seasons\": [{\"id\": \"a\", \"start\": \"2026-12-01\", \"end\": \"2027-01-02\"},"
                + " {\"id\": \"b\", \"start\": \"2027-01-01\", \"end\": \"2027-02-01\"}]}");
            var unknown = Reject("{\"seasons\": [{\"id\": \"s\", \"start\": \"2026-12-01\", \"end\": \"2027-01-01\", \"icon\": \"x\"}]}");

            Assert.That(target.Item, Is.EqualTo("challenges[0].target"));
            Assert.That(target.Message, Does.StartWith("challenge JSON 'challenges.json' item 'challenges[0].target' is invalid: "));
            Assert.That(target.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(reward.Item, Is.EqualTo("challenges[0].rewardXp"));
            Assert.That(cadence.Item, Is.EqualTo("challenges[0].cadence"));
            Assert.That(noCadence.Item, Is.EqualTo("challenges[0].cadence"));
            Assert.That(dailySeason.Item, Is.EqualTo("challenges[0].seasonId"));
            Assert.That(unknownSeason.Item, Is.EqualTo("challenges"));
            Assert.That(unknownSeason.Message, Does.Contain("names the season 's'"));
            Assert.That(twice.Item, Is.EqualTo("challenges"));
            Assert.That(twice.Message, Does.Contain("'a' twice"));
            Assert.That(blankStat.Item, Is.EqualTo("challenges[0].stat"));
            Assert.That(noStat.Item, Is.EqualTo("challenges[0].stat"));
            Assert.That(dailyCount.Item, Is.EqualTo("dailyCount"));
            Assert.That(weekStart.Item, Is.EqualTo("weekStart"));
            Assert.That(badDate.Item, Is.EqualTo("seasons[0].start"));
            Assert.That(badDate.Message, Does.Contain("must be a UTC date"));
            Assert.That(zoned.Item, Is.EqualTo("seasons[0].start"));
            Assert.That(backwards.Item, Is.EqualTo("seasons[0].end"));
            Assert.That(overlap.Item, Is.EqualTo("seasons"));
            Assert.That(overlap.Message, Does.Contain("season 'b' starts before season 'a' ends"));
            Assert.That(unknown.Item, Is.EqualTo("seasons[0].icon"));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => ChallengeJson.Parse(json, _source));
        }
    }
}
