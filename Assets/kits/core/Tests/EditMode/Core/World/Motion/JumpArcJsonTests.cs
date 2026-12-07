using System;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class JumpArcJsonTests
    {
        private const string _source = "jump.json";

        private static readonly string[] _arcItems = { "jumpHeight", "jumpApexSeconds" };

        private static readonly string[] _gameItems = { "runSpeed", JumpArcJson.JumpHeightItem, JumpArcJson.JumpApexSecondsItem };

        [Test]
        public void ReadsEveryItem()
        {
            var arc = JumpArcJson.Parse("{ \"jumpHeight\": 2, \"jumpApexSeconds\": 0.5 }", _source);

            Assert.That(arc.JumpHeight, Is.EqualTo(2f));
            Assert.That(arc.JumpApexSeconds, Is.EqualTo(0.5f));
            Assert.That(arc.Gravity, Is.EqualTo(16f));
            Assert.That(arc.JumpSpeed, Is.EqualTo(8f));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var arc = JumpArcJson.Parse("{}", _source);

            Assert.That(arc.JumpHeight, Is.EqualTo(JumpArc.DefaultJumpHeight));
            Assert.That(arc.JumpApexSeconds, Is.EqualTo(JumpArc.DefaultJumpApexSeconds));
        }

        [Test]
        public void TheItemNamesAreTheArcArguments()
        {
            Assert.That(JumpArcJson.ItemNames, Is.EqualTo(_arcItems));
        }

        [Test]
        public void ReadingBesideAGamesItemsKeepsTheFallbackForWhatIsLeftOut()
        {
            var fallback = new JumpArc(1.8f, 0.35f);

            var arc = SpecJsonReader.Read(
                "{ \"runSpeed\": 6, \"jumpHeight\": 2.5 }", _source, "game JSON", _gameItems, fields => JumpArcJson.Read(fields, fallback));

            Assert.That(arc.JumpHeight, Is.EqualTo(2.5f));
            Assert.That(arc.JumpApexSeconds, Is.EqualTo(0.35f), "an item left out keeps the fallback, not the core default");
        }

        [TestCase("{ \"jumpHeight\": 0 }", "jumpHeight")]
        [TestCase("{ \"jumpApexSeconds\": -1 }", "jumpApexSeconds")]
        [TestCase("{ \"jumpHeight\": 1e30, \"jumpApexSeconds\": 1e-10 }", "jumpApexSeconds")]
        [TestCase("{ \"jumpHeight\": \"high\" }", "jumpHeight")]
        [TestCase("{ \"gravity\": 30 }", "gravity")]
        public void ABadItemIsRejectedByItsPath(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => JumpArcJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
        }

        [Test]
        public void ABadItemBesideAGamesItemsIsRejectedByItsPath()
        {
            var e = Assert.Throws<TuningJsonException>(() => SpecJsonReader.Read(
                "{ \"runSpeed\": 6, \"jumpApexSeconds\": 0 }", _source, "game JSON", _gameItems, fields => JumpArcJson.Read(fields, JumpArc.Default)));

            Assert.That(e.Item, Is.EqualTo("jumpApexSeconds"));
        }

        [Test]
        public void AnOutOfRangeValueKeepsTheArcError()
        {
            var e = Assert.Throws<TuningJsonException>(() => JumpArcJson.Parse("{ \"jumpHeight\": -1 }", _source));

            Assert.That(e.Message, Does.StartWith("jump arc JSON 'jump.json' item 'jumpHeight' is invalid: "));
            Assert.That(e.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void NullArgumentsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => JumpArcJson.Parse(null, _source));
            Assert.Throws<ArgumentNullException>(() => JumpArcJson.Read(null, JumpArc.Default));
        }
    }
}
