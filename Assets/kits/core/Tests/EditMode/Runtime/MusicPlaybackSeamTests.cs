using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    // メニューの曲は 120 BPM の 4 拍子で 32 秒。4 小節の切れ目は 8 秒ごとに来る。
    public sealed class MusicPlaybackSeamTests
    {
        private readonly List<Object> _created = new List<Object>();
        private VolumeSettings _appliedBefore;
        private bool _pausedBefore;
        private MusicCatalog _catalog;
        private AudioClip _menu;
        private AudioClip _match;
        private AudioClip _end;
        private MusicPlayback _playback;
        private double _dsp;
        private double? _position;

        [SetUp]
        public void SetUp()
        {
            _appliedBefore = AppliedVolumeSettings.Current;
            AppliedVolumeSettings.Apply(VolumeSettings.Default);
            _pausedBefore = AudioListener.pause;
            AudioListener.pause = false;

            _menu = Clip("Menu");
            _match = Clip("Match");
            _end = Clip("End");
            _catalog = Track(ScriptableObject.CreateInstance<MusicCatalog>());
            _catalog.Menu = _menu;
            _catalog.Match = _match;
            _catalog.MatchEnd = _end;
            _catalog.Volume = 0.5f;
            _catalog.FadeSeconds = 1f;
            _catalog.Timings = new[] { new MusicTiming { Clip = _menu, Bpm = 120f } };

            _dsp = 100.0;
            _position = 3.0;
            _playback = Track(new GameObject("MusicPlaybackSeamTests")).AddComponent<MusicPlayback>();
            _playback.DspTime = () => _dsp;
            _playback.PositionOf = _ => _position;
            _playback.Catalog = _catalog;
            _playback.Play(MusicCue.Menu);
            _playback.Tick(0f);
            _playback.Tick(10f);
        }

        [TearDown]
        public void TearDown()
        {
            AudioListener.pause = _pausedBefore;
            AppliedVolumeSettings.Apply(_appliedBefore);
            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
        }

        [Test]
        public void TheNextMusicStartsAtTheSeamWithoutAFade()
        {
            _playback.Play(MusicCue.Match);

            Assert.That(_playback.IsSwitchScheduled, Is.True);
            Assert.That(_playback.SwitchDspTime, Is.EqualTo(105.0).Within(1e-6));

            _dsp = 104.9;
            _playback.Tick(4.9f);
            Assert.That(_playback.Source.clip, Is.SameAs(_menu));
            Assert.That(_playback.Source.volume, Is.EqualTo(0.5f).Within(1e-5f), "the music keeps its volume up to the seam");
            Assert.That(_playback.NextSource.clip, Is.SameAs(_match));
            Assert.That(_playback.NextSource.volume, Is.EqualTo(0.5f).Within(1e-5f));

            _dsp = 105.0;
            _playback.Tick(0.1f);
            Assert.That(_playback.IsSwitchScheduled, Is.False);
            Assert.That(_playback.Source.clip, Is.SameAs(_match));
            Assert.That(_playback.Source.volume, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(_playback.NextSource.clip, Is.Null);
        }

        [Test]
        public void GoingBackBeforeTheSeamKeepsTheMusic()
        {
            _playback.Play(MusicCue.Match);
            _playback.Play(MusicCue.Menu);

            Assert.That(_playback.IsSwitchScheduled, Is.False);
            _dsp = 106.0;
            _playback.Tick(6f);
            Assert.That(_playback.Source.clip, Is.SameAs(_menu));
            Assert.That(_playback.Level, Is.EqualTo(1f));
        }

        [Test]
        public void ACueRightAfterTheSeamStartsFromTheNewMusic()
        {
            _playback.Play(MusicCue.Match);
            _dsp = 105.01;

            _playback.Play(MusicCue.Menu);

            Assert.That(_playback.IsSwitchScheduled, Is.False, "the match music has no timing");
            Assert.That(_playback.Source.clip, Is.SameAs(_match));
            Assert.That(_playback.TargetClip, Is.SameAs(_menu));
        }

        [Test]
        public void AnAreaChangeWaitsForTheSeamOfTheAreaMusic()
        {
            _catalog.Areas = new[] { new LookEntry<AudioClip>("area.town", _menu), new LookEntry<AudioClip>("area.cave", _end) };
            _playback.SetArea("area.town");
            _playback.Play(MusicCue.Match);
            Assert.That(_playback.Source.clip, Is.SameAs(_menu));
            Assert.That(_playback.IsSwitchScheduled, Is.False, "the town uses the clip that already plays");

            _playback.SetArea("area.cave");
            Assert.That(_playback.IsSwitchScheduled, Is.True);
            Assert.That(_playback.NextSource.clip, Is.SameAs(_end));

            _dsp = 105.0;
            _playback.Tick(5f);
            Assert.That(_playback.Source.clip, Is.SameAs(_end));

            _playback.SetArea(string.Empty);
            Assert.That(_playback.TargetClip, Is.SameAs(_match));
        }

        [Test]
        public void TheEndMusicDoesNotWaitUnlessTheCatalogSaysSo()
        {
            _playback.Play(MusicCue.Match);
            _playback.Play(MusicCue.Defeat);
            AssertFades();

            _playback.Play(MusicCue.Menu);
            _playback.Tick(10f);
            _catalog.WaitAtMatchEnd = true;
            _playback.Play(MusicCue.Defeat);
            Assert.That(_playback.IsSwitchScheduled, Is.True);
        }

        [Test]
        public void ASeamTooFarAwayFades()
        {
            _catalog.MaxSeamWaitSeconds = 4f;

            _playback.Play(MusicCue.Match);

            AssertFades();
        }

        [Test]
        public void MusicWithoutATimingFades()
        {
            _catalog.Timings = null;

            _playback.Play(MusicCue.Match);

            AssertFades();
        }

        [Test]
        public void MusicThatHasStoppedFades()
        {
            _position = null;

            _playback.Play(MusicCue.Match);

            AssertFades();
        }

        [Test]
        public void ABrokenTimingWarnsAndFades()
        {
            _catalog.Timings = new[] { new MusicTiming { Clip = _menu, Bpm = -1f } };
            LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape(MusicPlaybackLog.Tag) + ".*cannot be used"));

            _playback.Play(MusicCue.Match);

            AssertFades();
        }

        [Test]
        public void APauseBeforeTheSeamTurnsTheSwitchIntoAFade()
        {
            _playback.Play(MusicCue.Match);
            AudioListener.pause = true;

            AssertFades();
        }

        private void AssertFades()
        {
            _playback.Tick(0.5f);
            Assert.That(_playback.IsSwitchScheduled, Is.False);
            Assert.That(_playback.Source.clip, Is.SameAs(_menu));
            Assert.That(_playback.Level, Is.EqualTo(0.5f).Within(1e-5f));
        }

        private AudioClip Clip(string clipName)
        {
            return Track(AudioClip.Create("MusicPlaybackSeamTests." + clipName, 32 * 8000, 1, 8000, false));
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}
