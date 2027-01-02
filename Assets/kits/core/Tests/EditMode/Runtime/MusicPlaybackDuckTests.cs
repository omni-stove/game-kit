using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    // 0.5 まで 1 秒で下げ、2 秒で戻し、最後の声から 0.5 秒は戻さない。メニューの曲は 120 BPM で、4 小節の切れ目は 8 秒ごとに来る。
    public sealed class MusicPlaybackDuckTests
    {
        private const float CatalogVolume = 0.5f;
        private const float Tolerance = 1e-4f;

        private readonly List<Object> _created = new List<Object>();
        private VolumeSettings _appliedBefore;
        private bool _pausedBefore;
        private MusicCatalog _catalog;
        private AudioClip _menu;
        private AudioClip _match;
        private MusicPlayback _playback;
        private double _dsp;

        [SetUp]
        public void SetUp()
        {
            _appliedBefore = AppliedVolumeSettings.Current;
            AppliedVolumeSettings.Apply(VolumeSettings.Default);
            _pausedBefore = AudioListener.pause;
            AudioListener.pause = false;

            _menu = Clip("Menu");
            _match = Clip("Match");
            _catalog = Track(ScriptableObject.CreateInstance<MusicCatalog>());
            _catalog.Menu = _menu;
            _catalog.Match = _match;
            _catalog.Volume = CatalogVolume;
            _catalog.FadeSeconds = 1f;

            _dsp = 100.0;
            _playback = Track(new GameObject("MusicPlaybackDuckTests")).AddComponent<MusicPlayback>();
            _playback.DuckSpec = new MusicDuckSpec(duckedLevel: 0.5f, duckSeconds: 1f, restoreSeconds: 2f, restoreDelaySeconds: 0.5f);
            _playback.DspTime = () => _dsp;
            _playback.PositionOf = _ => 3.0;
            _playback.Catalog = _catalog;
            _playback.Attach();
            _playback.Play(MusicCue.Menu);
            _playback.Tick(0f);
            _playback.Tick(10f);
        }

        [TearDown]
        public void TearDown()
        {
            _playback.Detach();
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
        public void TheMusicPlaysAtFullVolumeUntilADuckIsAsked()
        {
            Assert.That(_playback.DuckLevel, Is.EqualTo(1f));
            Assert.That(_playback.DuckReasonCount, Is.EqualTo(0));
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume).Within(Tolerance));
        }

        [Test]
        public void ADuckLowersTheMusicSmoothlyAndARestoreBringsItBack()
        {
            _playback.Duck("speech");
            Assert.That(_playback.IsDucking("speech"), Is.True);

            _playback.Tick(0.5f);
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume * 0.75f).Within(Tolerance));
            Assert.That(_playback.Level, Is.EqualTo(1f), "the fade level is left alone");

            _playback.Tick(0.5f);
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume * 0.5f).Within(Tolerance));

            Assert.That(_playback.Restore("speech"), Is.True);
            _playback.Tick(0.5f);
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume * 0.5f).Within(Tolerance), "waits the restore delay");
            _playback.Tick(1f);
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume * 0.75f).Within(Tolerance));
            _playback.Tick(1f);
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume).Within(Tolerance));
        }

        [Test]
        public void ATimedDuckRestoresByItself()
        {
            _playback.Duck("speech", 1f);

            _playback.Tick(1f);
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume * 0.5f).Within(Tolerance));
            _playback.Tick(0.5f);
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume * 0.5f).Within(Tolerance));
            Assert.That(_playback.DuckReasonCount, Is.EqualTo(0));
            _playback.Tick(1f);
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume * 0.75f).Within(Tolerance));
        }

        [Test]
        public void OverlappingReasonsHoldTheMusicDownUntilTheLastIsGone()
        {
            _playback.Duck("speech");
            _playback.Duck("cutscene");
            _playback.Tick(1f);

            _playback.Restore("speech");
            _playback.Tick(3f);
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume * 0.5f).Within(Tolerance));

            _playback.Restore("cutscene");
            _playback.Tick(2.5f);
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume).Within(Tolerance));
        }

        [Test]
        public void TheDuckMultipliesTheMusicVolumeSetting()
        {
            _playback.Duck("speech");
            _playback.Tick(1f);

            AppliedVolumeSettings.Apply(VolumeSettings.Default.WithVolume(VolumeChannel.Music, 40));

            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume * 0.4f * 0.5f).Within(Tolerance));
        }

        [Test]
        public void TheDuckLowersAFadeByTheSameAmount()
        {
            _playback.Duck("speech");
            _playback.Tick(1f);
            _playback.Play(MusicCue.Match);

            _playback.Tick(0.5f);

            Assert.That(_playback.Level, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume * 0.5f * 0.5f).Within(Tolerance));
        }

        [Test]
        public void TheDuckLowersBothSidesOfASeamSwitchAndKeepsItsTime()
        {
            _catalog.Timings = new[] { new MusicTiming { Clip = _menu, Bpm = 120f } };
            _playback.Play(MusicCue.Match);
            Assert.That(_playback.SwitchDspTime, Is.EqualTo(105.0).Within(1e-6));

            _playback.Duck("speech");
            Assert.That(_playback.SwitchDspTime, Is.EqualTo(105.0).Within(1e-6));

            _dsp = 104.9;
            _playback.Tick(4.9f);
            Assert.That(_playback.IsSwitchScheduled, Is.True);
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume * 0.5f).Within(Tolerance));
            Assert.That(_playback.NextSource.volume, Is.EqualTo(CatalogVolume * 0.5f).Within(Tolerance));

            _dsp = 105.0;
            _playback.Tick(0.1f);
            Assert.That(_playback.Source.clip, Is.SameAs(_match));
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume * 0.5f).Within(Tolerance), "the switch does not jump back to full volume");
        }

        [Test]
        public void TheDuckLowersBothSongsOfAMix()
        {
            _catalog.Timings = new[] { new MusicTiming { Clip = _menu, Bpm = 120f }, new MusicTiming { Clip = _match, Bpm = 125f } };
            _playback.Play(MusicCue.Match);
            var menu = _playback.Source;
            var match = _playback.NextSource;
            var pitch = match.pitch;
            _playback.Duck("speech");

            _dsp = 107.0;
            _playback.Tick(1f);

            Assert.That(_playback.IsMixing, Is.True);
            Assert.That(menu.volume, Is.EqualTo(CatalogVolume * 0.5f).Within(Tolerance));
            Assert.That(match.volume, Is.EqualTo(CatalogVolume * 0.5f * 0.70711f).Within(Tolerance));
            Assert.That(match.pitch, Is.EqualTo(pitch), "the duck does not change the speed of the mix");
            Assert.That(_playback.SwitchDspTime, Is.EqualTo(105.0).Within(1e-6));
        }

        [Test]
        public void TheDuckKeepsCountingThroughAPause()
        {
            AudioListener.pause = true;
            _playback.Duck("speech", 1f);

            _playback.Tick(1.5f);
            _playback.Tick(2f);

            Assert.That(_playback.DuckLevel, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume).Within(Tolerance));
        }

        [Test]
        public void ReplacingTheSpecDropsTheReasons()
        {
            _playback.Duck("speech");

            _playback.DuckSpec = MusicDuckSpec.Default;

            Assert.That(_playback.DuckSpec, Is.SameAs(MusicDuckSpec.Default));
            Assert.That(_playback.IsDucking("speech"), Is.False);
            Assert.Throws<ArgumentNullException>(() => _playback.DuckSpec = null);
        }

        [Test]
        public void ARestoreOfAReasonNeverAskedChangesNothing()
        {
            Assert.That(_playback.Restore("speech"), Is.False);
            Assert.Throws<ArgumentException>(() => _playback.Duck(" "));
            Assert.Throws<ArgumentOutOfRangeException>(() => _playback.Duck("speech", -1f));
        }

        private AudioClip Clip(string clipName)
        {
            return Track(AudioClip.Create("MusicPlaybackDuckTests." + clipName, 32 * 8000, 1, 8000, false));
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}
