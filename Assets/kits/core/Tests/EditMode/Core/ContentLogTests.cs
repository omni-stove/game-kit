using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ContentLogTests
    {
        private const string _tag = "[Kit]";

        private static readonly string[] _expectedProblems =
        {
            "[Kit] no 'stage.json' was found; using the built-in defaults",
            "[Kit] kit JSON 'enemies.json' item 'hp' must be positive; using the built-in defaults",
        };

        [Test]
        public void SourceMissingNamesTheFile()
        {
            Assert.That(
                ContentLog.SourceMissing(_tag, "Resources/Kit/tuning.json"),
                Is.EqualTo("[Kit] no 'Resources/Kit/tuning.json' was found; using the built-in defaults"));
        }

        [Test]
        public void SourceRejectedCarriesTheMessage()
        {
            Assert.That(
                ContentLog.SourceRejected(_tag, "kit JSON 'tuning.json' item 'speed' must be a number"),
                Is.EqualTo("[Kit] kit JSON 'tuning.json' item 'speed' must be a number; using the built-in defaults"));
        }

        [Test]
        public void UnknownIdSaysTheCurrentOneStays()
        {
            Assert.That(
                ContentLog.UnknownId(_tag, "clip", "jump"),
                Is.EqualTo("[Kit] no clip 'jump' was found; keeping the current one"));
            Assert.Throws<ArgumentNullException>(() => ContentLog.UnknownId(null, "clip", "jump"));
            Assert.Throws<ArgumentNullException>(() => ContentLog.UnknownId(_tag, null, "jump"));
        }

        [Test]
        public void ContentRejectedSaysEveryFileFallsBack()
        {
            Assert.That(
                ContentLog.ContentRejected(_tag, "unknown pattern 'ring'"),
                Is.EqualTo("[Kit] the JSON files do not fit together (unknown pattern 'ring'); using the built-in defaults for all of them"));
        }

        [Test]
        public void ATagIsRequired()
        {
            Assert.Throws<ArgumentNullException>(() => ContentLog.SourceMissing(null, "a"));
            Assert.Throws<ArgumentNullException>(() => ContentLog.SourceRejected(null, "a"));
            Assert.Throws<ArgumentNullException>(() => ContentLog.ContentRejected(null, "a"));
        }

        [Test]
        public void DescribeTurnsAProblemIntoItsLine()
        {
            Assert.That(
                ContentSourceReader.Describe(_tag, ContentSourceProblem.Missing, "enemies.json"),
                Is.EqualTo("[Kit] no 'enemies.json' was found; using the built-in defaults"));
            Assert.That(
                ContentSourceReader.Describe(_tag, ContentSourceProblem.Rejected, "bad"),
                Is.EqualTo("[Kit] bad; using the built-in defaults"));
            Assert.Throws<ArgumentOutOfRangeException>(() => ContentSourceReader.Describe(_tag, (ContentSourceProblem)99, "x"));
        }

        [Test]
        public void ReadOrWithATagAddsOneLinePerUnreadableFile()
        {
            var problems = new List<string>();

            var missing = ContentSourceReader.ReadOr(new ContentSource(null, "stage.json"), (text, name) => 1, -1, _tag, problems);
            var rejected = ContentSourceReader.ReadOr<int>(
                new ContentSource("{}", "enemies.json"),
                (text, name) => throw new TuningJsonException(name, "hp", "kit JSON 'enemies.json' item 'hp' must be positive"),
                -2,
                _tag,
                problems);
            var read = ContentSourceReader.ReadOr(new ContentSource("{}", "tuning.json"), (text, name) => 3, -3, _tag, problems);

            Assert.That(missing, Is.EqualTo(-1));
            Assert.That(rejected, Is.EqualTo(-2));
            Assert.That(read, Is.EqualTo(3));
            Assert.That(problems, Is.EqualTo(_expectedProblems));
        }

        [Test]
        public void ReadOrWithATagRefusesMissingArguments()
        {
            var problems = new List<string>();
            var source = new ContentSource("{}", "a");

            Assert.Throws<ArgumentNullException>(() => ContentSourceReader.ReadOr(source, (text, name) => 1, 0, null, problems));
            Assert.Throws<ArgumentNullException>(() => ContentSourceReader.ReadOr(source, (text, name) => 1, 0, _tag, null));
            Assert.Throws<ArgumentNullException>(() => ContentSourceReader.ReadOr<int>(source, null, 0, _tag, problems));
        }
    }
}
