using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Rhythm.Runtime;
using UnityEngine;
using static Rhythm.Tests.TestCharts;
using Object = UnityEngine.Object;

namespace Rhythm.Tests
{
    public sealed class SoundsTests
    {
        private const string _songAudioId = "song.demo";

        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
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
        public void AnEmptySongMakesAClickTrackFromTheChartTempo()
        {
            var chart = ChartOf(Tap("a", 0, 4.0), Hold("b", 1, 6.0, 2.0));

            var clip = Track(new Sounds().SongOrClicks(_songAudioId, chart, out var made));

            Assert.That(made, Is.True);
            Assert.That(clip, Is.Not.Null);
            Assert.That(clip.name, Is.EqualTo(ClickTrack.ClipName));
            Assert.That(clip.channels, Is.EqualTo(1));
            Assert.That(clip.frequency, Is.EqualTo(ClickTrack.DefaultSampleRate));

            // 最後のノーツは拍 8 で終わり、そこから 4 拍 (1 小節) 足した拍 12 のクリックまで鳴らす。
            var expectedSeconds = (12 * SecondsPerBeat) + ClickTrack.ClickSeconds;
            Assert.That(clip.length, Is.EqualTo(expectedSeconds).Within(1.0 / ClickTrack.DefaultSampleRate * 2));

            var samples = Samples(clip);
            for (var beat = 0; beat <= 12; beat++)
            {
                Assert.That(Peak(samples, ClickTrack.ClickStart(chart.Tempo, beat), ClickTrack.ClickSeconds), Is.GreaterThan(0.1f), "a click on beat " + beat);
            }

            for (var beat = 0; beat < 12; beat++)
            {
                Assert.That(Peak(samples, ClickTrack.ClickStart(chart.Tempo, beat + 0.5), 0.05f), Is.Zero, "silence between beats " + beat + " and " + (beat + 1));
            }
        }

        [Test]
        public void TheFirstBeatOfEachBarIsLouder()
        {
            var clip = Track(ClickTrack.Build(Tempo, 8.0));
            var samples = Samples(clip);

            Assert.That(ClickTrack.IsBarStart(Tempo, 0.0), Is.True);
            Assert.That(ClickTrack.IsBarStart(Tempo, 1.0), Is.False);
            Assert.That(ClickTrack.IsBarStart(Tempo, 4.0), Is.True);
            Assert.That(Peak(samples, ClickTrack.ClickStart(Tempo, 0.0), ClickTrack.ClickSeconds), Is.GreaterThan(ClickTrack.BeatAmplitude));
            Assert.That(Peak(samples, ClickTrack.ClickStart(Tempo, 1.0), ClickTrack.ClickSeconds), Is.LessThanOrEqualTo(ClickTrack.BeatAmplitude));
        }

        [Test]
        public void ClicksFollowTheTempoMapOffsetAndChanges()
        {
            var tempo = new TempoMap(new[] { new TempoChange(0.0, 120.0), new TempoChange(2.0, 60.0) }, 0.25);
            var samples = Samples(Track(ClickTrack.Build(tempo, 4.0)));

            Assert.That(ClickTrack.ClickStart(tempo, 0.0), Is.EqualTo(ClickTrack.DefaultSampleRate / 4));
            Assert.That(ClickTrack.ClickStart(tempo, 3.0), Is.EqualTo((long)(ClickTrack.DefaultSampleRate * 2.25)), "beat 3 is one 60 BPM beat after beat 2 at 1.25 s");
            Assert.That(Peak(samples, 0, 0.2f), Is.Zero, "nothing before beat 0 after the offset");
            Assert.That(Peak(samples, ClickTrack.ClickStart(tempo, 3.0), ClickTrack.ClickSeconds), Is.GreaterThan(0.1f));
            Assert.That(Peak(samples, ClickTrack.ClickStart(tempo, 2.5), 0.05f), Is.Zero);
        }

        [Test]
        public void ASetSongIsUsedAsItIs()
        {
            var song = Track(AudioClip.Create("Song", 441, 1, 44100, false));
            var sounds = new Sounds(songs: new[] { new LookEntry<AudioClip>(_songAudioId, song) });

            Assert.That(sounds.SongOrClicks(_songAudioId, ChartOf(Tap("a", 0, 1.0)), out var made), Is.SameAs(song));
            Assert.That(made, Is.False);
            Assert.That(sounds.Song("song.other"), Is.Null);
        }

        [Test]
        public void JudgeSoundsAreFoundByTierIdAndTheMissHasItsOwn()
        {
            var perfect = Track(AudioClip.Create("Perfect", 441, 1, 44100, false));
            var miss = Track(AudioClip.Create("Miss", 441, 1, 44100, false));
            var sounds = new Sounds(judges: new[] { new LookEntry<AudioClip>(JudgeWindows.DefaultPerfectId, perfect) }, miss: miss);

            Assert.That(sounds.Judge(new JudgeResult(0, JudgeWindows.DefaultPerfectId, 0.0)), Is.SameAs(perfect));
            Assert.That(sounds.Judge(new JudgeResult(1, JudgeWindows.DefaultGreatId, 0.05)), Is.Null, "an empty tier stays silent");
            Assert.That(sounds.Judge(JudgeResult.Miss(0.2)), Is.SameAs(miss));
            Assert.That(new Sounds().Judge(JudgeResult.Miss(0.2)), Is.Null);
        }

        [Test]
        public void CuesPlayTheHitOnAPressAndTheJudgeSoundOnAJudgment()
        {
            var hit = Track(AudioClip.Create("Hit", 441, 1, 44100, false));
            var perfect = Track(AudioClip.Create("Perfect", 441, 1, 44100, false));
            var miss = Track(AudioClip.Create("Miss", 441, 1, 44100, false));
            var source = Track(new GameObject("Cues")).AddComponent<AudioSource>();
            var game = GameOf(Tap("a", 0, 1.0), Tap("b", 1, 2.0));

            using (var cues = new Cues(source, new Sounds(hit, new[] { new LookEntry<AudioClip>(JudgeWindows.DefaultPerfectId, perfect) }, miss)))
            {
                cues.PlayHit();
                Assert.That(cues.LastPlayed, Is.SameAs(hit));

                cues.Watch(game);
                game.Press(0, 1.0);
                Assert.That(cues.LastPlayed, Is.SameAs(perfect));

                game.Advance(3.0);
                Assert.That(cues.LastPlayed, Is.SameAs(miss));

                cues.Watch(null);
                cues.PlayHit();
                game.Finish(4.0);
                Assert.That(cues.LastPlayed, Is.SameAs(hit), "an unwatched game plays nothing");
            }
        }

        [Test]
        public void EmptyCuesStaySilent()
        {
            var source = Track(new GameObject("Cues")).AddComponent<AudioSource>();
            var game = GameOf(Tap("a", 0, 1.0));
            using (var cues = new Cues(source, null))
            {
                cues.Watch(game);
                cues.PlayHit();
                game.Press(0, 1.0);

                Assert.That(cues.LastPlayed, Is.Null);
            }
        }

        [Test]
        public void RefusesAClickTrackItCannotMake()
        {
            Assert.Throws<ArgumentNullException>(() => ClickTrack.For(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClickTrack.Build(Tempo, -1.0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClickTrack.Build(Tempo, double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClickTrack.Build(Tempo, ClickTrack.MaxSeconds * 4.0), "longer than the limit");
            Assert.Throws<ArgumentNullException>(() => new Sounds().SongOrClicks(_songAudioId, null, out _));
        }

        private static float[] Samples(AudioClip clip)
        {
            var samples = new float[clip.samples * clip.channels];
            clip.GetData(samples, 0);
            return samples;
        }

        private static float Peak(float[] samples, long start, float seconds)
        {
            var peak = 0f;
            var count = (int)Math.Round(seconds * ClickTrack.DefaultSampleRate);
            for (var i = Math.Max(0L, start); i < start + count && i < samples.Length; i++)
            {
                peak = Math.Max(peak, Math.Abs(samples[i]));
            }

            return peak;
        }

        private T Track<T>(T made)
            where T : Object
        {
            _made.Add(made);
            return made;
        }
    }
}
