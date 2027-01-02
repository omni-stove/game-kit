using System.Collections.Generic;
using Adv.Runtime;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Adv.Tests
{
    // 出来事ごとに鳴らすキーを SoundCued と FeedbackCued で拾い、SoundPlayer と FeedbackPlayer が無くても Play と同じ所で鳴らすかを見る。
    public sealed class BootstrapCueTests
    {
        private readonly List<string> _sounds = new List<string>();
        private readonly List<string> _feels = new List<string>();
        private readonly List<string> _warnings = new List<string>();
        private readonly List<Object> _made = new List<Object>();
        private Bootstrap _bootstrap;

        [SetUp]
        public void SetUp()
        {
            _bootstrap = new GameObject("Adv").AddComponent<Bootstrap>();
            _made.Add(_bootstrap.gameObject);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            _made.Add(camera.gameObject);
            _bootstrap.Wire(null, null, camera);
            _bootstrap.SoundCued += _sounds.Add;
            _bootstrap.FeedbackCued += _feels.Add;
            _sounds.Clear();
            _feels.Clear();
            _warnings.Clear();
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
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
        public void AdvancingALineAndObtainingEvidenceCueTheirKeys()
        {
            _bootstrap.Begin(TestNovel.Read());

            _bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(_sounds, Is.Empty, "showing the whole line plays nothing");

            _bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("line.2"));
            Assert.That(_sounds, Is.EqualTo(new[] { SoundKeys.Advance, SoundKeys.Evidence }));
            Assert.That(_feels, Is.Empty, "lines and evidence have no rumble or screen effect");
        }

        [Test]
        public void MovingThroughTheChoicesAndChoosingCueTheCursorAndTheChoice()
        {
            _bootstrap.Begin(TestNovel.Read());
            NextLine();
            NextLine();
            Assert.That(_bootstrap.IsChoosing, Is.True);
            _sounds.Clear();

            _bootstrap.Tick(NovelCommand.Down, 0f);
            Assert.That(_sounds, Is.EqualTo(new[] { SoundKeys.Cursor }));

            _bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(_sounds, Is.EqualTo(new[] { SoundKeys.Cursor, SoundKeys.Choose }));
        }

        [Test]
        public void TheBacklogCursorAndTheSystemMenuCueTheirKeys()
        {
            _bootstrap.UseSaves(new StorySaveSlots(new MemoryStorage(), new StorySaveSlotSpec(3, "cue-slot-")));
            _bootstrap.Begin(TestNovel.Read());
            NextLine();

            _bootstrap.Tick(NovelCommand.Backlog, 0f);
            _sounds.Clear();
            _bootstrap.Tick(NovelCommand.Up, 0f);
            Assert.That(_sounds, Is.EqualTo(new[] { SoundKeys.Cursor }));
            _bootstrap.Tick(NovelCommand.Cancel, 0f);

            _sounds.Clear();
            _bootstrap.Tick(NovelCommand.System, 0f);
            _bootstrap.Tick(NovelCommand.Down, 0f);
            Assert.That(_sounds, Is.EqualTo(new[] { SoundKeys.Choose, SoundKeys.Cursor }));
        }

        [Test]
        public void ExaminingASpotCuesTheCursorAndTheChoice()
        {
            _bootstrap.Begin(TestTrial.Read());
            _sounds.Clear();

            _bootstrap.Tick(NovelCommand.Right, 0f);
            _bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(_sounds, Is.EqualTo(new[] { SoundKeys.Cursor, SoundKeys.Choose }));
        }

        [Test]
        public void PresentingCuesThePresentSoundAndFeelBeforeTheVerdict()
        {
            StartTrial();
            _bootstrap.Tick(NovelCommand.Present, 0f);
            Assert.That(_sounds, Is.EqualTo(new[] { SoundKeys.Choose }), "opening the evidence list");
            _sounds.Clear();

            _bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(_sounds, Is.EqualTo(new[] { SoundKeys.Present, SoundKeys.Wrong }));
            Assert.That(_feels, Is.EqualTo(new[] { FeedbackKeys.Present, FeedbackKeys.Wrong }));
            FinishScript();

            _bootstrap.Tick(NovelCommand.Right, 0f);
            _bootstrap.Tick(NovelCommand.Present, 0f);
            _bootstrap.Tick(NovelCommand.Down, 0f);
            _sounds.Clear();
            _feels.Clear();

            _bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(_sounds, Is.EqualTo(new[] { SoundKeys.Present, SoundKeys.Correct }));
            Assert.That(_feels, Is.EqualTo(new[] { FeedbackKeys.Present, FeedbackKeys.Correct }));
        }

        [Test]
        public void SteppingThroughTheTestimonyCuesTheAdvanceSound()
        {
            StartTrial();
            _sounds.Clear();

            _bootstrap.Tick(NovelCommand.Right, 0f);

            Assert.That(_sounds, Is.EqualTo(new[] { SoundKeys.Advance }));
        }

        [Test]
        public void EveryCuedKeyHasARowInTheKitSoundsAndFeedback()
        {
            var sounds = SoundJson.Parse(Resources.Load<TextAsset>(ResourcePaths.SoundsPath).text, ResourcePaths.SoundsPath);
            foreach (var key in SoundKeys.All)
            {
                Assert.That(sounds.Find(key), Is.Not.Null, key);
            }

            var feedback = FeedbackJson.Parse(Resources.Load<TextAsset>(ResourcePaths.FeedbackPath).text, ResourcePaths.FeedbackPath);
            foreach (var key in FeedbackKeys.All)
            {
                var row = feedback.Find(key);
                Assert.That(row, Is.Not.Null, key);
                Assert.That(row.HasHitStop, Is.False, key + " has no hit stop");
                Assert.That(row.HasSound, Is.False, key + " leaves the sound to sounds.json");
                Assert.That(row.HasRumble, Is.True, key);
                Assert.That(row.Rumble.Value.Low, Is.LessThanOrEqualTo(0.35f), key + " rumbles lightly");
                Assert.That(row.Rumble.Value.High, Is.LessThanOrEqualTo(0.35f), key + " rumbles lightly");
                Assert.That(row.Rumble.Value.Seconds, Is.LessThanOrEqualTo(0.25f), key + " rumbles briefly");
            }

            Assert.That(feedback.Find(FeedbackKeys.Correct).HasScreenEffect, Is.True);
            Assert.That(feedback.Find(FeedbackKeys.Wrong).HasScreenEffect, Is.True);
        }

        [Test]
        public void RepeatedSoundsAreThinnedOutAndCapped()
        {
            var spec = SoundJson.Parse(Resources.Load<TextAsset>(ResourcePaths.SoundsPath).text, ResourcePaths.SoundsPath);
            var model = new SoundModel(spec, 1UL);
            var clips = new LongClips();

            Assert.That(model.Play(SoundKeys.Cursor, 0.0, clips).Outcome, Is.EqualTo(SoundOutcome.Played));
            Assert.That(model.Play(SoundKeys.Cursor, 0.01, clips).Outcome, Is.EqualTo(SoundOutcome.TooSoon), "a cursor sound right after another is dropped");

            model.Play(SoundKeys.Advance, 1.0, clips);
            model.Play(SoundKeys.Advance, 2.0, clips);
            var third = model.Play(SoundKeys.Advance, 3.0, clips);

            Assert.That(third.Outcome, Is.EqualTo(SoundOutcome.Played));
            Assert.That(third.StoppedAnother, Is.True, "the oldest advance sound makes room");
            Assert.That(model.CountOf(SoundKeys.Advance), Is.EqualTo(spec.Find(SoundKeys.Advance).MaxVoices));
        }

        [Test]
        public void WithoutClipsTheSoundsAreSilentAndWarnNothing()
        {
            var player = new GameObject("Sounds").AddComponent<SoundPlayer>();
            _made.Add(player.gameObject);
            var tuning = Resources.Load<TextAsset>(ResourcePaths.SoundsPath);
            player.Use(SoundPlayer.ReadSpec(tuning.text, tuning.name));
            var catalog = ScriptableObject.CreateInstance<SoundCatalog>();
            _made.Add(catalog);
            player.Catalog = catalog;
            _bootstrap.Use(player);
            _bootstrap.Begin(TestNovel.Read());

            NextLine();

            Assert.That(_sounds, Is.EqualTo(new[] { SoundKeys.Advance, SoundKeys.Evidence }));
            Assert.That(player.LastPlay.Key, Is.EqualTo(SoundKeys.Evidence));
            Assert.That(player.LastPlay.Outcome, Is.EqualTo(SoundOutcome.NoClip));
            Assert.That(player.ActiveVoices, Is.Zero);
            Assert.That(_warnings, Is.Empty);
        }

        [Test]
        public void TheMusicFollowsTheTitleThePlayTheGameOverAndTheRetry()
        {
            var music = new GameObject("Music").AddComponent<MusicPlayback>();
            _made.Add(music.gameObject);
            music.CatalogSource = () => null;
            _bootstrap.Use(music);

            _bootstrap.Open(TestTrial.Read());
            Assert.That(music.Cue, Is.EqualTo(MusicCue.Menu), "the title");

            _bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(_bootstrap.Investigation, Is.Not.Null);
            Assert.That(music.Cue, Is.EqualTo(MusicCue.Match), "playing the case");
            Assert.That(music.TargetClip, Is.Null, "without a catalog the music stays silent");

            Examine(1);
            Examine(0);
            _bootstrap.Tick(NovelCommand.Present, 0f);
            _bootstrap.Tick(NovelCommand.Advance, 0f);
            FinishScript();
            _bootstrap.Tick(NovelCommand.Present, 0f);
            _bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(_bootstrap.Confrontation.IsOver, Is.True);
            Assert.That(music.Cue, Is.EqualTo(MusicCue.Defeat), "the game over");

            _bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(music.Cue, Is.EqualTo(MusicCue.Match), "retrying");

            _bootstrap.ShowTitle();
            Assert.That(music.Cue, Is.EqualTo(MusicCue.Menu));
        }

        private void StartTrial()
        {
            _bootstrap.Begin(TestTrial.Read());
            Examine(1);
            Examine(0);
            Assert.That(_bootstrap.Confrontation, Is.Not.Null);
            _sounds.Clear();
            _feels.Clear();
        }

        private void Examine(int spot)
        {
            for (var i = 0; i < 10 && _bootstrap.PointedSpot != spot; i++)
            {
                _bootstrap.Tick(NovelCommand.Right, 0f);
            }

            Assert.That(_bootstrap.PointedSpot, Is.EqualTo(spot));
            _bootstrap.Tick(NovelCommand.Advance, 0f);
            FinishScript();
        }

        private void FinishScript()
        {
            var script = _bootstrap.Script;
            for (var i = 0; i < 20 && script != null && ReferenceEquals(_bootstrap.Script, script); i++)
            {
                _bootstrap.Tick(NovelCommand.Advance, 0f);
            }
        }

        private void NextLine()
        {
            var runner = _bootstrap.Novel.Runner;
            var index = runner.Index;
            for (var i = 0; i < 3 && _bootstrap.Novel != null && ReferenceEquals(_bootstrap.Novel.Runner, runner) && runner.Index == index; i++)
            {
                _bootstrap.Tick(NovelCommand.Advance, 0f);
            }
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Warning && condition.StartsWith(SoundPlayer.LogTag, System.StringComparison.Ordinal))
            {
                _warnings.Add(condition);
            }
        }

        // 間引きと上限だけを見るので、どのクリップも鳴り終わらない長さにする。
        private sealed class LongClips : ISoundClips
        {
            public bool TryGetSeconds(string clipId, out float seconds)
            {
                seconds = 100f;
                return true;
            }
        }
    }
}
