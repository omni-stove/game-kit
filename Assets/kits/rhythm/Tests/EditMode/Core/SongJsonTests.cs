using System;
using GameKit.Core;
using NUnit.Framework;

namespace Rhythm.Core.Tests
{
    public sealed class SongJsonTests
    {
        [Test]
        public void AFileWithoutSongsTakesTheDefaultSongs()
        {
            Assert.That(Parse("{}"), Is.SameAs(SongCatalog.Default));
        }

        [Test]
        public void TheWrittenSongsAreReadAndFoundById()
        {
            var catalog = Parse(
                "{'songs':[{'id':'opening-easy','audioId':'audio.opening','chartId':'charts/opening-easy','difficulty':2,'nameKey':'song.opening'}," +
                "{'id':'opening-hard','audioId':'audio.opening','chartId':'charts/opening-hard'}]}");

            Assert.That(catalog.Songs, Has.Count.EqualTo(2));
            var easy = catalog.Find("opening-easy");
            Assert.That(easy.AudioId, Is.EqualTo("audio.opening"));
            Assert.That(easy.ChartId, Is.EqualTo("charts/opening-easy"));
            Assert.That(easy.Difficulty, Is.EqualTo(2));
            Assert.That(easy.NameKey, Is.EqualTo("song.opening"));

            var hard = catalog.Find("opening-hard");
            Assert.That(hard.Difficulty, Is.EqualTo(SongSpec.DefaultDifficulty));
            Assert.That(hard.NameKey, Is.Empty);

            Assert.That(catalog.Contains("opening-normal"), Is.False);
            Assert.That(catalog.TryFind("opening-normal", out var missing), Is.False);
            Assert.That(missing, Is.Null);
            Assert.Throws<ArgumentOutOfRangeException>(() => catalog.Find("opening-normal"));
        }

        [Test]
        public void TheDefaultSongCanBeFoundById()
        {
            var song = SongCatalog.Default.Find(SongCatalog.DemoId);

            Assert.That(song.AudioId, Is.Not.Empty);
            Assert.That(song.ChartId, Is.Not.Empty);
            Assert.That(song.NameKey, Is.Not.Empty);
        }

        [TestCase("{'songs':[]}", "songs")]
        [TestCase("{'songs':[{'audioId':'a','chartId':'c'}]}", "songs[0].id")]
        [TestCase("{'songs':[{'id':'s','chartId':'c'}]}", "songs[0].audioId")]
        [TestCase("{'songs':[{'id':'s','audioId':' ','chartId':'c'}]}", "songs[0].audioId")]
        [TestCase("{'songs':[{'id':'s','audioId':'a'}]}", "songs[0].chartId")]
        [TestCase("{'songs':[{'id':'s','audioId':'a','chartId':'c','difficulty':0}]}", "songs[0].difficulty")]
        [TestCase("{'songs':[{'id':'s','audioId':'a','chartId':'c'},{'id':'s','audioId':'b','chartId':'d'}]}", "songs[1].id")]
        [TestCase("{'songs':[{'id':'s','audioId':'a','chartId':'c','bpm':120}]}", "songs[0].bpm")]
        public void AWrongItemIsRefusedWithItsPath(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => Parse(json));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo("songs.json"));
        }

        private static SongCatalog Parse(string json)
        {
            return SongJson.Parse(json.Replace('\'', '"'), "songs.json");
        }
    }
}
