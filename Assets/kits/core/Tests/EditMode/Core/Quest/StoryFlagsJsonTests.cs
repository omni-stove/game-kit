using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class StoryFlagsJsonTests
    {
        [Test]
        public void FlagsAreWrittenAsOneObjectInKeyOrderWithoutTheDefaultValue()
        {
            var flags = new Dictionary<string, int> { ["zeta"] = 2, ["alpha"] = -1, ["unset"] = 0, ["quote\"d"] = 3 };

            Assert.That(StoryFlagsJson.ToJson(flags), Is.EqualTo("{\"alpha\":-1,\"quote\\\"d\":3,\"zeta\":2}"));
            Assert.That(StoryFlagsJson.ToJson(new Dictionary<string, int>()), Is.EqualTo("{}"));
        }

        [Test]
        public void StoryFlagsAreWrittenTheSameAsTheirValues()
        {
            var flags = new StoryFlags();
            flags.Set("met", 1);
            flags.Set("chapter", 3);

            Assert.That(StoryFlagsJson.ToJson(flags), Is.EqualTo("{\"chapter\":3,\"met\":1}"));
        }

        [Test]
        public void WritingAndReadingBackGivesTheSameFlags()
        {
            var flags = new Dictionary<string, int> { ["a"] = int.MinValue, ["b"] = int.MaxValue, ["c"] = 7 };

            var read = StoryFlagsJson.FromJson(StoryFlagsJson.ToJson(flags));

            Assert.That(read, Is.EqualTo(flags));
        }

        [Test]
        public void TheKeyAndValuePairsOfOldSavesAreReadToo()
        {
            var read = StoryFlagsJson.FromJson("[{\"key\":\"zeta\",\"value\":2},{\"key\":\" alpha \",\"value\":-1}]");

            Assert.That(read.Count, Is.EqualTo(2));
            Assert.That(read["zeta"], Is.EqualTo(2));
            Assert.That(read["alpha"], Is.EqualTo(-1), "the key is trimmed");
        }

        [Test]
        public void TheParsedNodeIsReadInBothShapes()
        {
            var current = new JsonParser("{\"chapter\":3}", 8).ParseDocument();
            var old = new JsonParser("[{\"key\":\"chapter\",\"value\":3}]", 8).ParseDocument();

            Assert.That(StoryFlagsJson.FromNode(current)["chapter"], Is.EqualTo(3));
            Assert.That(StoryFlagsJson.FromNode(old)["chapter"], Is.EqualTo(3));
        }

        [TestCase("1")]
        [TestCase("\"flags\"")]
        [TestCase("null")]
        [TestCase("{\"a\":\"1\"}")]
        [TestCase("{\"a\":1.5}")]
        [TestCase("{\"a\":4294967296}")]
        [TestCase("{\" \":1}")]
        [TestCase("{\"a\":1,\" a\":2}")]
        [TestCase("[1]")]
        [TestCase("[{\"value\":1}]")]
        [TestCase("[{\"key\":\"a\"}]")]
        [TestCase("[{\"key\":\"a\",\"value\":1,\"extra\":2}]")]
        [TestCase("[{\"key\":\"a\",\"value\":1},{\"key\":\"a\",\"value\":2}]")]
        public void BrokenFlagsAreRefusedInEitherReader(string json)
        {
            Assert.Throws<FormatException>(() => StoryFlagsJson.FromNode(new JsonParser(json, 8).ParseDocument()), "node");
            Assert.Throws<FormatException>(() => StoryFlagsJson.FromJson(json), "parsed");
        }

        [Test]
        public void NothingToReadOrWriteIsTheCallersMistake()
        {
            Assert.Throws<ArgumentNullException>(() => StoryFlagsJson.ToJson((StoryFlags)null));
            Assert.Throws<ArgumentNullException>(() => StoryFlagsJson.ToJson((IReadOnlyDictionary<string, int>)null));
            Assert.Throws<ArgumentNullException>(() => StoryFlagsJson.FromJson(null));
            Assert.Throws<ArgumentNullException>(() => StoryFlagsJson.FromNode(null));
        }
    }
}
