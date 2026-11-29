using System;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class ConsentRecordTests
    {
        private static readonly string[] _allIds = { "eula", "privacy", "telemetry" };
        private static readonly string[] _sortedIds = { "eula", "telemetry" };

        private static readonly ConsentDocument _eula = new ConsentDocument("eula", 2, "consent.eula.title", "consent.eula.body");
        private static readonly ConsentDocument _privacy = new ConsentDocument("privacy", 1, "consent.privacy.title", "consent.privacy.body");
        private static readonly ConsentDocument _telemetry = new ConsentDocument("telemetry", 1, "consent.telemetry.title", "consent.telemetry.body", false);
        private static readonly ConsentSpec _spec = new ConsentSpec(new[] { _eula, _privacy, _telemetry });

        [Test]
        public void ADocumentWithNoAnswerIsUnansweredAndPending()
        {
            var record = ConsentRecord.Empty;

            Assert.That(record.StatusOf(_eula), Is.EqualTo(ConsentStatus.Unanswered));
            Assert.That(record.IsGranted(_eula), Is.False);
            Assert.That(record.Pending(_spec).Select(d => d.Id), Is.EqualTo(_allIds));
            Assert.That(record.AllRequiredGranted(_spec), Is.False);
        }

        [TestCase(1, true, ConsentStatus.Outdated)]
        [TestCase(1, false, ConsentStatus.Outdated)]
        [TestCase(2, true, ConsentStatus.Granted)]
        [TestCase(2, false, ConsentStatus.Declined)]
        [TestCase(3, true, ConsentStatus.Granted)]
        [TestCase(3, false, ConsentStatus.Declined)]
        public void TheAnsweredVersionIsComparedWithTheDocumentVersion(int answered, bool granted, ConsentStatus expected)
        {
            var record = ConsentRecord.Empty.With(new ConsentAnswer("eula", answered, granted, 100));

            Assert.That(record.StatusOf(_eula), Is.EqualTo(expected));
        }

        [Test]
        public void AGrantForAnOlderVersionIsNotAGrantAndAsksAgain()
        {
            var record = ConsentRecord.Empty.With(new ConsentAnswer("eula", 1, true, 100));

            Assert.That(record.IsGranted(_eula), Is.False);
            Assert.That(record.NeedsAnswer(_eula), Is.True);
        }

        [Test]
        public void ADeclinedRequiredDocumentIsAskedAgainButADeclinedOptionalOneIsNot()
        {
            var record = ConsentRecord.Empty
                .With(new ConsentAnswer("eula", 2, false, 100))
                .With(new ConsentAnswer("privacy", 1, true, 100))
                .With(new ConsentAnswer("telemetry", 1, false, 100));

            Assert.That(record.NeedsAnswer(_eula), Is.True);
            Assert.That(record.NeedsAnswer(_privacy), Is.False);
            Assert.That(record.NeedsAnswer(_telemetry), Is.False);
            Assert.That(record.Pending(_spec).Single(), Is.SameAs(_eula));
            Assert.That(record.AllRequiredGranted(_spec), Is.False);
        }

        [Test]
        public void AllRequiredGrantedDoesNotWaitForOptionalDocuments()
        {
            var record = ConsentRecord.Empty
                .With(new ConsentAnswer("eula", 2, true, 100))
                .With(new ConsentAnswer("privacy", 1, true, 100));

            Assert.That(record.AllRequiredGranted(_spec), Is.True);
            Assert.That(record.Pending(_spec).Single(), Is.SameAs(_telemetry), "telemetry has not been asked yet");
        }

        [Test]
        public void ADeclinedOptionalDocumentIsAskedAgainWhenItsVersionGoesUp()
        {
            var record = ConsentRecord.Empty.With(new ConsentAnswer("telemetry", 1, false, 100));
            var raised = new ConsentDocument("telemetry", 2, "consent.telemetry.title", "consent.telemetry.body", false);

            Assert.That(record.NeedsAnswer(_telemetry), Is.False);
            Assert.That(record.StatusOf(raised), Is.EqualTo(ConsentStatus.Outdated));
            Assert.That(record.NeedsAnswer(raised), Is.True);
        }

        [Test]
        public void WithReplacesTheAnswerAndLeavesTheOldRecordAsItWas()
        {
            var granted = ConsentRecord.Empty.With(new ConsentAnswer("eula", 2, true, 100));
            var revoked = granted.With(new ConsentAnswer("eula", 2, false, 200));

            Assert.That(granted.StatusOf(_eula), Is.EqualTo(ConsentStatus.Granted));
            Assert.That(revoked.StatusOf(_eula), Is.EqualTo(ConsentStatus.Declined));
            Assert.That(revoked.Answers.Single().AnsweredAtUnixSeconds, Is.EqualTo(200L));
            Assert.That(ConsentRecord.Empty.Answers, Is.Empty);
        }

        [Test]
        public void WithoutForgetsTheAnswer()
        {
            var record = ConsentRecord.Empty.With(new ConsentAnswer("eula", 2, true, 100));

            Assert.That(record.Without("eula").StatusOf(_eula), Is.EqualTo(ConsentStatus.Unanswered));
            Assert.That(record.Without("privacy"), Is.SameAs(record));
        }

        [Test]
        public void ToJsonWritesTheAnswersInIdOrder()
        {
            var record = ConsentRecord.Empty
                .With(new ConsentAnswer("telemetry", 1, false, 1700000100))
                .With(new ConsentAnswer("eula", 2, true, 1700000000));

            Assert.That(
                record.ToJson(),
                Is.EqualTo(
                    "{\"format\":1,\"answers\":["
                    + "{\"id\":\"eula\",\"version\":2,\"granted\":true,\"answeredAt\":1700000000},"
                    + "{\"id\":\"telemetry\",\"version\":1,\"granted\":false,\"answeredAt\":1700000100}]}"));
            Assert.That(ConsentRecord.Empty.ToJson(), Is.EqualTo("{\"format\":1,\"answers\":[]}"));
        }

        [Test]
        public void FromJsonReadsBackWhatToJsonWrote()
        {
            var record = ConsentRecord.Empty
                .With(new ConsentAnswer("telemetry", 1, false, 1700000100))
                .With(new ConsentAnswer("eula", 2, true, 1700000000));

            var loaded = ConsentRecord.FromJson(record.ToJson());

            Assert.That(loaded.Answers.Select(a => a.DocumentId), Is.EqualTo(_sortedIds));
            Assert.That(loaded.Find("eula").Version, Is.EqualTo(2));
            Assert.That(loaded.Find("eula").Granted, Is.True);
            Assert.That(loaded.Find("eula").AnsweredAtUnixSeconds, Is.EqualTo(1700000000L));
            Assert.That(loaded.Find("telemetry").Granted, Is.False);
            Assert.That(loaded.StatusOf(_eula), Is.EqualTo(ConsentStatus.Granted));
            Assert.That(loaded.StatusOf(_telemetry), Is.EqualTo(ConsentStatus.Declined));
        }

        [Test]
        public void AnAnswerForADocumentNoLongerInTheSpecIsKept()
        {
            var loaded = ConsentRecord.FromJson("{\"format\":1,\"answers\":[{\"id\":\"old-terms\",\"version\":4,\"granted\":true,\"answeredAt\":5}]}");

            Assert.That(loaded.Find("old-terms").Version, Is.EqualTo(4));
            Assert.That(loaded.Pending(_spec).Select(d => d.Id), Is.EqualTo(_allIds));
        }

        [TestCase("[]", "top level")]
        [TestCase("{\"answers\":[]}", "'format' is missing")]
        [TestCase("{\"format\":2,\"answers\":[]}", "format 2 is not 1")]
        [TestCase("{\"format\":1}", "'answers' must be an array")]
        [TestCase("{\"format\":1,\"answers\":[1]}", "'answers[0]' must be an object")]
        [TestCase("{\"format\":1,\"answers\":[{\"version\":1,\"granted\":true,\"answeredAt\":0}]}", "'answers[0].id' must be a string")]
        [TestCase("{\"format\":1,\"answers\":[{\"id\":\" \",\"version\":1,\"granted\":true,\"answeredAt\":0}]}", "'answers[0]'")]
        [TestCase("{\"format\":1,\"answers\":[{\"id\":\"eula\",\"granted\":true,\"answeredAt\":0}]}", "'answers[0].version' is missing")]
        [TestCase("{\"format\":1,\"answers\":[{\"id\":\"eula\",\"version\":0,\"granted\":true,\"answeredAt\":0}]}", "'answers[0].version' is out of range")]
        [TestCase("{\"format\":1,\"answers\":[{\"id\":\"eula\",\"version\":4294967296,\"granted\":true,\"answeredAt\":0}]}", "'answers[0].version' is out of range")]
        [TestCase("{\"format\":1,\"answers\":[{\"id\":\"eula\",\"version\":1,\"granted\":1,\"answeredAt\":0}]}", "'answers[0].granted' must be true or false")]
        [TestCase("{\"format\":1,\"answers\":[{\"id\":\"eula\",\"version\":1,\"granted\":true}]}", "'answers[0].answeredAt' is missing")]
        [TestCase("{\"format\":1,\"answers\":[{\"id\":\"eula\",\"version\":1,\"granted\":true,\"answeredAt\":-1}]}", "'answers[0]'")]
        [TestCase(
            "{\"format\":1,\"answers\":[{\"id\":\"eula\",\"version\":1,\"granted\":true,\"answeredAt\":0},{\"id\":\"eula\",\"version\":2,\"granted\":true,\"answeredAt\":0}]}",
            "answered more than once")]
        [TestCase("{\"format\":1,\"answers\":[", "invalid save data")]
        public void ABrokenRecordIsAFormatException(string text, string problem)
        {
            var e = Assert.Throws<FormatException>(() => ConsentRecord.FromJson(text));

            Assert.That(e.Message, Does.Contain(problem));
        }

        [Test]
        public void AnAnswerNeedsAnIdAVersionAndANonNegativeTime()
        {
            Assert.Throws<ArgumentException>(() => new ConsentAnswer(" ", 1, true, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ConsentAnswer("eula", 0, true, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ConsentAnswer("eula", 1, true, -1));
        }

        [Test]
        public void ASpecRejectsTwoDocumentsWithTheSameId()
        {
            var e = Assert.Throws<ArgumentException>(() => new ConsentSpec(new[] { _eula, new ConsentDocument("eula", 9, "t", "b") }));

            Assert.That(e.Message, Does.Contain("eula"));
        }
    }
}
