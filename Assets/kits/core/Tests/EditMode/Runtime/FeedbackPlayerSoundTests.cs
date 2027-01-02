using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class FeedbackPlayerSoundTests
    {
        private static readonly string[] _hitClips = { "hit.a", "hit.b" };

        private VolumeSettings _volumeBefore;
        private GameObject _host;
        private FeedbackPlayer _feedback;
        private SoundPlayer _sounds;
        private SoundCatalog _catalog;
        private AudioClip _hitA;
        private AudioClip _hitB;
        private double _now;

        [SetUp]
        public void SetUp()
        {
            _volumeBefore = AppliedVolumeSettings.Current;
            AppliedVolumeSettings.Apply(VolumeSettings.Default.WithVolume(VolumeChannel.Effects, 100));

            _hitA = AudioClip.Create("hit.a", 44100, 1, 44100, false);
            _hitB = AudioClip.Create("hit.b", 44100, 1, 44100, false);
            _catalog = ScriptableObject.CreateInstance<SoundCatalog>();
            _catalog.Clips = new[]
            {
                new LookEntry<AudioClip>("hit.a", _hitA),
                new LookEntry<AudioClip>("hit.b", _hitB),
            };

            _now = 0.0;
            _host = new GameObject("FeedbackPlayerSoundTests");
            _sounds = _host.AddComponent<SoundPlayer>();
            _sounds.Catalog = _catalog;
            _sounds.Clock = () => _now;
            _sounds.Random = () => 0.0;
            _sounds.Use(new SoundSpec(8, new[] { new SoundEntry("hit", _hitClips, maxVoices: 2, minIntervalSeconds: 0.05f) }));

            _feedback = _host.AddComponent<FeedbackPlayer>();
            _feedback.Sounds = _sounds;
            _feedback.Use(new FeedbackSpec(new[]
            {
                new FeedbackEntry("hit", sound: "hit"),
                new FeedbackEntry("step"),
            }));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_hitA);
            Object.DestroyImmediate(_hitB);
            AppliedVolumeSettings.Apply(_volumeBefore);
        }

        [Test]
        public void TheFeedbackSoundPlaysThroughTheSoundPlayer()
        {
            Assert.That(_feedback.Play("hit"), Is.True);

            Assert.That(_sounds.ActiveVoices, Is.EqualTo(1));
            Assert.That(_sounds.SourceOf(_sounds.LastPlay.Voice).clip, Is.SameAs(_hitA));
        }

        [Test]
        public void RepeatedFeedbackAlternatesTheClipsWithinTheLimits()
        {
            _feedback.Play("hit");
            var first = _sounds.SourceOf(_sounds.LastPlay.Voice).clip;
            _now += 0.02;
            _feedback.Play("hit");
            Assert.That(_sounds.ActiveVoices, Is.EqualTo(1), "a press faster than the interval adds no sound");

            _now += 0.1;
            _feedback.Play("hit");
            var second = _sounds.SourceOf(_sounds.LastPlay.Voice).clip;
            _now += 0.1;
            _feedback.Play("hit");

            Assert.That(first, Is.SameAs(_hitA));
            Assert.That(second, Is.SameAs(_hitB));
            Assert.That(_sounds.ActiveVoices, Is.EqualTo(2), "the sounds do not pile up past the row limit");
        }

        [Test]
        public void AFeedbackWithoutASoundPlaysNone()
        {
            _feedback.Play("step");

            Assert.That(_sounds.ActiveVoices, Is.Zero);
        }

        [Test]
        public void WithoutASoundPlayerTheRestStillPlaysAndItWarnsOnce()
        {
            _feedback.Sounds = null;
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Feedback\] 'FeedbackPlayerSoundTests' has no SoundPlayer; sounds are not played$"));

            Assert.That(_feedback.Play("hit"), Is.True);
            Assert.That(_feedback.Play("hit"), Is.True);

            Assert.That(_sounds.ActiveVoices, Is.Zero);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
