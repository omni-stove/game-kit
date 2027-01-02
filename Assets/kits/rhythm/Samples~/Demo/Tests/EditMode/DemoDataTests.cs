using System.Collections.Generic;
using System.Linq;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Rhythm.Core;
using Rhythm.Runtime;
using Rhythm.Samples.Demo.Editor;
using UnityEngine;

namespace Rhythm.Samples.Demo.Tests
{
    // サンプルの JSON と譜面が読めて、キットの既定とは別のゲームとして読まれることを確かめる。どれかが読めずに既定へ戻ると、
    // キットのままのゲームが動いても気付けないため。
    public sealed class DemoDataTests
    {
        public static readonly string[] SongIds = { "warmup", "drive" };
        public static readonly string[] ChartIds = { "chart.warmup", "chart.drive" };
        public static readonly string[] JudgeIds = { "just", "near", "far" };
        public const float ScrollSpeed = 1.5f;

        [Test]
        public void EverySampleFileIsInItsOwnResourcesFolder()
        {
            var files = DemoSceneBuilder.LoadFiles();

            var assets = ResourcePaths.DataFiles.Select(name => files[name]).ToArray();
            Assert.That(assets, Has.Length.EqualTo(6));
            Assert.That(assets, Has.All.Not.Null);
            Assert.That(assets, Is.Unique);
            Assert.That(files[ResourcePaths.SongsFile], Is.Not.SameAs(Resources.Load<TextAsset>(ResourcePaths.SongsPath)), "the kit files stay where they are");
            Assert.That(DemoSceneBuilder.ResourcesFolder, Is.Not.EqualTo(ResourcePaths.Folder));
        }

        [Test]
        public void TheSampleFilesReadWithoutProblems()
        {
            var problems = new List<string>();

            var content = Bootstrap.LoadContent(DemoSceneBuilder.LoadFiles(), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Spec, Is.Not.SameAs(Spec.Default), "the tuning was read, not replaced by the defaults");
            Assert.That(content.Songs, Is.Not.SameAs(SongCatalog.Default), "the songs were read, not replaced by the defaults");
        }

        [Test]
        public void TheSampleTuningIsNotTheKits()
        {
            var spec = DemoSceneBuilder.LoadContent().Spec;

            Assert.That(spec.Judges.Select(j => j.Id), Is.EqualTo(JudgeIds));
            Assert.That(spec.Judges[0].WindowMs, Is.EqualTo(30.0).And.Not.EqualTo(Spec.Default.Judges[0].WindowMs));
            Assert.That(spec.ScrollSpeed, Is.EqualTo(ScrollSpeed).And.Not.EqualTo(Spec.DefaultScrollSpeed));
            Assert.That(spec.StartGauge, Is.EqualTo(30f).And.Not.EqualTo(Spec.DefaultStartGauge));
            Assert.That(spec.ClearGauge, Is.EqualTo(60f).And.Not.EqualTo(Spec.DefaultClearGauge));
            Assert.That(spec.MissGauge, Is.EqualTo(-8f).And.Not.EqualTo(Spec.DefaultMissGauge));
            Assert.That(spec.ReleaseWindowMs, Is.EqualTo(90.0).And.Not.EqualTo(Spec.DefaultReleaseWindowMs));
            Assert.That(spec.CalibrationBpm, Is.EqualTo(100.0).And.Not.EqualTo(Spec.DefaultCalibrationBpm));
            Assert.That(spec.CalibrationBeats, Is.EqualTo(12).And.Not.EqualTo(Spec.DefaultCalibrationBeats));
            Assert.That(spec.ResumeRewindSeconds, Is.EqualTo(1.5).And.Not.EqualTo(Spec.DefaultResumeRewindSeconds));
        }

        [Test]
        public void TheSampleSoundsNameEveryJudgeOfTheSampleTuning()
        {
            var sounds = Bootstrap.LoadSounds(DemoSceneBuilder.LoadFiles());
            var kit = Bootstrap.LoadSounds(ResourcePaths.NewFiles());

            Assert.That(sounds, Is.Not.SameAs(SoundSpec.Default), "the sounds were read, not replaced by the defaults");
            Assert.That(sounds.MaxVoices, Is.EqualTo(16).And.Not.EqualTo(kit.MaxVoices));
            foreach (var key in JudgeIds.Select(SoundKeys.Judge).Concat(new[] { SoundKeys.Hit, SoundKeys.Miss, SoundKeys.Won, SoundKeys.Lost }))
            {
                Assert.That(sounds.Find(key), Is.Not.Null, key);
            }

            Assert.That(sounds.Find(SoundKeys.Hit).MinIntervalSeconds, Is.Zero, "a hit is never thinned");
        }

        [Test]
        public void TheSampleFeedbackPlaysOnlyAtTheEndWithItsSound()
        {
            var feedback = Bootstrap.LoadFeedback(DemoSceneBuilder.LoadFiles());
            var sounds = Bootstrap.LoadSounds(DemoSceneBuilder.LoadFiles());

            Assert.That(feedback.Feedbacks.Select(f => f.Key), Is.EquivalentTo(FeedbackKeys.All));
            Assert.That(feedback.Feedbacks.Any(f => f.HasHitStop), Is.False);
            foreach (var entry in feedback.Feedbacks)
            {
                Assert.That(sounds.Find(entry.Sound), Is.Not.Null, entry.Key);
            }
        }

        [Test]
        public void TheSampleTouchButtonsPressTheSampleActions()
        {
            var files = DemoSceneBuilder.LoadFiles();
            var touch = files[ResourcePaths.TouchControlsFile];
            var spec = TouchControlsJson.Parse(touch.text, touch.name);
            using (var controls = Controls.Load(files[ResourcePaths.InputActionsFile].text, DemoSceneBuilder.LoadContent().Spec.LaneCount))
            {
                Assert.That(spec.Buttons.Select(b => b.Action), Has.Member(InputActions.Pause));
                foreach (var button in spec.Buttons)
                {
                    Assert.That(controls.Actions.FindAction(InputActions.MapName + "/" + button.Action), Is.Not.Null, button.Id);
                }
            }
        }

        [Test]
        public void TheSampleSongsAreTheirOwn()
        {
            var songs = DemoSceneBuilder.LoadContent().Songs;

            Assert.That(songs.Songs.Select(s => s.Id), Is.EqualTo(SongIds));
            Assert.That(songs.Songs.Select(s => s.ChartId), Is.EqualTo(ChartIds));
            Assert.That(songs.Contains(SongCatalog.DemoId), Is.False);
            Assert.That(songs.Find("drive").Difficulty, Is.EqualTo(3));
            Assert.That(songs.Find("warmup").NameKey, Is.EqualTo("rhythm.demo.song.warmup"));
        }

        [Test]
        public void EverySampleSongHasItsOwnChart()
        {
            var content = DemoSceneBuilder.LoadContent();

            var charts = DemoSceneBuilder.LoadCharts(content);

            Assert.That(charts.Select(c => c.Id), Is.EqualTo(ChartIds));
            foreach (var song in content.Songs.Songs)
            {
                var problems = new List<string>();
                var game = ChartFiles.NewGame(content.Spec, song, charts, problems, DemoSceneBuilder.ResourcesFolder);
                Assert.That(problems, Is.Empty, song.Id);
                Assert.That(game, Is.Not.Null, song.Id);
            }
        }

        [Test]
        public void TheWarmupIsInThreeAndTheDriveSpeedsUp()
        {
            var content = DemoSceneBuilder.LoadContent();
            var charts = DemoSceneBuilder.LoadCharts(content);

            var warmup = NewGame(content, charts, "warmup").Chart;
            var drive = NewGame(content, charts, "drive").Chart;

            Assert.That(warmup.Tempo.BeatsPerBarAt(0.0), Is.EqualTo(3));
            Assert.That(warmup.Notes, Has.Count.EqualTo(25));
            Assert.That(drive.Tempo.OffsetSeconds, Is.EqualTo(0.25));
            Assert.That(drive.Tempo.BpmAt(0.0), Is.EqualTo(160.0));
            Assert.That(drive.Tempo.BpmAt(36.0), Is.EqualTo(200.0));
            Assert.That(drive.Notes, Has.Count.EqualTo(43));
        }

        [TestCase("warmup")]
        [TestCase("drive")]
        public void PlayingEverySampleNoteOnTimeClears(string songId)
        {
            var content = DemoSceneBuilder.LoadContent();
            var game = NewGame(content, DemoSceneBuilder.LoadCharts(content), songId);

            var events = new List<(double Beat, int Lane, bool Press)>();
            foreach (var note in game.Chart.Notes)
            {
                events.Add((note.Beat, note.Lane, true));
                if (note.IsHold)
                {
                    events.Add((note.EndBeat, note.Lane, false));
                }
            }

            foreach (var e in events.OrderBy(x => x.Beat).ThenBy(x => x.Press ? 1 : 0))
            {
                if (e.Press)
                {
                    game.Press(e.Lane, e.Beat);
                }
                else
                {
                    game.Release(e.Lane, e.Beat);
                }
            }

            Assert.That(game.Misses, Is.Zero);
            Assert.That(game.CountOf("just"), Is.EqualTo(game.JudgmentCount));
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Won));
        }

        [Test]
        public void TheSampleInputActionsDriveTheKitControls()
        {
            var spec = DemoSceneBuilder.LoadContent().Spec;
            using (var controls = Controls.Load(DemoSceneBuilder.LoadFiles()[ResourcePaths.InputActionsFile].text, spec.LaneCount))
            {
                Assert.That(controls.Actions.name, Is.EqualTo("RhythmDemoInput"));
                Assert.That(controls.Lane(0).bindings.Select(b => b.path), Has.Member("<Keyboard>/s"));
                Assert.That(controls.Lane(1).bindings.Select(b => b.path), Has.Member("<Keyboard>/d"));
                Assert.That(controls.Lane(2).bindings.Select(b => b.path), Has.Member("<Keyboard>/k"));
                Assert.That(controls.Lane(3).bindings.Select(b => b.path), Has.Member("<Keyboard>/l"));
                Assert.That(controls.Pause.bindings.Select(b => b.path), Is.EquivalentTo(new[] { "<Keyboard>/escape", "<Gamepad>/start" }));
            }
        }

        private static Game NewGame(Content content, IReadOnlyList<LookEntry<TextAsset>> charts, string songId)
        {
            var problems = new List<string>();
            var game = ChartFiles.NewGame(content.Spec, content.Songs.Find(songId), charts, problems, DemoSceneBuilder.ResourcesFolder);
            Assert.That(problems, Is.Empty);
            return game;
        }
    }
}
