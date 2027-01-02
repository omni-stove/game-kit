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
    // KitHost は先に置いて、機器の有無と Resources を差し替え、テスト用の頭の文字列で設定を読ませる。空のカタログを入れ、どの音もクリップの無いまま鳴らす。
    public sealed class BootstrapTests
    {
        private const string Prefix = "Rhythm.Tests.Bootstrap";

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
        private KitHost _host;
        private SoundCatalog _catalog;
        private MemoryStorage _storage;
        private double _dsp;
        private bool _touchscreen;
        private float _timeScaleBefore;
        private IPauseState _pauseBefore;
        private VolumeSettings _volumeBefore;
        private AppliedControlSettingsOptions _controlOptionsBefore;
        private ControlSettings _controlsBefore;

        [SetUp]
        public void SetUp()
        {
            _timeScaleBefore = Time.timeScale;
            _pauseBefore = TimeScaleArbiter.Pause;
            _volumeBefore = AppliedVolumeSettings.Current;
            _controlOptionsBefore = AppliedControlSettings.Options;
            _controlsBefore = AppliedControlSettings.Current;

            _bootstrap = new GameObject("RhythmBootstrapTest").AddComponent<Bootstrap>();
            _made.Add(_bootstrap.gameObject);
            _touchscreen = false;
            _host = _bootstrap.gameObject.AddComponent<KitHost>();
            _host.HasTouchscreen = () => _touchscreen;
            _host.ResourceReader = _ => null;

            // 割り当ての絵柄は機器の入力を聞き続け、Edit Mode では外す OnDestroy が走らないので用意させない。
            _bootstrap.HostParts = Bootstrap.DefaultHostParts & ~KitHostParts.ButtonGlyphs;
            _catalog = ScriptableObject.CreateInstance<SoundCatalog>();
            _made.Add(_catalog);
            _bootstrap.Wire(_catalog);
            var serialized = new SerializedObject(_bootstrap);
            serialized.FindProperty("_settingsKeyPrefix").stringValue = Prefix;
            serialized.ApplyModifiedPropertiesWithoutUndo();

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
            TimeScaleArbiter.Pause = _pauseBefore;
            Time.timeScale = _timeScaleBefore;
            AppliedVolumeSettings.Apply(_volumeBefore);
            AppliedControlSettings.Configure(_controlOptionsBefore);
            AppliedControlSettings.Apply(_controlsBefore);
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
        public void ANewBootstrapHasNoFilesChartsLooksOrCatalogsSet()
        {
            var fresh = new GameObject("RhythmFreshBootstrap").AddComponent<Bootstrap>();
            _made.Add(fresh.gameObject);
            var files = fresh.Files;

            Assert.That(files.Names, Is.EqualTo(ResourcePaths.DataFiles));
            Assert.That(files.Names.Select(name => files[name]), Has.All.Null);
            Assert.That(fresh.Charts, Is.Empty);
            Assert.That(fresh.Look.Note.IsSet || fresh.Look.Lane.IsSet || fresh.Look.JudgeLine.IsSet, Is.False);
            Assert.That(fresh.MusicCatalog, Is.Null);
            Assert.That(fresh.SettingsPrefix, Is.EqualTo(Bootstrap.SettingsKeyPrefix));
            Assert.That(fresh.HostParts, Is.EqualTo(Bootstrap.DefaultHostParts));
            Assert.That(fresh.Host, Is.Null, "the kit host is prepared in Prepare");
            Assert.That(fresh.ResolveInputActions(), Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath)));
            Assert.That(fresh.ResolveTouchControls(), Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.TouchControlsPath)));
        }

        [Test]
        public void TheHitStopAndTheDuckingAreNeverAskedOfTheKitHost()
        {
            _bootstrap.HostParts = KitHostParts.All & ~KitHostParts.ButtonGlyphs;

            Assert.That(_bootstrap.HostParts & Bootstrap.RefusedHostParts, Is.EqualTo(KitHostParts.None));
            Assert.That(_bootstrap.HostParts & KitHostParts.Feedback, Is.EqualTo(KitHostParts.Feedback), "the other parts are kept");

            Prepare();

            Assert.That(_host.Options.Uses(KitHostParts.HitStop), Is.False);
            Assert.That(_host.Options.Uses(KitHostParts.SpeechDucking), Is.False);
            Assert.That(_host.SpeechDucker, Is.Null, "the song the clock plays is never ducked");
        }

        [Test]
        public void PreparingPreparesTheKitHostWithTheKitControlsAndItsOwnPrefix()
        {
            Prepare();

            Assert.That(_bootstrap.Host, Is.SameAs(_host));
            Assert.That(_host.IsPrepared, Is.True);
            Assert.That(_host.Options.KeyPrefix, Is.EqualTo(Prefix));
            Assert.That(_host.Actions, Is.SameAs(_bootstrap.Controls.Actions));
            Assert.That(_host.PauseAction, Is.SameAs(_bootstrap.Controls.Pause));
            Assert.That(_host.PauseMenu.Spec.KeepEnabled, Has.Member(InputActions.PausePath));
            Assert.That(_host.Sounds.Spec, Is.SameAs(_bootstrap.SoundSpec), "the kit's sounds.json is given to the sound player");
            Assert.That(_host.Sounds.Catalog, Is.SameAs(_catalog));
            Assert.That(_host.Feedback.Spec.Find(FeedbackKeys.Won), Is.Not.Null, "the kit's feedback.json is given to the feedback player");
            Assert.That(_host.Feedback.Sounds, Is.SameAs(_host.Sounds));
            Assert.That(_host.TouchControls, Is.Null, "no touch controls without a touchscreen");
            Assert.That(_bootstrap.Clock, Is.Null);
            Assert.That(_bootstrap.transform.Find(Bootstrap.SongName).GetComponent<AudioSource>(), Is.Not.Null);
            Assert.That(_host.Music.Source, Is.Not.SameAs(_bootstrap.transform.Find(Bootstrap.SongName).GetComponent<AudioSource>()), "the menu music never takes the song's source");
        }

        [Test]
        public void ATouchscreenGetsTheKitTouchButtonsForEveryLaneAndThePause()
        {
            _touchscreen = true;

            Prepare();

            var root = _host.TouchControls;
            Assert.That(root, Is.Not.Null);
            var buttons = root.GetComponentsInChildren<TouchButton>(true);
            Assert.That(buttons.Select(b => b.ControlId), Is.EquivalentTo(new[] { "lane0", "lane1", "lane2", "lane3", "pause" }));
        }

        [Test]
        public void TheKitTouchButtonsPressActionsOfTheKitInput()
        {
            var json = Resources.Load<TextAsset>(ResourcePaths.TouchControlsPath);
            Assert.That(json, Is.Not.Null, "Resources/" + ResourcePaths.TouchControlsPath + ".json");
            var spec = TouchControlsJson.Parse(json.text, json.name);
            using (var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text, Spec.DefaultLaneCount))
            {
                Assert.That(spec.Sticks, Is.Empty, "the lanes are buttons, not a stick");
                Assert.That(spec.Buttons.Select(b => b.Action), Is.EquivalentTo(InputActions.Lanes(Spec.DefaultLaneCount).Concat(new[] { InputActions.Pause })));
                foreach (var button in spec.Buttons)
                {
                    Assert.That(controls.Actions.FindAction(InputActions.MapName + "/" + button.Action), Is.Not.Null, button.Id);
                }
            }
        }

        [Test]
        public void TheKitSoundsListEveryKeyAndOnlyTheRepeatedOnesAreThinned()
        {
            var spec = _bootstrap.ReadSounds();

            var keys = new List<string> { SoundKeys.Hit, SoundKeys.Miss, SoundKeys.Won, SoundKeys.Lost };
            keys.AddRange(Spec.Default.Judges.Select(j => SoundKeys.Judge(j.Id)));
            foreach (var key in keys)
            {
                Assert.That(spec.Find(key), Is.Not.Null, key);
            }

            var hit = spec.Find(SoundKeys.Hit);
            Assert.That(hit.MinIntervalSeconds, Is.Zero, "a hit is never thinned so it adds no delay");
            Assert.That(hit.HasVoiceLimit, Is.False);
            Assert.That(hit.Priority, Is.GreaterThan(spec.Find(SoundKeys.Miss).Priority));
            foreach (var key in Spec.Default.Judges.Select(j => SoundKeys.Judge(j.Id)).Concat(new[] { SoundKeys.Miss }))
            {
                var entry = spec.Find(key);
                Assert.That(entry.MinIntervalSeconds, Is.GreaterThan(0f).And.LessThanOrEqualTo(0.1f), key);
                Assert.That(entry.HasVoiceLimit, Is.True, key);
            }
        }

        [Test]
        public void TheKitFeedbackIsOnlyTheEndOfASongWithItsSoundAndNoHitStop()
        {
            var spec = _bootstrap.ReadFeedback();

            Assert.That(spec.Feedbacks.Select(f => f.Key), Is.EquivalentTo(FeedbackKeys.All));
            Assert.That(spec.Feedbacks.Any(f => f.HasHitStop || f.HasScreenEffect), Is.False, "nothing changes the speed of time while the song plays");
            Assert.That(spec.Find(FeedbackKeys.Won).Sound, Is.EqualTo(SoundKeys.Won));
            Assert.That(spec.Find(FeedbackKeys.Lost).Sound, Is.EqualTo(SoundKeys.Lost));
            Assert.That(spec.Feedbacks.Select(f => f.Rumble.Value.Seconds), Has.All.LessThanOrEqualTo(0.3f));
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
            Assert.That(files[ResourcePaths.SoundsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.SoundsPath)));
            Assert.That(files[ResourcePaths.FeedbackFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.FeedbackPath)));
            Assert.That(files[ResourcePaths.TouchControlsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.TouchControlsPath)));
            Assert.That(files.Names.Select(name => files[name]), Has.All.Not.Null, "every kit file is in Resources/Rhythm");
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

        [Test]
        public void EachEventCuesItsOwnSoundKey()
        {
            SaveOffset(0.0);
            Prepare();
            var cued = new List<string>();
            _bootstrap.Cues.Cued += cued.Add;
            _bootstrap.Confirm();
            var chart = _bootstrap.Game.Chart;
            var zero = _startDsp + SongClock.DefaultLeadSeconds;
            // 長押しは終わりまで押したことになり判定の音が鳴るので、叩くだけのノーツを叩く。
            var first = chart.Notes.Where(n => !n.IsHold).OrderBy(n => chart.Tempo.SecondsAt(n.Beat)).First();

            Press(first.Lane, zero + chart.Tempo.SecondsAt(first.Beat));

            Assert.That(cued, Is.SupersetOf(new[] { SoundKeys.Hit, SoundKeys.Judge(JudgeWindows.DefaultPerfectId) }));
            Assert.That(cued.Count(k => k == SoundKeys.Hit), Is.EqualTo(1), "one press cues one hit");
            Assert.That(_host.Sounds.LastPlay.Key, Is.EqualTo(cued.Last()));

            cued.Clear();
            _dsp = zero + chart.Tempo.SecondsAt(chart.EndBeat) + 1.0;
            _bootstrap.Tick();

            Assert.That(cued, Is.Not.Empty.And.All.EqualTo(SoundKeys.Miss), "every passed note cues the miss");
            Assert.That(_bootstrap.Phase, Is.EqualTo(Phase.Results));
            Assert.That(_host.Sounds.LastPlay.Key, Is.EqualTo(SoundKeys.Lost), "the lost feedback plays its sound");
        }

        [Test]
        public void AWinPlaysTheWonFeedbackAndItsSound()
        {
            SaveOffset(0.0);
            _bootstrap.Use(ResourcePaths.NewFiles(), new[] { new LookEntry<TextAsset>("chart.demo", Text("two-notes", TwoNotes)) });

            // 2 つの PERFECT でクリアのゲージに届くよう、始めのゲージを上げる。
            Set("_tuning", Text("near-clear", "{ \"startGauge\": 69 }"));
            Prepare();
            _bootstrap.Confirm();
            var tempo = _bootstrap.Game.Chart.Tempo;
            var zero = _startDsp + SongClock.DefaultLeadSeconds;

            Press(0, zero + tempo.SecondsAt(2.0));
            Press(3, zero + tempo.SecondsAt(3.0));

            Assert.That(_bootstrap.Game.Outcome, Is.EqualTo(Outcome.Won));
            Assert.That(_host.Sounds.LastPlay.Key, Is.EqualTo(SoundKeys.Won));
        }

        [Test]
        public void EveryCuedKeyIsInTheKitSoundsSoAnEmptyCatalogStaysSilentWithoutWarnings()
        {
            SaveOffset(0.0);
            Prepare();

            Assert.That(_bootstrap.Cues.PlayHit(), Is.False, "the catalog has no clip");
            Assert.That(_host.Sounds.LastPlay.Outcome, Is.EqualTo(SoundOutcome.NoClip), "a listed key with no clip is silent, not an unknown key warned about");
            foreach (var judge in Spec.Default.Judges)
            {
                _host.Sounds.Play(SoundKeys.Judge(judge.Id));
                Assert.That(_host.Sounds.LastPlay.Outcome, Is.EqualTo(SoundOutcome.NoClip), judge.Id);
            }

            foreach (var key in new[] { SoundKeys.Hit, SoundKeys.Miss, SoundKeys.Won, SoundKeys.Lost })
            {
                _host.Sounds.Play(key);
                Assert.That(_host.Sounds.LastPlay.Outcome, Is.EqualTo(SoundOutcome.NoClip), key);
            }
        }

        [Test]
        public void TheCatalogClipsAreTheSongAndTheCalibrationClicks()
        {
            var song = AudioClip.Create("demo-song", 44100 * 40, 1, 44100, false);
            var clicks = AudioClip.Create("calibration-clicks", 44100 * 10, 1, 44100, false);
            _made.Add(song);
            _made.Add(clicks);
            _catalog.Clips = new[] { new LookEntry<AudioClip>("song.demo", song), new LookEntry<AudioClip>(SoundKeys.Calibration, clicks) };
            Prepare();

            Assert.That(_bootstrap.SongClip("song.demo"), Is.SameAs(song));
            Assert.That(_bootstrap.SongClip("song.other"), Is.Null);
            Assert.That(_bootstrap.CalibrationClip(), Is.SameAs(clicks));

            _bootstrap.Confirm();
            Assert.That(_bootstrap.Calibration.Clicks, Is.SameAs(clicks));

            SaveOffset(0.0);
            _bootstrap.Choose();
            _bootstrap.Confirm();
            Assert.That(_bootstrap.Clock.Source.clip, Is.SameAs(song));

            _bootstrap.Choose();
            Assert.That(song != null, Is.True, "a clip from the catalog is not destroyed like a made click track");
        }

        [Test]
        public void TheMenuMusicPlaysOnlyWhileChoosing()
        {
            SaveOffset(0.0);
            Prepare();
            Assert.That(_host.Music.Cue, Is.EqualTo(MusicCue.Menu));

            _bootstrap.Confirm();
            Assert.That(_host.Music.Cue, Is.EqualTo(MusicCue.None), "the clock plays the song");
            Assert.That(_host.Music.Source.isPlaying, Is.False);

            _dsp = _startDsp + SongClock.DefaultLeadSeconds + _bootstrap.Game.Chart.Tempo.SecondsAt(_bootstrap.Game.Chart.EndBeat) + 1.0;
            _bootstrap.Tick();
            Assert.That(_bootstrap.Phase, Is.EqualTo(Phase.Results));
            Assert.That(_host.Music.Cue, Is.EqualTo(MusicCue.None), "the song keeps playing through the results");

            _bootstrap.Choose();
            Assert.That(_host.Music.Cue, Is.EqualTo(MusicCue.Menu));
        }

        [Test]
        public void TheMenuMusicStopsWhileTheLatencyIsMeasured()
        {
            Prepare();

            _bootstrap.Confirm();

            Assert.That(_bootstrap.Phase, Is.EqualTo(Phase.Calibrating));
            Assert.That(_host.Music.Cue, Is.EqualTo(MusicCue.None));
        }

        [Test]
        public void PausingInTheMiddleOfAHoldReleasesItSoItIsNotCarriedPastThePause()
        {
            SaveOffset(0.0);
            Prepare();
            _bootstrap.Confirm();
            var game = _bootstrap.Game;
            var chart = game.Chart;
            var zero = _startDsp + SongClock.DefaultLeadSeconds;
            var hold = chart.Notes.First(n => n.IsHold);

            Press(hold.Lane, zero + chart.Tempo.SecondsAt(hold.Beat));
            Assert.That(game.IsHolding(hold.Lane), Is.True);

            _dsp = zero + chart.Tempo.SecondsAt(hold.Beat) + 0.05;
            Assert.That(_host.PauseMenu.Open(), Is.True);

            Assert.That(game.IsHolding(hold.Lane), Is.False, "the hold is let go at the paused position");
        }

        [Test]
        public void PausingStopsTheSongAndClosingRewindsWithoutMissingTheNotesOfThePause()
        {
            SaveOffset(0.0);
            Prepare();
            _bootstrap.Confirm();
            var game = _bootstrap.Game;
            var chart = game.Chart;
            var zero = _startDsp + SongClock.DefaultLeadSeconds;
            _dsp = zero + 5.0;
            _bootstrap.Tick();
            var judged = game.Judgments.Count;
            var beat = game.Beat;

            Assert.That(_host.PauseMenu.Open(), Is.True);

            Assert.That(_bootstrap.IsPaused, Is.True);
            Assert.That(_bootstrap.Clock.State, Is.EqualTo(SongClockState.Paused));
            Assert.That(_lines, Has.Member(Log.Paused(SongCatalog.DemoId, 5.0)));

            // 止めている間に曲の 25 秒まで時間が流れ、レーンも叩かれる。
            _dsp = zero + 25.0;
            Press(1, _dsp);
            Assert.That(game.Judgments, Has.Count.EqualTo(judged), "nothing is judged while paused");
            Assert.That(game.Beat, Is.EqualTo(beat));
            Assert.That(_bootstrap.Controls.Pending, Is.Zero);
            Assert.That(_bootstrap.Clock.AudioSeconds, Is.EqualTo(5.0).Within(1e-9));

            _bootstrap.Controls.Push(2, true, _dsp);
            Assert.That(_host.PauseMenu.Close(), Is.True);

            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(_bootstrap.Controls.Pending, Is.Zero, "a press made during the pause is not carried past it");
            Assert.That(_bootstrap.Clock.State, Is.EqualTo(SongClockState.Playing));
            var from = 5.0 - Spec.DefaultResumeRewindSeconds;
            Assert.That(_bootstrap.Clock.AudioSeconds, Is.EqualTo(from - SongClock.DefaultLeadSeconds).Within(1e-9), "the song plays again from a little before the pause");
            Assert.That(_lines, Has.Member(Log.Resumed(SongCatalog.DemoId, 5.0, from)));

            _bootstrap.Tick();
            Assert.That(game.Judgments, Has.Count.EqualTo(judged), "the notes of the paused time are not missed");
            Assert.That(_bootstrap.Phase, Is.EqualTo(Phase.Playing));

            // 鳴らし直した後も、譜面の拍どおりに叩けばちょうどに当たる。
            var resumedZero = _dsp + SongClock.DefaultLeadSeconds - from;
            var note = NextLoneTap(chart, 5.5);
            Press(note.Lane, resumedZero + chart.Tempo.SecondsAt(note.Beat));

            var head = game.Judgments.Single(j => j.NoteId == note.Id && j.Part == NotePart.Head);
            Assert.That(head.Result.TierId, Is.EqualTo(JudgeWindows.DefaultPerfectId));
            Assert.That(head.Result.OffsetSeconds, Is.EqualTo(0.0).Within(1e-6));
        }

        [Test]
        public void APauseBeforeTheSongSoundsResumesWhereItStopped()
        {
            SaveOffset(0.0);
            Prepare();
            _bootstrap.Confirm();
            _dsp = _startDsp + 0.05;

            _host.PauseMenu.Open();
            _dsp += 10.0;
            _host.PauseMenu.Close();

            Assert.That(_bootstrap.Clock.AudioSeconds, Is.EqualTo(-0.05).Within(1e-9), "the lead is not rewound");
        }

        [Test]
        public void WhileChoosingAPausedBootstrapDoesNotPickSongs()
        {
            Set("_songs", Text("two-songs", TwoSongs));
            Prepare();
            _host.PauseMenu.Open();

            Tap(3);
            Tap(1);

            Assert.That(_bootstrap.Selected.Id, Is.EqualTo("first"));
            Assert.That(_bootstrap.Phase, Is.EqualTo(Phase.Choosing));

            _host.PauseMenu.Close();
            Tap(3);
            Assert.That(_bootstrap.Selected.Id, Is.EqualTo("second"));
        }

        [Test]
        public void ThePauseDoesNotOpenWhileTheLatencyIsMeasured()
        {
            Prepare();
            _bootstrap.Controls.Enable();
            try
            {
                _bootstrap.Confirm();

                Assert.That(_bootstrap.Phase, Is.EqualTo(Phase.Calibrating));
                Assert.That(_bootstrap.Controls.Pause.enabled, Is.False, "the pause button does nothing while measuring");

                // フォーカスを失ったときの自動の一時停止のように、操作を通らずに開かれても閉じて測り続ける。
                _host.PauseMenu.Open();
                _bootstrap.Tick();

                Assert.That(_bootstrap.IsPaused, Is.False);
                Assert.That(Time.timeScale, Is.EqualTo(_timeScaleBefore));
                Assert.That(_bootstrap.Phase, Is.EqualTo(Phase.Calibrating));
                Assert.That(_bootstrap.Calibration.State, Is.EqualTo(CalibrationState.Running));

                _bootstrap.Choose();
                Assert.That(_bootstrap.Controls.Pause.enabled, Is.True);
            }
            finally
            {
                _bootstrap.Controls.Disable();
            }
        }

        [Test]
        public void ChoosingAgainClosesThePauseAndGivesTheTimeBack()
        {
            SaveOffset(0.0);
            Prepare();
            _bootstrap.Confirm();
            _dsp = _startDsp + 3.0;
            _bootstrap.Tick();
            _host.PauseMenu.Open();
            Assert.That(Time.timeScale, Is.Zero);

            _bootstrap.Choose();

            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(_timeScaleBefore));
            Assert.That(_bootstrap.Clock, Is.Null);

            SaveOffset(0.0);
            _bootstrap.Confirm();
            Assert.That(_bootstrap.Clock.State, Is.EqualTo(SongClockState.Playing), "the next song is not left paused");
        }

        [Test]
        public void TheSongFollowsTheMusicVolume()
        {
            Prepare();
            var song = _bootstrap.transform.Find(Bootstrap.SongName).GetComponent<AudioSource>();

            Assert.That(song.volume, Is.EqualTo(AppliedVolumeSettings.LevelFor(song, VolumeChannel.Music)));
        }

        // 同じレーンの前のノーツと十分に離れた、after 秒より後の叩くだけのノーツ。
        private static ChartNote NextLoneTap(Chart chart, double after)
        {
            foreach (var note in chart.Notes.OrderBy(n => chart.Tempo.SecondsAt(n.Beat)))
            {
                var seconds = chart.Tempo.SecondsAt(note.Beat);
                if (seconds <= after || note.IsHold)
                {
                    continue;
                }

                var crowded = chart.Notes.Any(other => other.Lane == note.Lane && other.Id != note.Id
                    && chart.Tempo.SecondsAt(other.Beat) < seconds && chart.Tempo.SecondsAt(other.IsHold ? other.EndBeat : other.Beat) > seconds - 0.3);
                if (!crowded)
                {
                    return note;
                }
            }

            Assert.Fail("the chart has no lone tap after " + after + " seconds");
            return null;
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
