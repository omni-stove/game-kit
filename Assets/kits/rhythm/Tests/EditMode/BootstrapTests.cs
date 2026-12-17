using System;
using System.Collections.Generic;
using System.Linq;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Rhythm.Core;
using Rhythm.Runtime;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Rhythm.Tests
{
    // Edit Mode では AddComponent で Awake が走らないので、Prepare に時計・保存先・ログの出し先を渡して流れを Tick で進める。
    // 入力の時計と音の時計は同じ値を読ませ、叩いた時刻がそのまま dspTime になるようにする。
    public sealed class BootstrapTests
    {
        private const double _startDsp = 100.0;

        // 拍の 31.25ms (2 進で割り切れる) 後に叩き、測った補正値がその値になるかを見る。
        private const double _lateSeconds = 0.03125;

        private const string TwoSongs = "{ \"songs\": [ "
            + "{ \"id\": \"first\", \"audioId\": \"song.first\", \"chartId\": \"chart.demo\" }, "
            + "{ \"id\": \"second\", \"audioId\": \"song.second\", \"chartId\": \"chart.demo\", \"difficulty\": 2 } ] }";

        private const string TwoNotes = "{ \"version\": 1, \"laneCount\": 4, \"tempo\": { \"changes\": [ { \"beat\": 0, \"bpm\": 120 } ] }, "
            + "\"notes\": [ { \"id\": \"x\", \"lane\": 0, \"beat\": 2 }, { \"id\": \"y\", \"lane\": 3, \"beat\": 3 } ] }";

        private readonly List<Object> _made = new List<Object>();
        private readonly List<string> _lines = new List<string>();
        private readonly List<string> _errors = new List<string>();
        private Bootstrap _bootstrap;
        private MemoryStorage _storage;
        private double _dsp;

        [SetUp]
        public void SetUp()
        {
            _bootstrap = new GameObject("RhythmBootstrapTest").AddComponent<Bootstrap>();
            _made.Add(_bootstrap.gameObject);
            var camera = new GameObject("RhythmBootstrapTestCamera").AddComponent<Camera>();
            _made.Add(camera.gameObject);
            _bootstrap.Wire(camera);
            _storage = new MemoryStorage();
            _dsp = _startDsp;
            _lines.Clear();
            _errors.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            if (_bootstrap.IsReady)
            {
                _bootstrap.Choose();
                _bootstrap.Controls.Dispose();
                _bootstrap.Cues.Dispose();
            }

            if (_bootstrap.Field != null)
            {
                Object.DestroyImmediate(_bootstrap.Field.gameObject);
            }

            foreach (var made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
        }

        [Test]
        public void WithNoReferenceSetTheContentIsTheKitJsonInResources()
        {
            var problems = new List<string>();

            var content = _bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content, Is.Not.SameAs(Content.Default), "the kit files were read, not replaced by the defaults");
            Assert.That(content.Spec.LaneCount, Is.EqualTo(4));
            Assert.That(content.Songs.Songs.Select(s => s.Id), Is.EqualTo(new[] { SongCatalog.DemoId }));
        }

        [Test]
        public void ASetSongListIsReadInsteadOfResources()
        {
            Set("_songs", Text("custom-songs", TwoSongs));
            var problems = new List<string>();

            var content = _bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Songs.Songs.Select(s => s.Id), Is.EqualTo(new[] { "first", "second" }));
            Assert.That(content.Spec.LaneCount, Is.EqualTo(4), "the tuning still comes from Resources");
        }

        [TestCase("_tuning")]
        [TestCase("_songs")]
        public void ASetReferenceThatCannotBeReadIsReportedWithoutLookingInResources(string field)
        {
            Set(field, Text("broken" + field, "{ not json"));
            var problems = new List<string>();

            _bootstrap.ReadContent(problems);

            Assert.That(problems, Has.Count.EqualTo(1), "only the set file is rejected");
            Assert.That(problems[0], Does.StartWith(Log.Tag));
            Assert.That(problems[0], Does.Contain("broken" + field));
            Assert.That(problems[0], Does.Not.Contain("Resources/"));
        }

        [Test]
        public void ANewBootstrapHasNoFilesChartsLooksOrSoundsSet()
        {
            var files = _bootstrap.Files;

            Assert.That(files.Names, Is.EqualTo(ResourcePaths.DataFiles));
            Assert.That(files.Names.Select(name => files[name]), Has.All.Null);
            Assert.That(_bootstrap.Charts, Is.Empty);
            Assert.That(_bootstrap.Look.Note.IsSet || _bootstrap.Look.Lane.IsSet || _bootstrap.Look.JudgeLine.IsSet, Is.False);
            Assert.That(_bootstrap.Sounds.Hit.IsSet || _bootstrap.Sounds.Miss.IsSet || _bootstrap.Sounds.Calibration.IsSet, Is.False);
            Assert.That(_bootstrap.ResolveInputActions(), Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath)));
        }

        [Test]
        public void UsedFilesAndChartsFillTheSlots()
        {
            var songs = Text("used-songs", TwoSongs);
            var input = Text("used-input", Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text);
            var chart = Text("used-chart", TwoNotes);

            _bootstrap.Use(
                ResourcePaths.NewFiles().Set(ResourcePaths.SongsFile, songs).Set(ResourcePaths.InputActionsFile, input),
                new[] { new LookEntry<TextAsset>("chart.demo", chart) });

            var serialized = new SerializedObject(_bootstrap);
            Assert.That(serialized.FindProperty("_songs._asset").objectReferenceValue, Is.SameAs(songs), "the slot is saved with the scene");
            Assert.That(serialized.FindProperty("_charts").arraySize, Is.EqualTo(1));
            Assert.That(_bootstrap.Files[ResourcePaths.TuningFile], Is.Null);
            Assert.That(_bootstrap.ResolveInputActions(), Is.SameAs(input));
            Assert.That(ChartFiles.Find(_bootstrap.Charts, "chart.demo"), Is.SameAs(chart));
        }

        [Test]
        public void UsingNoChartsEmptiesTheChartSlots()
        {
            _bootstrap.Use(ResourcePaths.NewFiles(), new[] { new LookEntry<TextAsset>("chart.demo", Text("chart", TwoNotes)) });

            _bootstrap.Use(ResourcePaths.NewFiles());

            Assert.That(_bootstrap.Charts, Is.Empty);
            Assert.Throws<ArgumentNullException>(() => _bootstrap.Use(null));
        }

        [Test]
        public void ASetMissingAKitFileNameIsRefusedWithoutChangingTheSlots()
        {
            var songs = Text("kept-songs", TwoSongs);
            Set("_songs", songs);
            var fewer = new DataFileSet(new[] { ResourcePaths.TuningFile }).Set(ResourcePaths.TuningFile, Text("other", "{}"));

            Assert.Throws<ArgumentException>(() => _bootstrap.Use(fewer));
            Assert.That(_bootstrap.Files[ResourcePaths.SongsFile], Is.SameAs(songs));
        }

        [Test]
        public void FilesAndChartsFromAResourcesFolderAreFoundByTheKitNames()
        {
            var files = ResourcePaths.FilesIn(ResourcePaths.Folder + "/");
            var charts = ResourcePaths.ChartsIn(ResourcePaths.Folder, SongCatalog.Default);

            Assert.That(files[ResourcePaths.TuningFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.TuningPath)));
            Assert.That(files[ResourcePaths.SongsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.SongsPath)));
            Assert.That(files[ResourcePaths.InputActionsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath)));
            Assert.That(ResourcePaths.ChartPath("chart.demo"), Is.EqualTo("Rhythm/Charts/chart.demo"));
            Assert.That(charts.Select(c => c.Id), Is.EqualTo(new[] { "chart.demo" }));
            Assert.That(charts[0].Asset.Asset, Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.ChartPath("chart.demo"))));
            Assert.That(ResourcePaths.ChartsIn("RhythmNoSuchFolder", SongCatalog.Default), Is.Empty);
            Assert.Throws<ArgumentException>(() => ResourcePaths.ChartPath(" "));
        }

        [Test]
        public void NothingIsPlayedBeforePrepare()
        {
            Assert.That(_bootstrap.IsReady, Is.False);
            Assert.That(_bootstrap.Phase, Is.EqualTo(Phase.None));
            Assert.That(_bootstrap.Game, Is.Null);
            Assert.That(_bootstrap.Selected, Is.Null);
            Assert.DoesNotThrow(() => _bootstrap.Tick());
            Assert.Throws<InvalidOperationException>(() => _bootstrap.Confirm());
            Assert.Throws<InvalidOperationException>(() => _bootstrap.Choose());
        }

        [Test]
        public void PreparingStartsByChoosingTheFirstSong()
        {
            var phases = new List<Phase>();
            _bootstrap.PhaseChanged += phases.Add;

            Prepare();

            Assert.That(_bootstrap.IsReady, Is.True);
            Assert.That(phases, Is.EqualTo(new[] { Phase.Choosing }));
            Assert.That(_bootstrap.Selected.Id, Is.EqualTo(SongCatalog.DemoId));
            Assert.That(_lines, Is.EqualTo(new[] { Log.Choosing(SongCatalog.DemoId, 0, 1) }));
            Assert.That(_errors, Is.Empty);
            Assert.That(_bootstrap.Field, Is.Null, "the lanes are made when a song is played");
            Assert.Throws<InvalidOperationException>(() => _bootstrap.Prepare());
        }

        [Test]
        public void TheFirstLanePicksThePreviousSongTheLastTheNextAndAnotherPlaysIt()
        {
            Set("_songs", Text("two-songs", TwoSongs));
            SaveOffset(0.0);
            var selected = new List<string>();
            _bootstrap.SongSelected += song => selected.Add(song.Id);
            Prepare();

            Tap(3);
            Assert.That(_bootstrap.Selected.Id, Is.EqualTo("second"));
            Tap(3);
            Assert.That(_bootstrap.Selected.Id, Is.EqualTo("first"), "the list wraps around");
            Tap(0);
            Assert.That(_bootstrap.Selected.Id, Is.EqualTo("second"));
            Assert.That(_bootstrap.Phase, Is.EqualTo(Phase.Choosing));

            Tap(1);

            Assert.That(selected, Is.EqualTo(new[] { "first", "second", "first", "second" }));
            Assert.That(_bootstrap.Phase, Is.EqualTo(Phase.Playing));
            Assert.That(_bootstrap.Song.Id, Is.EqualTo("second"));
            Assert.That(_lines, Has.Member(Log.Choosing("second", 1, 2)));
        }

        [Test]
        public void TheFirstPlayMeasuresTheLatencyAndThenPlaysTheSongWithIt()
        {
            Prepare();
            Calibration calibration = null;
            var results = new List<LatencyCalibrationResult>();
            _bootstrap.CalibrationStarted += started => calibration = started;
            _bootstrap.Calibrated += results.Add;

            Assert.That(_bootstrap.HasSavedLatency, Is.False);
            Assert.That(_bootstrap.Confirm(), Is.True);

            Assert.That(_bootstrap.Phase, Is.EqualTo(Phase.Calibrating));
            Assert.That(calibration, Is.SameAs(_bootstrap.Calibration));
            Assert.That(calibration.Beats, Is.EqualTo(Spec.DefaultCalibrationBeats));
            Assert.That(calibration.Tempo.BpmAt(0.0), Is.EqualTo(Spec.DefaultCalibrationBpm));
            Assert.That(_lines, Has.Member(Log.Calibrating(Spec.DefaultCalibrationBeats, Spec.DefaultCalibrationBpm)));

            var zero = _startDsp + SongClock.DefaultLeadSeconds;
            for (var beat = 0; beat < calibration.Beats; beat++)
            {
                Press(beat % 4, zero + calibration.Tempo.SecondsAt(beat) + _lateSeconds);
                Release(beat % 4, _dsp);
            }

            Assert.That(_bootstrap.Phase, Is.EqualTo(Phase.Calibrating), "the last beat's late taps are still awaited");
            // 足した時刻から引き戻すと丸めで僅かに手前になることがあるので、少し後にする。
            _dsp = zero + calibration.EndSeconds + 0.0078125;
            _bootstrap.Tick();

            Assert.That(results, Has.Count.EqualTo(1));
            Assert.That(results[0].Status, Is.EqualTo(LatencyCalibrationStatus.Measured));
            Assert.That(results[0].OffsetMs, Is.EqualTo(_lateSeconds * 1000.0).Within(1e-6));
            Assert.That(_bootstrap.HasSavedLatency, Is.True);
            Assert.That(_bootstrap.Calibration, Is.Null);
            Assert.That(_bootstrap.Phase, Is.EqualTo(Phase.Playing), "the chosen song is played after the measurement");
            Assert.That(_bootstrap.Clock.OffsetMs, Is.EqualTo(_lateSeconds * 1000.0).Within(1e-6));
            Assert.That(_lines.Any(l => l.StartsWith(Log.Tag + " started song 'demo' chart 'chart.demo' notes 62", StringComparison.Ordinal)), Is.True);
        }

        [Test]
        public void ASavedOffsetSkipsTheMeasurement()
        {
            SaveOffset(25.0);
            Prepare();
            var started = new List<Game>();
            _bootstrap.GameStarted += started.Add;

            Assert.That(_bootstrap.Confirm(), Is.True);

            Assert.That(_bootstrap.Phase, Is.EqualTo(Phase.Playing));
            Assert.That(_bootstrap.Calibration, Is.Null);
            Assert.That(started, Is.EqualTo(new[] { _bootstrap.Game }));
            Assert.That(_bootstrap.Clock.OffsetMs, Is.EqualTo(25.0));
            Assert.That(_bootstrap.Clock.State, Is.EqualTo(SongClockState.Playing));
            Assert.That(_bootstrap.Game.Chart.Notes, Has.Count.EqualTo(62));
            Assert.That(_lines, Has.Member(Log.Started(SongCatalog.DemoId, "chart.demo", 62, 25.0)));
        }

        [Test]
        public void TheSongIsTheClickTrackWhenItsSoundIsEmptyAndTheLanesAreMade()
        {
            SaveOffset(0.0);
            Prepare();

            _bootstrap.Confirm();

            var source = _bootstrap.Clock.Source;
            Assert.That(source.clip, Is.Not.Null);
            Assert.That(source.clip.name, Is.EqualTo(ClickTrack.ClipName));
            Assert.That(_bootstrap.Field, Is.Not.Null);
            Assert.That(_bootstrap.Field.LaneCount, Is.EqualTo(4));
            Assert.That(_bootstrap.Field.gameObject.activeSelf, Is.True);

            var clip = source.clip;
            _bootstrap.Choose();

            Assert.That(clip == null, Is.True, "the made click track is destroyed");
            Assert.That(_bootstrap.Clock, Is.Null);
            Assert.That(_bootstrap.Field.gameObject.activeSelf, Is.False, "the lanes are hidden while choosing");
        }

        [Test]
        public void PressingEveryNoteOnTimeLogsTheJudgmentsAndAWin()
        {
            SaveOffset(0.0);
            Prepare();
            var outcomes = new List<Outcome>();
            _bootstrap.Ended += outcomes.Add;
            _bootstrap.Confirm();
            var chart = _bootstrap.Game.Chart;
            var zero = _startDsp + SongClock.DefaultLeadSeconds;

            // 叩きと離しを時刻の順に並べる。叩くだけのノーツは叩いた拍で離す。同じ拍では叩きを先にし、叩いたキーを離してから叩くことが無いようにする。
            var events = new List<(double Beat, int Lane, bool Press)>();
            foreach (var note in chart.Notes)
            {
                events.Add((note.Beat, note.Lane, true));
                events.Add((note.IsHold ? note.EndBeat : note.Beat, note.Lane, false));
            }

            foreach (var e in events.OrderBy(x => x.Beat).ThenBy(x => x.Press ? 0 : 1))
            {
                var dsp = zero + chart.Tempo.SecondsAt(e.Beat);
                if (e.Press)
                {
                    Press(e.Lane, dsp);
                }
                else
                {
                    Release(e.Lane, dsp);
                }
            }

            var game = _bootstrap.Game;
            Assert.That(game.Misses, Is.Zero);
            Assert.That(game.Score, Is.EqualTo(game.MaxScore));
            Assert.That(outcomes, Is.EqualTo(new[] { Outcome.Won }));
            Assert.That(_bootstrap.Phase, Is.EqualTo(Phase.Results));
            Assert.That(_lines.Count(l => l.StartsWith(Log.Tag + " perfect ", StringComparison.Ordinal)), Is.EqualTo(game.JudgmentCount));
            Assert.That(_lines.Last(), Is.EqualTo(Log.Ended(Outcome.Won, game.MaxScore, game.JudgmentCount, 0)));
            Assert.That(_errors, Is.Empty);
        }

        [Test]
        public void LettingTheSongPassFailsAndAPressGoesBackToChoosing()
        {
            SaveOffset(0.0);
            Prepare();
            var outcomes = new List<Outcome>();
            _bootstrap.Ended += outcomes.Add;
            _bootstrap.Confirm();
            var game = _bootstrap.Game;

            _dsp = _startDsp + SongClock.DefaultLeadSeconds + game.Chart.Tempo.SecondsAt(game.Chart.EndBeat) + 1.0;
            _bootstrap.Tick();

            Assert.That(outcomes, Is.EqualTo(new[] { Outcome.Lost }));
            Assert.That(game.Misses, Is.EqualTo(game.JudgmentCount));
            Assert.That(_bootstrap.Phase, Is.EqualTo(Phase.Results));
            Assert.That(_lines.Last(), Does.StartWith(Log.Tag + " ended lost score 0"));

            Release(0, _dsp);
            Assert.That(_bootstrap.Phase, Is.EqualTo(Phase.Results), "a release does not leave the results");

            Press(1, _dsp);

            Assert.That(_bootstrap.Phase, Is.EqualTo(Phase.Choosing));
            Assert.That(_bootstrap.Clock, Is.Null);
            Assert.That(_bootstrap.Game, Is.SameAs(game), "the last game stays readable");
        }

        [Test]
        public void ASetChartIsPlayedInsteadOfTheKitChart()
        {
            SaveOffset(0.0);
            _bootstrap.Use(ResourcePaths.NewFiles(), new[] { new LookEntry<TextAsset>("chart.demo", Text("two-notes", TwoNotes)) });
            Prepare();

            _bootstrap.Confirm();

            Assert.That(_bootstrap.Game.Chart.Notes.Select(n => n.Id), Is.EqualTo(new[] { "x", "y" }));
        }

        [Test]
        public void ASongWithoutAChartIsNotPlayedAndSaysWhereToPutIt()
        {
            SaveOffset(0.0);
            Set("_songs", Text("lost-chart", "{ \"songs\": [ { \"id\": \"lost\", \"audioId\": \"song.lost\", \"chartId\": \"chart.lost\" } ] }"));
            Prepare();

            Assert.That(_bootstrap.Confirm(), Is.False);

            Assert.That(_bootstrap.Phase, Is.EqualTo(Phase.Choosing));
            Assert.That(_bootstrap.Game, Is.Null);
            Assert.That(_errors, Is.EqualTo(new[] { Log.ChartMissing("lost", "chart.lost", "Rhythm/Charts/chart.lost") }));
        }

        [Test]
        public void AChartThatCannotBeReadIsNotPlayed()
        {
            SaveOffset(0.0);
            _bootstrap.Use(ResourcePaths.NewFiles(), new[] { new LookEntry<TextAsset>("chart.demo", Text("broken-chart", "{ \"version\": 1 }")) });
            Prepare();

            Assert.That(_bootstrap.Confirm(), Is.False);

            Assert.That(_bootstrap.Phase, Is.EqualTo(Phase.Choosing));
            Assert.That(_errors, Has.Count.EqualTo(1));
            Assert.That(_errors[0], Does.StartWith(Log.Tag + " the chart 'broken-chart' could not be read"));
        }

        [Test]
        public void ACalibrationThatCannotBeMadeReturnsToChoosingWithAnError()
        {
            Set("_tuning", Text("long-calibration", "{ \"calibrationBpm\": 40, \"calibrationBeats\": 1000 }"));
            Prepare();

            _bootstrap.Confirm();

            Assert.That(_bootstrap.Phase, Is.EqualTo(Phase.Choosing));
            Assert.That(_bootstrap.Calibration, Is.Null);
            Assert.That(_errors, Has.Count.EqualTo(1));
            Assert.That(_errors[0], Does.StartWith(Log.Tag + " the latency calibration cannot be made with 1000 beats at 40 bpm"));
        }

        [Test]
        public void PlayingASongByIdSelectsIt()
        {
            SaveOffset(0.0);
            Set("_songs", Text("two-songs", TwoSongs));
            Prepare();

            Assert.That(_bootstrap.Play("second"), Is.True);

            Assert.That(_bootstrap.SelectedIndex, Is.EqualTo(1));
            Assert.That(_bootstrap.Song.Id, Is.EqualTo("second"));
            Assert.Throws<ArgumentException>(() => _bootstrap.Play("third"));
        }

        private void Prepare()
        {
            Assert.That(_bootstrap.Prepare(() => _dsp, new InputClock(() => _dsp, () => _dsp), _storage, _lines.Add, _errors.Add), Is.True);
        }

        private void SaveOffset(double offsetMs)
        {
            _storage.Write(LatencySettingsStore.DefaultSlot, LatencySettingsStore.ToJson(offsetMs));
        }

        // 選ぶ間のレーンを今の時刻で叩いて離す。
        private void Tap(int lane)
        {
            Press(lane, _dsp);
            Release(lane, _dsp);
        }

        private void Press(int lane, double dsp)
        {
            _dsp = dsp;
            _bootstrap.Controls.Push(lane, true, dsp);
            _bootstrap.Tick();
        }

        private void Release(int lane, double dsp)
        {
            _dsp = dsp;
            _bootstrap.Controls.Push(lane, false, dsp);
            _bootstrap.Tick();
        }

        private TextAsset Text(string name, string text)
        {
            var asset = new TextAsset(text) { name = name };
            _made.Add(asset);
            return asset;
        }

        private void Set(string field, Object asset)
        {
            var serialized = new SerializedObject(_bootstrap);
            var property = serialized.FindProperty(field + "._asset");
            Assert.That(property, Is.Not.Null, field);
            property.objectReferenceValue = asset;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private sealed class MemoryStorage : ISaveStorage
        {
            private readonly Dictionary<string, string> _slots = new Dictionary<string, string>();

            public bool TryRead(string slot, out string text)
            {
                return _slots.TryGetValue(slot, out text);
            }

            public void Write(string slot, string text)
            {
                _slots[slot] = text;
            }

            public void Delete(string slot) => _slots.Remove(slot);
        }
    }
}
