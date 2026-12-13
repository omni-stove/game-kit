using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class FlipbookJsonTests
    {
        private const string _source = "flipbook.json";
        private static readonly string[] _expectedItemNames = { "clips" };
        private static readonly string[] _expectedClipItemNames = { "id", "framesPerSecond", "wrap" };

        [Test]
        public void TheResourcePathAndItemNamesStayPut()
        {
            Assert.That(FlipbookJson.ResourcePath, Is.EqualTo("Tuning/flipbook"));
            Assert.That(FlipbookJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(FlipbookJson.ClipItemNames, Is.EqualTo(_expectedClipItemNames));
            Assert.That(FlipbookJson.DefaultClips, Is.Empty);
        }

        [Test]
        public void ReadsEveryClipInOrder()
        {
            var clips = FlipbookJson.Parse(
                "{\"clips\": ["
                + "{\"id\": \"run\", \"framesPerSecond\": 10, \"wrap\": \"Repeat\"},"
                + "{\"id\": \"die\", \"framesPerSecond\": 8, \"wrap\": \"Once\"},"
                + "{\"id\": \"idle\", \"framesPerSecond\": 4.5, \"wrap\": \"PingPong\"}]}",
                _source);

            Assert.That(clips.Count, Is.EqualTo(3));
            Assert.That(clips[0].Id, Is.EqualTo("run"));
            Assert.That(clips[0].FramesPerSecond, Is.EqualTo(10f));
            Assert.That(clips[0].Wrap, Is.EqualTo(FlipbookWrap.Repeat));
            Assert.That(clips[1].Id, Is.EqualTo("die"));
            Assert.That(clips[1].FramesPerSecond, Is.EqualTo(8f));
            Assert.That(clips[1].Wrap, Is.EqualTo(FlipbookWrap.Once));
            Assert.That(clips[2].Id, Is.EqualTo("idle"));
            Assert.That(clips[2].FramesPerSecond, Is.EqualTo(4.5f));
            Assert.That(clips[2].Wrap, Is.EqualTo(FlipbookWrap.PingPong));
        }

        [Test]
        public void LeftOutClipItemsUseTheDefaults()
        {
            var clips = FlipbookJson.Parse("{\"clips\": [{\"id\": \"walk\"}]}", _source);

            Assert.That(clips[0].FramesPerSecond, Is.EqualTo(FlipbookSpec.DefaultFramesPerSecond));
            Assert.That(clips[0].Wrap, Is.EqualTo(FlipbookSpec.DefaultWrap));
            Assert.That(FlipbookJson.Parse("{\"clips\": []}", _source), Is.Empty);
        }

        [TestCase("{}", "clips")]
        [TestCase("{\"clips\": {}}", "clips")]
        [TestCase("{\"clips\": [], \"speed\": 1}", "speed")]
        [TestCase("{\"clips\": [{\"framesPerSecond\": 10}]}", "clips[0].id")]
        [TestCase("{\"clips\": [{\"id\": \" \"}]}", "clips[0].id")]
        [TestCase("{\"clips\": [{\"id\": \"run\", \"framesPerSecond\": 0}]}", "clips[0].framesPerSecond")]
        [TestCase("{\"clips\": [{\"id\": \"run\", \"wrap\": \"Bounce\"}]}", "clips[0].wrap")]
        [TestCase("{\"clips\": [{\"id\": \"run\", \"loop\": true}]}", "clips[0].loop")]
        [TestCase("{\"clips\": [{\"id\": \"run\"}, {\"id\": \"run\"}]}", "clips[1].id")]
        public void AWrongItemIsRejectedAtItsPlace(string json, string item)
        {
            var rejected = Assert.Throws<TuningJsonException>(() => FlipbookJson.Parse(json, _source));

            Assert.That(rejected.SourceName, Is.EqualTo(_source));
            Assert.That(rejected.Item, Is.EqualTo(item));
            Assert.That(rejected.Message, Does.StartWith("flipbook JSON '" + _source + "'"));
        }

        [Test]
        public void BrokenJsonIsRejected()
        {
            Assert.That(Assert.Throws<TuningJsonException>(() => FlipbookJson.Parse("{\"clips\": ", _source)).Item, Is.Null);
            Assert.Throws<ArgumentNullException>(() => FlipbookJson.Parse(null, _source));
        }
    }
}
