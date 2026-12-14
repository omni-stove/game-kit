using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Rhythm.Core.Tests
{
    public sealed class ContentJsonTests
    {
        private const string _tuning = "{'laneCount':6}";
        private const string _songs = "{'songs':[{'id':'night','audioId':'audio.night','chartId':'chart.night'}]}";

        [Test]
        public void FilesThatReadAreUsedWithoutProblems()
        {
            var problems = new List<string>();

            var content = Read(_tuning, _songs, problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Spec.LaneCount, Is.EqualTo(6));
            Assert.That(content.Songs.Find("night").ChartId, Is.EqualTo("chart.night"));
        }

        [Test]
        public void AMissingFileFallsBackToItsDefaultAlone()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(new ContentSource(null, "Rhythm/tuning"), Src(_songs, "songs.json"), problems);

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Is.EqualTo("[Rhythm] no 'Rhythm/tuning' was found; using the built-in defaults"));
            Assert.That(content.Spec, Is.SameAs(Spec.Default));
            Assert.That(content.Songs.Contains("night"), Is.True, "the other file is still used");
        }

        [Test]
        public void ABrokenFileFallsBackToItsDefaultAndSaysWhere()
        {
            var problems = new List<string>();

            var content = Read(_tuning, "{'songs':[{'id':'night','audioId':'audio.night'}]}", problems);

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith("[Rhythm] ").And.Contain("songs.json").And.Contain("songs[0].chartId").And.EndWith("; using the built-in defaults"));
            Assert.That(content.Songs, Is.SameAs(SongCatalog.Default));
            Assert.That(content.Spec.LaneCount, Is.EqualTo(6), "the other file is still used");
        }

        [Test]
        public void ProblemsAreRequired()
        {
            Assert.Throws<ArgumentNullException>(() => ContentJson.Read(default, default, null));
        }

        private static Content Read(string tuning, string songs, List<string> problems)
        {
            return ContentJson.Read(Src(tuning, "tuning.json"), Src(songs, "songs.json"), problems);
        }

        private static ContentSource Src(string json, string name)
        {
            return new ContentSource(json.Replace('\'', '"'), name);
        }
    }
}
