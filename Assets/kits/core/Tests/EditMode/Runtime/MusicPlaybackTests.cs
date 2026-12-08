using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    // Edit Mode では Update が回らないので、時間は Tick で進める。
    public sealed class MusicPlaybackTests
    {
        private const float CatalogVolume = 0.5f;

        private readonly List<Object> _created = new List<Object>();
        private VolumeSettings _appliedBefore;
        private MusicCatalog _catalog;
        private AudioClip _menu;
        private AudioClip _match;
        private AudioClip _victory;
        private AudioClip _defeat;
        private AudioClip _end;
        private MusicPlayback _playback;

        [SetUp]
        public void SetUp()
        {
            _appliedBefore = AppliedVolumeSettings.Current;
            AppliedVolumeSettings.Apply(VolumeSettings.Default);

            _menu = Clip("Menu");
            _match = Clip("Match");
            _victory = Clip("Victory");
            _defeat = Clip("Defeat");
            _end = Clip("End");
            _catalog = Track(ScriptableObject.CreateInstance<MusicCatalog>());
            _catalog.name = "MusicPlaybackTests";
            _catalog.Menu = _menu;
            _catalog.Match = _match;
            _catalog.Victory = _victory;
            _catalog.Defeat = _defeat;
            _catalog.MatchEnd = _end;
            _catalog.Volume = CatalogVolume;
            _catalog.FadeSeconds = 1f;

            _playback = Track(new GameObject("MusicPlaybackTests")).AddComponent<MusicPlayback>();
            _playback.Catalog = _catalog;
            _playback.Attach();
        }

        [TearDown]
        public void TearDown()
        {
            _playback.Detach();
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
        public void NothingPlaysUntilACueIsGiven()
        {
            _playback.Tick(1f);

            Assert.That(_playback.Cue, Is.EqualTo(MusicCue.None));
            Assert.That(_playback.TargetClip, Is.Null);
            Assert.That(_playback.Source.clip, Is.Null);
            Assert.That(_playback.Source.volume, Is.EqualTo(0f));
        }

        [Test]
        public void TheMenuCuePlaysTheMenuMusicAndFadesItIn()
        {
            _playback.Play(MusicCue.Menu);

            Assert.That(_playback.Cue, Is.EqualTo(MusicCue.Menu));
            Assert.That(_playback.TargetClip, Is.SameAs(_menu));

            _playback.Tick(0.5f);
            Assert.That(_playback.Source.clip, Is.SameAs(_menu), "nothing was playing, so it starts at once");
            Assert.That(_playback.Source.loop, Is.True);
            Assert.That(_playback.Level, Is.EqualTo(0f));
            Assert.That(_playback.Source.volume, Is.EqualTo(0f));

            _playback.Tick(0.5f);
            Assert.That(_playback.Level, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume * 0.5f).Within(1e-5f));

            _playback.Tick(5f);
            Assert.That(_playback.Level, Is.EqualTo(1f));
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume).Within(1e-5f));
        }

        [Test]
        public void EachCueChangeSwapsTheMusicAfterTheFadeOut()
        {
            PlayUntilSteady(MusicCue.Menu);
            Assert.That(_playback.Source.clip, Is.SameAs(_menu));

            _playback.Play(MusicCue.Match);
            Assert.That(_playback.TargetClip, Is.SameAs(_match));

            _playback.Tick(0.5f);
            Assert.That(_playback.Source.clip, Is.SameAs(_menu), "the menu music fades out first");
            Assert.That(_playback.Level, Is.EqualTo(0.5f).Within(1e-5f));

            _playback.Tick(0.5f);
            Assert.That(_playback.Source.clip, Is.SameAs(_match));
            Assert.That(_playback.Level, Is.EqualTo(0f));

            _playback.Tick(1f);
            Assert.That(_playback.Level, Is.EqualTo(1f));

            _playback.Play(MusicCue.Victory);
            _playback.Tick(1f);
            _playback.Tick(0f);
            Assert.That(_playback.Source.clip, Is.SameAs(_victory));
            Assert.That(_playback.Source.loop, Is.False, "the end music plays once by default");

            _playback.Play(MusicCue.Defeat);
            Assert.That(_playback.TargetClip, Is.SameAs(_defeat));

            _playback.Play(MusicCue.MatchEnd);
            Assert.That(_playback.TargetClip, Is.SameAs(_end));
        }

        [Test]
        public void TheSameCueTwiceKeepsTheFadeGoing()
        {
            _playback.Play(MusicCue.Menu);
            _playback.Tick(0f);
            _playback.Tick(0.5f);

            _playback.Play(MusicCue.Menu);

            Assert.That(_playback.Level, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(_playback.Source.clip, Is.SameAs(_menu));
        }

        // 下げている途中で元の場面に戻ったら、曲を替えずにそこから上げ直す
        [Test]
        public void GoingBackDuringTheFadeOutKeepsTheSameMusic()
        {
            PlayUntilSteady(MusicCue.Menu);

            _playback.Play(MusicCue.Match);
            _playback.Tick(0.75f);
            Assert.That(_playback.Level, Is.EqualTo(0.25f).Within(1e-5f));

            _playback.Play(MusicCue.Menu);
            _playback.Tick(0.25f);

            Assert.That(_playback.Source.clip, Is.SameAs(_menu));
            Assert.That(_playback.Level, Is.EqualTo(0.5f).Within(1e-5f));
        }

        // 勝ちと終わりに同じ曲を入れると曲は替わらないので、くり返すかだけを新しい場面に合わせる
        [Test]
        public void TheSameClipForTwoCuesFollowsTheNewCuesLooping()
        {
            _catalog.Match = _end;
            _catalog.MatchEnd = _end;
            _playback.Catalog = _catalog;
            PlayUntilSteady(MusicCue.Match);
            Assert.That(_playback.Source.loop, Is.True);

            _playback.Play(MusicCue.MatchEnd);

            Assert.That(_playback.Source.clip, Is.SameAs(_end));
            Assert.That(_playback.Source.loop, Is.False);
        }

        [Test]
        public void TheMusicVolumeSettingScalesTheMusicAtOnce()
        {
            PlayUntilSteady(MusicCue.Menu);

            AppliedVolumeSettings.Apply(VolumeSettings.Default.WithVolume(VolumeChannel.Music, 40));
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume * 0.4f).Within(1e-5f));

            AppliedVolumeSettings.Apply(VolumeSettings.Default.WithVolume(VolumeChannel.Music, 0));
            Assert.That(_playback.Source.volume, Is.EqualTo(0f));

            AppliedVolumeSettings.Apply(VolumeSettings.Default.WithMuted(VolumeChannel.Music, true));
            Assert.That(_playback.Source.volume, Is.EqualTo(0f), "a muted music channel is silent");

            AppliedVolumeSettings.Apply(VolumeSettings.Default.WithVolume(VolumeChannel.Effects, 0));
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume).Within(1e-5f), "the effects volume does not touch the music");
        }

        // 全体の音量は VolumeApplier が AudioListener か AudioMixer に掛けるので、曲の音量には二重に掛けない
        [Test]
        public void TheMasterVolumeIsLeftToTheVolumeApplier()
        {
            PlayUntilSteady(MusicCue.Menu);

            AppliedVolumeSettings.Apply(VolumeSettings.Default.WithVolume(VolumeChannel.Master, 50).WithVolume(VolumeChannel.Music, 80));

            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume * 0.8f).Within(1e-5f));
        }

        [Test]
        public void ADetachedPlaybackIgnoresTheSettingsUntilTheNextTick()
        {
            PlayUntilSteady(MusicCue.Menu);
            _playback.Detach();

            AppliedVolumeSettings.Apply(VolumeSettings.Default.WithVolume(VolumeChannel.Music, 40));

            Assert.That(_playback.IsAttached, Is.False);
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume).Within(1e-5f));

            _playback.Tick(0f);
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume * 0.4f).Within(1e-5f));
        }

        [Test]
        public void WithoutAFadeTheMusicSwitchesAtOnce()
        {
            _catalog.FadeSeconds = 0f;
            _playback.Catalog = _catalog;

            _playback.Play(MusicCue.Menu);
            _playback.Tick(0f);
            Assert.That(_playback.Source.clip, Is.SameAs(_menu));
            Assert.That(_playback.Level, Is.EqualTo(1f));

            _playback.Play(MusicCue.Match);
            _playback.Tick(0f);
            Assert.That(_playback.Source.clip, Is.SameAs(_match));
            Assert.That(_playback.Level, Is.EqualTo(1f));
        }

        [Test]
        public void AnEmptySlotFadesOutToSilence()
        {
            _catalog.Match = null;
            PlayUntilSteady(MusicCue.Menu);

            _playback.Play(MusicCue.Match);
            Assert.That(_playback.TargetClip, Is.Null);
            _playback.Tick(1f);
            _playback.Tick(1f);

            Assert.That(_playback.Source.clip, Is.Null);
            Assert.That(_playback.Level, Is.EqualTo(0f));
            Assert.That(_playback.Source.volume, Is.EqualTo(0f));
        }

        [Test]
        public void WithoutACatalogNothingPlays()
        {
            _playback.Catalog = null;

            _playback.Play(MusicCue.Menu);
            _playback.Tick(1f);
            _playback.Tick(1f);

            Assert.That(_playback.TargetClip, Is.Null);
            Assert.That(_playback.Source.clip, Is.Null);
            Assert.That(_playback.Source.volume, Is.EqualTo(0f));
        }

        [Test]
        public void AnUnknownCueIsRejectedWithoutChangingTheMusic()
        {
            PlayUntilSteady(MusicCue.Menu);

            Assert.Throws<ArgumentOutOfRangeException>(() => _playback.Play((MusicCue)99));

            Assert.That(_playback.Cue, Is.EqualTo(MusicCue.Menu));
            Assert.That(_playback.TargetClip, Is.SameAs(_menu));
        }

        [Test]
        public void TheCatalogSourceIsReadOnceAtTheFirstCue()
        {
            var reads = 0;
            _playback.CatalogSource = () =>
            {
                reads++;
                return _catalog;
            };
            Assert.That(reads, Is.Zero, "no cue yet, so nothing is read");

            _playback.Play(MusicCue.Menu);
            _playback.Tick(0f);
            _playback.Play(MusicCue.Match);

            Assert.That(reads, Is.EqualTo(1));
            Assert.That(_playback.Catalog, Is.SameAs(_catalog));
            Assert.That(_playback.TargetClip, Is.SameAs(_match));
        }

        [Test]
        public void ANewCatalogSourceIsReadAgainForTheCurrentCue()
        {
            PlayUntilSteady(MusicCue.Menu);
            var other = Track(ScriptableObject.CreateInstance<MusicCatalog>());
            var otherMenu = Clip("OtherMenu");
            other.Menu = otherMenu;

            _playback.CatalogSource = () => other;

            Assert.That(_playback.Catalog, Is.SameAs(other));
            Assert.That(_playback.TargetClip, Is.SameAs(otherMenu));
        }

        [Test]
        public void ACatalogSourceThatThrowsLeavesTheMusicSilent()
        {
            _playback.CatalogSource = () => throw new InvalidOperationException("broken content");
            LogAssert.Expect(LogType.Error, new Regex(Regex.Escape(MusicPlaybackLog.Tag) + ".*broken content"));
            LogAssert.Expect(LogType.Exception, new Regex("broken content"));

            _playback.Play(MusicCue.Menu);

            Assert.That(_playback.Catalog, Is.Null);
            Assert.That(_playback.TargetClip, Is.Null);
        }

        [Test]
        public void TheCatalogSourceMustNotBeNull()
        {
            Assert.Throws<ArgumentNullException>(() => _playback.CatalogSource = null);
        }

        [Test]
        public void TheSourceIsTwoDimensionalAndKeepsPlayingThroughAPause()
        {
            var source = _playback.Source;

            Assert.That(source.spatialBlend, Is.EqualTo(0f));
            Assert.That(source.playOnAwake, Is.False);
            Assert.That(source.ignoreListenerPause, Is.True);
        }

        [Test]
        public void TheLogLinesNameTheCuesAndTheClip()
        {
            Assert.That(MusicPlaybackLog.CueChanged(MusicCue.Menu, MusicCue.Match, _match), Is.EqualTo("[Music] Menu -> Match: playing 'MusicPlaybackTests.Match'"));
            Assert.That(MusicPlaybackLog.CueChanged(MusicCue.Match, MusicCue.Victory, null), Does.EndWith("silent"));
            Assert.That(MusicPlaybackLog.NoCatalog(), Does.Contain("Resources/Presentation/MusicCatalog"));
            Assert.That(MusicPlaybackLog.UsingCatalog(_catalog), Does.Contain("'MusicPlaybackTests'"));
        }

        private void PlayUntilSteady(MusicCue cue)
        {
            _playback.Play(cue);
            _playback.Tick(0f);
            _playback.Tick(10f);
            Assert.That(_playback.Level, Is.EqualTo(1f));
        }

        private AudioClip Clip(string clipName)
        {
            return Track(AudioClip.Create("MusicPlaybackTests." + clipName, 441, 1, 44100, false));
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}
