using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    // 0.5 まで 1 秒で下げ、2 秒で戻し、最後の声から 0.5 秒は戻さない。文は 1 文字 0.5 秒で、1 秒から 4 秒の間に収める。
    public sealed class MusicSpeechDuckerTests
    {
        private const float CatalogVolume = 0.5f;
        private const float Tolerance = 1e-4f;

        private readonly List<Object> _created = new List<Object>();
        private VolumeSettings _appliedBefore;
        private MusicPlayback _playback;
        private MusicSpeechDucker _ducker;
        private AudioSource _voice;
        private double? _voiceRemaining;

        [SetUp]
        public void SetUp()
        {
            SpeechFeed.ClearSubscribers();
            _appliedBefore = AppliedVolumeSettings.Current;
            AppliedVolumeSettings.Apply(VolumeSettings.Default);

            var catalog = Track(ScriptableObject.CreateInstance<MusicCatalog>());
            catalog.Menu = Track(AudioClip.Create("MusicSpeechDuckerTests.Menu", 441, 1, 44100, false));
            catalog.Volume = CatalogVolume;
            catalog.FadeSeconds = 1f;

            _playback = Track(new GameObject("MusicSpeechDuckerTests.Music")).AddComponent<MusicPlayback>();
            _playback.DuckSpec = new MusicDuckSpec(
                duckedLevel: 0.5f,
                duckSeconds: 1f,
                restoreSeconds: 2f,
                restoreDelaySeconds: 0.5f,
                speechSecondsPerCharacter: 0.5f,
                speechMinSeconds: 1f,
                speechMaxSeconds: 4f);
            _playback.Catalog = catalog;
            _playback.Attach();
            _playback.Play(MusicCue.Menu);
            _playback.Tick(0f);
            _playback.Tick(10f);

            var voiceObject = Track(new GameObject("MusicSpeechDuckerTests.Voice"));
            _voice = voiceObject.AddComponent<AudioSource>();
            _voiceRemaining = null;
            _ducker = voiceObject.AddComponent<MusicSpeechDucker>();
            _ducker.Playback = _playback;
            _ducker.VoiceSources = new[] { _voice };
            _ducker.RemainingOf = _ => _voiceRemaining;
            _ducker.Attach();
        }

        [TearDown]
        public void TearDown()
        {
            _ducker.Detach();
            _playback.Detach();
            SpeechFeed.ClearSubscribers();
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
        public void ALineWithoutAVoiceDucksForTheTimeItsTextTakes()
        {
            SpeechFeed.Say("alpha", "abcd");
            Assert.That(_ducker.HasPendingSpeech, Is.True);

            _ducker.Tick();
            Assert.That(_ducker.HasPendingSpeech, Is.False);
            Assert.That(_playback.IsDucking(MusicSpeechDucker.DefaultReason), Is.True);

            _playback.Tick(1f);
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume * 0.5f).Within(Tolerance));
            _playback.Tick(1.5f);
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume * 0.5f).Within(Tolerance), "2 s of text and 0.5 s of delay");
            _playback.Tick(1f);
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume * 0.75f).Within(Tolerance));
            _playback.Tick(1f);
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume).Within(Tolerance));
        }

        [Test]
        public void APlayingVoiceDucksForWhatIsLeftOfIt()
        {
            _voiceRemaining = 3.0;

            SpeechFeed.Say("alpha", "a");
            _ducker.Tick();

            _playback.Tick(3.5f);
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume * 0.5f).Within(Tolerance));
            _playback.Tick(1f);
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume * 0.75f).Within(Tolerance));
        }

        [Test]
        public void LinesSaidOneAfterAnotherKeepTheMusicDown()
        {
            SpeechFeed.Say("alpha", "ab");
            _ducker.Tick();
            _playback.Tick(1.2f);
            Assert.That(_playback.DuckLevel, Is.EqualTo(0.5f).Within(1e-5f));

            SpeechFeed.Say("alpha", "ab");
            _ducker.Tick();
            _playback.Tick(1.5f);

            Assert.That(_playback.DuckLevel, Is.EqualTo(0.5f).Within(1e-5f), "it never came back up in between");
            _playback.Tick(1f);
            Assert.That(_playback.DuckLevel, Is.EqualTo(0.75f).Within(1e-5f));
        }

        [Test]
        public void LinesSaidInOneFrameDuckForTheLongest()
        {
            SpeechFeed.Say("alpha", "abcdef");
            SpeechFeed.Say("bravo", "ab");
            _ducker.Tick();

            _playback.Tick(3.5f);
            Assert.That(_playback.DuckLevel, Is.EqualTo(0.5f).Within(1e-5f));
            _playback.Tick(1f);
            Assert.That(_playback.DuckLevel, Is.EqualTo(0.75f).Within(1e-5f));
        }

        [Test]
        public void NothingIsAskedUntilALineIsSaid()
        {
            _ducker.Tick();
            _playback.Tick(1f);

            Assert.That(_playback.DuckReasonCount, Is.EqualTo(0));
            Assert.That(_playback.Source.volume, Is.EqualTo(CatalogVolume).Within(Tolerance));
        }

        [Test]
        public void TheVoiceVolumeIsLeftAlone()
        {
            _voice.volume = 0.8f;
            _voiceRemaining = 2.0;

            SpeechFeed.Say("alpha", "abc");
            _ducker.Tick();
            _playback.Tick(1f);

            Assert.That(_voice.volume, Is.EqualTo(0.8f));
        }

        [Test]
        public void DetachingTakesBackTheDuckAndStopsListening()
        {
            SpeechFeed.Say("alpha", "abcd");
            _ducker.Tick();

            _ducker.Detach();
            Assert.That(_ducker.IsAttached, Is.False);
            Assert.That(_playback.IsDucking(MusicSpeechDucker.DefaultReason), Is.False);

            SpeechFeed.Say("alpha", "abcd");
            Assert.That(_ducker.HasPendingSpeech, Is.False);
        }

        [Test]
        public void ACustomReasonIsUsedAndABlankOneFallsBackToTheDefault()
        {
            _ducker.Reason = " dialogue ";
            SpeechFeed.Say("alpha", "abcd");
            _ducker.Tick();
            Assert.That(_playback.IsDucking("dialogue"), Is.True);

            _ducker.Reason = "  ";
            Assert.That(_ducker.Reason, Is.EqualTo(MusicSpeechDucker.DefaultReason));
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}
