using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ContentSourceReaderTests
    {
        private const int _fallback = -1;

        private readonly List<(ContentSourceProblem Problem, string Detail)> _reports = new List<(ContentSourceProblem, string)>();

        [SetUp]
        public void SetUp()
        {
            _reports.Clear();
        }

        [Test]
        public void MissingSourceReportsItsNameAndReturnsTheFallback()
        {
            var parsed = false;

            var value = ContentSourceReader.ReadOr(
                new ContentSource(null, "Resources/Kit/tuning.json"),
                (text, name) =>
                {
                    parsed = true;
                    return 1;
                },
                _fallback,
                Report);

            Assert.That(value, Is.EqualTo(_fallback));
            Assert.That(parsed, Is.False);
            Assert.That(_reports.Count, Is.EqualTo(1));
            Assert.That(_reports[0].Problem, Is.EqualTo(ContentSourceProblem.Missing));
            Assert.That(_reports[0].Detail, Is.EqualTo("Resources/Kit/tuning.json"));
        }

        [Test]
        public void RejectedSourceReportsTheExceptionMessageAndReturnsTheFallback()
        {
            var value = ContentSourceReader.ReadOr<int>(
                new ContentSource("{ not json", "tuning.json"),
                (text, name) => throw new TuningJsonException(name, "speed", "tuning.json item 'speed' is not a number"),
                _fallback,
                Report);

            Assert.That(value, Is.EqualTo(_fallback));
            Assert.That(_reports.Count, Is.EqualTo(1));
            Assert.That(_reports[0].Problem, Is.EqualTo(ContentSourceProblem.Rejected));
            Assert.That(_reports[0].Detail, Is.EqualTo("tuning.json item 'speed' is not a number"));
        }

        [Test]
        public void ReadableSourceReturnsTheParsedValueWithoutReporting()
        {
            string seenText = null;
            string seenName = null;

            var value = ContentSourceReader.ReadOr(
                new ContentSource("{ \"speed\": 4 }", "tuning.json"),
                (text, name) =>
                {
                    seenText = text;
                    seenName = name;
                    return 4;
                },
                _fallback,
                Report);

            Assert.That(value, Is.EqualTo(4));
            Assert.That(seenText, Is.EqualTo("{ \"speed\": 4 }"));
            Assert.That(seenName, Is.EqualTo("tuning.json"));
            Assert.That(_reports, Is.Empty);
        }

        [Test]
        public void OtherExceptionsAreNotSwallowed()
        {
            Assert.Throws<InvalidOperationException>(() => ContentSourceReader.ReadOr<int>(
                new ContentSource("{}", "tuning.json"),
                (text, name) => throw new InvalidOperationException("bug"),
                _fallback,
                Report));
            Assert.That(_reports, Is.Empty);
        }

        [Test]
        public void NullParseOrReportIsRefused()
        {
            Assert.Throws<ArgumentNullException>(() => ContentSourceReader.ReadOr(new ContentSource("{}", "a"), null, _fallback, Report));
            Assert.Throws<ArgumentNullException>(() => ContentSourceReader.ReadOr(new ContentSource("{}", "a"), (text, name) => 1, _fallback, null));
        }

        private void Report(ContentSourceProblem problem, string detail)
        {
            _reports.Add((problem, detail));
        }
    }
}
