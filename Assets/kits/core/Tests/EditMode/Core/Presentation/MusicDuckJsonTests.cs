using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class MusicDuckJsonTests
    {
        private static readonly string[] _expectedItemNames =
        {
            "duckedLevel", "duckSeconds", "restoreSeconds", "restoreDelaySeconds",
            "speechSecondsPerCharacter", "speechMinSeconds", "speechMaxSeconds",
        };

        [Test]
        public void ItIsReadFromTheTuningFolder()
        {
            Assert.That(MusicDuckJson.ResourcePath, Is.EqualTo("Tuning/music-duck"));
        }

        [Test]
        public void ReadsEveryItem()
        {
            var spec = MusicDuckJson.Parse(
                "{\"duckedLevel\": 0.2, \"duckSeconds\": 0.5, \"restoreSeconds\": 1.5, \"restoreDelaySeconds\": 0.25,"
                + " \"speechSecondsPerCharacter\": 0.1, \"speechMinSeconds\": 2, \"speechMaxSeconds\": 6}",
                "music-duck.json");

            Assert.That(spec.DuckedLevel, Is.EqualTo(0.2f));
            Assert.That(spec.DuckSeconds, Is.EqualTo(0.5f));
            Assert.That(spec.RestoreSeconds, Is.EqualTo(1.5f));
            Assert.That(spec.RestoreDelaySeconds, Is.EqualTo(0.25f));
            Assert.That(spec.SpeechSecondsPerCharacter, Is.EqualTo(0.1f));
            Assert.That(spec.SpeechMinSeconds, Is.EqualTo(2f));
            Assert.That(spec.SpeechMaxSeconds, Is.EqualTo(6f));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var empty = MusicDuckJson.Parse("{}", "music-duck.json");
            var partial = MusicDuckJson.Parse("{\"duckedLevel\": 0.6}", "music-duck.json");

            Assert.That(empty.DuckedLevel, Is.EqualTo(0.35f));
            Assert.That(empty.DuckSeconds, Is.EqualTo(0.25f));
            Assert.That(empty.RestoreSeconds, Is.EqualTo(0.8f));
            Assert.That(empty.RestoreDelaySeconds, Is.EqualTo(0.4f));
            Assert.That(empty.SpeechSecondsPerCharacter, Is.EqualTo(0.12f));
            Assert.That(empty.SpeechMinSeconds, Is.EqualTo(1f));
            Assert.That(empty.SpeechMaxSeconds, Is.EqualTo(8f));
            Assert.That(partial.DuckedLevel, Is.EqualTo(0.6f));
            Assert.That(partial.RestoreSeconds, Is.EqualTo(0.8f));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(MusicDuckJson.ItemNames, Is.EqualTo(_expectedItemNames));
        }

        [Test]
        public void AnOutOfRangeValueNamesItsItem()
        {
            var level = Assert.Throws<TuningJsonException>(() => MusicDuckJson.Parse("{\"duckedLevel\": 1.5}", "music-duck.json"));
            var seconds = Assert.Throws<TuningJsonException>(() => MusicDuckJson.Parse("{\"restoreSeconds\": -1}", "music-duck.json"));
            var range = Assert.Throws<TuningJsonException>(
                () => MusicDuckJson.Parse("{\"speechMinSeconds\": 5, \"speechMaxSeconds\": 3}", "music-duck.json"));

            Assert.That(level.SourceName, Is.EqualTo("music-duck.json"));
            Assert.That(level.Item, Is.EqualTo("duckedLevel"));
            Assert.That(level.Message, Does.StartWith("music duck JSON 'music-duck.json' item 'duckedLevel' is invalid: "));
            Assert.That(level.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(seconds.Item, Is.EqualTo("restoreSeconds"));
            Assert.That(range.Item, Is.EqualTo("speechMaxSeconds"));
        }

        [Test]
        public void AnUnknownItemAWrongTypeOrBrokenJsonIsRejected()
        {
            var unknown = Assert.Throws<TuningJsonException>(() => MusicDuckJson.Parse("{\"duckVolume\": 0.5}", "music-duck.json"));
            var wrongType = Assert.Throws<TuningJsonException>(() => MusicDuckJson.Parse("{\"duckSeconds\": \"fast\"}", "music-duck.json"));
            var broken = Assert.Throws<TuningJsonException>(() => MusicDuckJson.Parse("{\"duckSeconds\": ", "music-duck.json"));

            Assert.That(unknown.Item, Is.EqualTo("duckVolume"));
            Assert.That(unknown.Message, Does.Contain("restoreDelaySeconds"), "lists the known items");
            Assert.That(wrongType.Item, Is.EqualTo("duckSeconds"));
            Assert.That(broken.Item, Is.Null);
            Assert.Throws<ArgumentNullException>(() => MusicDuckJson.Parse(null, "music-duck.json"));
        }

        [Test]
        public void TheSpeechSecondsFollowTheTextLengthWithinTheLimits()
        {
            var spec = new MusicDuckSpec(speechSecondsPerCharacter: 0.5f, speechMinSeconds: 1f, speechMaxSeconds: 4f);

            Assert.That(spec.SpeechSeconds(string.Empty), Is.EqualTo(1f), "even an empty line ducks for the minimum");
            Assert.That(spec.SpeechSeconds("ab"), Is.EqualTo(1f));
            Assert.That(spec.SpeechSeconds("こんにちは"), Is.EqualTo(2.5f));
            Assert.That(spec.SpeechSeconds("a b\tc\n"), Is.EqualTo(1.5f), "spaces are not read aloud");
            Assert.That(spec.SpeechSeconds(new string('x', 100)), Is.EqualTo(4f));
            Assert.Throws<ArgumentNullException>(() => spec.SpeechSeconds(null));
        }

        [Test]
        public void TheDefaultSpecMatchesTheDefaults()
        {
            Assert.That(MusicDuckSpec.Default.DuckedLevel, Is.EqualTo(MusicDuckSpec.DefaultDuckedLevel));
            Assert.That(MusicDuckSpec.Default.RestoreDelaySeconds, Is.EqualTo(MusicDuckSpec.DefaultRestoreDelaySeconds));
        }
    }
}
