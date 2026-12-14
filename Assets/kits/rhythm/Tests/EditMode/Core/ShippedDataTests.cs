using System.Collections.Generic;
using System.IO;
using GameKit.Core;
using NUnit.Framework;

namespace Rhythm.Core.Tests
{
    // キットの Resources/Rhythm の JSON を全部読み、コードの既定値と同じ中身かを確かめる。既定値はコードにだけ置き、
    // JSON はその写しとしてゲームが書き換える元にするので、両者がずれると「JSON を消したら動きが変わる」ことになるため。
    public sealed class ShippedDataTests
    {
        [Test]
        public void TheShippedFilesReadWithoutProblems()
        {
            var problems = new List<string>();

            var content = Read(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Spec, Is.Not.SameAs(Spec.Default), "the tuning was read, not replaced by the defaults");
            Assert.That(content.Songs, Is.Not.SameAs(SongCatalog.Default), "the songs were read, not replaced by the defaults");
        }

        [Test]
        public void TheShippedTuningMatchesTheDefaults()
        {
            var spec = SpecJson.Parse(File.ReadAllText(PathOf("tuning.json")), "tuning.json");
            var expected = Spec.Default;

            Assert.That(spec.LaneCount, Is.EqualTo(expected.LaneCount));
            Assert.That(spec.ScrollSpeed, Is.EqualTo(expected.ScrollSpeed));
            Assert.That(spec.Judges, Has.Count.EqualTo(expected.Judges.Count));
            for (var i = 0; i < expected.Judges.Count; i++)
            {
                var judge = spec.Judges[i];
                var want = expected.Judges[i];
                Assert.That(judge.Id, Is.EqualTo(want.Id));
                Assert.That(judge.WindowMs, Is.EqualTo(want.WindowMs), want.Id);
                Assert.That(judge.Score, Is.EqualTo(want.Score), want.Id);
                Assert.That(judge.Gauge, Is.EqualTo(want.Gauge), want.Id);
            }

            Assert.That(spec.MissGauge, Is.EqualTo(expected.MissGauge));
            Assert.That(spec.GaugeMax, Is.EqualTo(expected.GaugeMax));
            Assert.That(spec.StartGauge, Is.EqualTo(expected.StartGauge));
            Assert.That(spec.ClearGauge, Is.EqualTo(expected.ClearGauge));
            Assert.That(spec.ReleaseWindowMs, Is.EqualTo(expected.ReleaseWindowMs));
        }

        [Test]
        public void TheShippedSongsMatchTheDefaults()
        {
            var catalog = SongJson.Parse(File.ReadAllText(PathOf("songs.json")), "songs.json");
            var expected = SongCatalog.Default;

            Assert.That(catalog.Songs, Has.Count.EqualTo(expected.Songs.Count));
            for (var i = 0; i < expected.Songs.Count; i++)
            {
                var song = catalog.Songs[i];
                var want = expected.Songs[i];
                Assert.That(song.Id, Is.EqualTo(want.Id));
                Assert.That(song.AudioId, Is.EqualTo(want.AudioId), want.Id);
                Assert.That(song.ChartId, Is.EqualTo(want.ChartId), want.Id);
                Assert.That(song.Difficulty, Is.EqualTo(want.Difficulty), want.Id);
                Assert.That(song.NameKey, Is.EqualTo(want.NameKey), want.Id);
            }
        }

        // 既定のゲージは 20 から始まり、PERFECT ごとに 2 増えて 70 でクリアなので、32 個の譜面にして 25 回以上の PERFECT でクリアに届かせる。
        [Test]
        public void PressingEveryNoteOnTimeClearsWithTheShippedTuning()
        {
            var content = Read(new List<string>());
            var chart = Stream(content.Spec.LaneCount, 32);
            var game = new Game(content.Spec, chart);

            foreach (var note in chart.Notes)
            {
                game.Press(note.Lane, note.Beat);
            }

            Assert.That(game.Score, Is.EqualTo(game.MaxScore));
            Assert.That(game.MaxCombo, Is.EqualTo(32));
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Won));
        }

        [Test]
        public void DoingNothingFailsWithTheShippedTuning()
        {
            var content = Read(new List<string>());
            var chart = Stream(content.Spec.LaneCount, 32);
            var game = new Game(content.Spec, chart);

            game.Advance(chart.EndBeat + 4.0);

            Assert.That(game.Misses, Is.EqualTo(32));
            Assert.That(game.Gauge, Is.Zero);
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Lost));
        }

        // 1 拍ごとにレーンを順に回る譜面。
        private static Chart Stream(int laneCount, int count)
        {
            var notes = new ChartNote[count];
            for (var i = 0; i < count; i++)
            {
                notes[i] = new ChartNote("n" + i, i % laneCount, 1.0 + i);
            }

            return new Chart(TempoMap.Constant(120.0), laneCount, notes);
        }

        private static Content Read(List<string> problems)
        {
            return ContentJson.Read(Source("tuning.json"), Source("songs.json"), problems);
        }

        private static ContentSource Source(string file)
        {
            return new ContentSource(File.ReadAllText(PathOf(file)), file);
        }

        // Unity はプロジェクトのルートで、dotnet は bin の下で走らせるので、両方から上へ探す。
        private static string PathOf(string file)
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "rhythm", "Resources", "Rhythm", file);
                    if (File.Exists(path))
                    {
                        return path;
                    }
                }
            }

            Assert.Ignore("Assets/kits/rhythm exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
