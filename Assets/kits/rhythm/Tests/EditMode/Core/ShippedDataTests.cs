using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameKit.Core;
using NUnit.Framework;

namespace Rhythm.Core.Tests
{
    // キットの Resources/Rhythm の JSON を全部読み、コードの既定値と同じ中身かを確かめる。既定値はコードにだけ置き、
    // JSON はその写しとしてゲームが書き換える元にするので、両者がずれると「JSON を消したら動きが変わる」ことになるため。
    public sealed class ShippedDataTests
    {
        public const int DemoNoteCount = 62;

        private static readonly int[] _fourLanes = { 0, 1, 2, 3 };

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
            Assert.That(spec.CalibrationBpm, Is.EqualTo(expected.CalibrationBpm));
            Assert.That(spec.CalibrationBeats, Is.EqualTo(expected.CalibrationBeats));
            Assert.That(spec.ResumeRewindSeconds, Is.EqualTo(expected.ResumeRewindSeconds));
        }

        [Test]
        public void EveryShippedSongHasAChartThatReadsWithoutProblems()
        {
            var content = Read(new List<string>());

            foreach (var song in content.Songs.Songs)
            {
                var chart = ReadChart(song.ChartId);

                Assert.That(chart.HasProblems, Is.False, song.ChartId);
                Assert.That(chart.LaneCount, Is.LessThanOrEqualTo(content.Spec.LaneCount), song.ChartId);
                Assert.DoesNotThrow(() => new Game(content.Spec, chart), song.ChartId);
            }
        }

        // 拍と秒の変換がテンポの変わり目で崩れていないかを通しで確かめられるよう、同梱の譜面は 4 レーンで BPM を途中で変える。
        [Test]
        public void TheShippedChartUsesFourLanesAndChangesItsTempo()
        {
            var chart = ReadChart(SongCatalog.Default.Songs[0].ChartId);

            Assert.That(chart.LaneCount, Is.EqualTo(4));
            Assert.That(chart.Notes, Has.Count.EqualTo(DemoNoteCount));
            Assert.That(chart.Tempo.Changes, Has.Count.EqualTo(3));
            Assert.That(chart.Tempo.BpmAt(0.0), Is.EqualTo(120.0));
            Assert.That(chart.Tempo.BpmAt(40.0), Is.EqualTo(150.0));
            Assert.That(chart.Tempo.BpmAt(56.0), Is.EqualTo(100.0));
            Assert.That(chart.Tempo.SecondsAt(32.0), Is.EqualTo(16.0).Within(1e-9));
            Assert.That(chart.Tempo.SecondsAt(48.0), Is.EqualTo(22.4).Within(1e-9));
            Assert.That(chart.Tempo.SecondsAt(chart.EndBeat), Is.EqualTo(32.0).Within(1e-9));
            Assert.That(chart.Notes.Select(n => n.Lane).Distinct(), Is.EquivalentTo(_fourLanes));
            Assert.That(chart.Notes.Count(n => n.IsHold), Is.EqualTo(3));
        }

        [Test]
        public void PressingAndHoldingEveryShippedNoteOnTimeClears()
        {
            var content = Read(new List<string>());
            var chart = ReadChart(SongCatalog.Default.Songs[0].ChartId);
            var game = new Game(content.Spec, chart);

            // 叩きと離しを拍の順に並べて渡す。長押しの離しは終わりの拍で渡す。
            var events = new List<KeyValuePair<double, int>>();
            foreach (var note in chart.Notes)
            {
                events.Add(new KeyValuePair<double, int>(note.Beat, note.Lane + 1));
                if (note.IsHold)
                {
                    events.Add(new KeyValuePair<double, int>(note.EndBeat, -(note.Lane + 1)));
                }
            }

            foreach (var e in events.OrderBy(x => x.Key).ThenBy(x => x.Value < 0 ? 0 : 1))
            {
                if (e.Value > 0)
                {
                    game.Press(e.Value - 1, e.Key);
                }
                else
                {
                    game.Release(-e.Value - 1, e.Key);
                }
            }

            Assert.That(game.Misses, Is.Zero);
            Assert.That(game.Score, Is.EqualTo(game.MaxScore));
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Won));
        }

        [Test]
        public void LettingTheShippedChartPassFails()
        {
            var content = Read(new List<string>());
            var chart = ReadChart(SongCatalog.Default.Songs[0].ChartId);
            var game = new Game(content.Spec, chart);

            game.Finish(chart.EndBeat + 4.0);

            Assert.That(game.Misses, Is.EqualTo(game.JudgmentCount));
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Lost));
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

        private static Chart ReadChart(string chartId)
        {
            var file = "Charts/" + chartId + ".json";
            return ChartJson.Parse(File.ReadAllText(PathOf(file)), file);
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
