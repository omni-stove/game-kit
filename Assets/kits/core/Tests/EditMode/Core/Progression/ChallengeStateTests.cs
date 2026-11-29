using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ChallengeStateTests
    {
        private const string _savedJson =
            "{\"version\":1,\"challenges\":["
            + "{\"id\":\"daily-kills\",\"period\":\"daily:2026-11-29\",\"baseline\":40,\"completed\":true},"
            + "{\"id\":\"weekly-wins\",\"period\":\"weekly:2026-11-23\",\"baseline\":4,\"completed\":false}]}";

        private static readonly ChallengeState _saved = new ChallengeState(new[]
        {
            new ChallengeEntry("daily-kills", "daily:2026-11-29", 40, true),
            new ChallengeEntry("weekly-wins", "weekly:2026-11-23", 4, false),
        });

        [Test]
        public void TheStateWritesItsEntriesInOrder()
        {
            Assert.That(_saved.ToJson(), Is.EqualTo(_savedJson));
            Assert.That(ChallengeState.Empty.ToJson(), Is.EqualTo("{\"version\":1,\"challenges\":[]}"));
        }

        [Test]
        public void TheStateReadsBackWhatItWrote()
        {
            var read = ChallengeState.FromJson(_savedJson);

            Assert.That(read, Is.EqualTo(_saved));
            Assert.That(read.GetHashCode(), Is.EqualTo(_saved.GetHashCode()));
            Assert.That(read.Find("daily-kills", "daily:2026-11-29").Completed, Is.True);
            Assert.That(read.Find("daily-kills", "daily:2026-11-30"), Is.Null);
            Assert.That(read.Find(null, null), Is.Null);
            Assert.That(ChallengeState.FromJson(ChallengeState.Empty.ToJson()), Is.EqualTo(ChallengeState.Empty));
        }

        [Test]
        public void AnEntryMarksItselfCompleted()
        {
            var entry = new ChallengeEntry(" a ", " daily:2026-11-29 ", 2, false);

            var completed = entry.WithCompleted();

            Assert.That(entry.Id, Is.EqualTo("a"));
            Assert.That(entry.Period, Is.EqualTo("daily:2026-11-29"));
            Assert.That(completed, Is.EqualTo(new ChallengeEntry("a", "daily:2026-11-29", 2, true)));
            Assert.That(completed.WithCompleted(), Is.SameAs(completed));
            Assert.That(completed.ToString(), Is.EqualTo("a@daily:2026-11-29 baseline=2 completed"));
        }

        [Test]
        public void TheStateRejectsTheSameChallengeTwiceInAPeriod()
        {
            var twice = new[]
            {
                new ChallengeEntry("a", "daily:2026-11-29", 0, false),
                new ChallengeEntry("a", "daily:2026-11-29", 1, false),
            };

            Assert.That(Assert.Throws<ArgumentException>(() => new ChallengeState(twice)).ParamName, Is.EqualTo("entries"));
            Assert.DoesNotThrow(() => new ChallengeState(new[]
            {
                new ChallengeEntry("a", "daily:2026-11-29", 0, false),
                new ChallengeEntry("a", "daily:2026-11-30", 0, false),
            }));
            Assert.Throws<ArgumentException>(() => new ChallengeEntry(" ", "daily:2026-11-29", 0, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ChallengeEntry("a", "daily:2026-11-29", -1, false));
        }

        [TestCase("[]", "the root must be an object")]
        [TestCase("{\"version\":2,\"challenges\":[]}", "unsupported challenge data version 2 (expected 1 to 1)")]
        [TestCase("{\"challenges\":[]}", "missing 'version'")]
        [TestCase("{\"version\":1}", "missing 'challenges'")]
        [TestCase("{\"version\":1,\"challenges\":{}}", "'challenges' must be an array")]
        [TestCase("{\"version\":1,\"challenges\":[],\"extra\":1}", "unknown key 'extra'")]
        [TestCase("{\"version\":1,\"challenges\":[1]}", "'challenges[0]' must be an object")]
        [TestCase("{\"version\":1,\"challenges\":[{\"id\":\"a\",\"period\":\"p\",\"baseline\":0}]}", "missing 'challenges[0].completed'")]
        [TestCase("{\"version\":1,\"challenges\":[{\"id\":\"a\",\"period\":\"p\",\"baseline\":0,\"completed\":1}]}", "'challenges[0].completed' must be true or false")]
        [TestCase("{\"version\":1,\"challenges\":[{\"id\":1,\"period\":\"p\",\"baseline\":0,\"completed\":false}]}", "'challenges[0].id' must be a string")]
        [TestCase("{\"version\":1,\"challenges\":[{\"id\":\"a\",\"period\":\"p\",\"baseline\":-1,\"completed\":false}]}", "'challenges[0]': baseline must not be negative")]
        [TestCase("{\"version\":1,\"challenges\":[{\"id\":\"a\",\"period\":\"p\",\"baseline\":0,\"completed\":false,\"x\":1}]}", "unknown key 'challenges[0].x'")]
        public void BrokenDataIsAFormatException(string json, string problem)
        {
            var e = Assert.Throws<FormatException>(() => ChallengeState.FromJson(json));

            Assert.That(e.Message, Does.Contain(problem));
        }
    }
}
