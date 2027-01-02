using System;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Rhythm.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Rhythm.Tests
{
    public sealed class SoundClipsTests
    {
        private SoundCatalog _catalog;
        private AudioClip _song;
        private AudioClip _other;

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<SoundCatalog>();
            _song = AudioClip.Create("song", 4410, 1, 44100, false);
            _other = AudioClip.Create("other", 4410, 1, 44100, false);
            _catalog.Clips = new[] { new LookEntry<AudioClip>("song.demo", _song), new LookEntry<AudioClip>("take.2", _other) };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_song);
            Object.DestroyImmediate(_other);
        }

        [Test]
        public void AKeyWithoutARowIsTheClipWithTheSameId()
        {
            Assert.That(SoundClips.Find(SoundSpec.Default, _catalog, "song.demo"), Is.SameAs(_song));
            Assert.That(SoundClips.Find(null, _catalog, "song.demo"), Is.SameAs(_song));
        }

        [Test]
        public void ARowPicksTheFirstOfItsClipsThatTheCatalogHas()
        {
            var spec = new SoundSpec(sounds: new[] { new SoundEntry("song.demo", new[] { "take.1", "take.2" }) });

            Assert.That(SoundClips.Find(spec, _catalog, "song.demo"), Is.SameAs(_other));
        }

        [Test]
        public void NothingIsFoundWithoutAClipOrACatalog()
        {
            var spec = new SoundSpec(sounds: new[] { new SoundEntry("calibration", new[] { "clicks" }) });

            Assert.That(SoundClips.Find(spec, _catalog, "calibration"), Is.Null);
            Assert.That(SoundClips.Find(SoundSpec.Default, _catalog, "song.none"), Is.Null);
            Assert.That(SoundClips.Find(SoundSpec.Default, null, "song.demo"), Is.Null);
            Assert.Throws<ArgumentException>(() => SoundClips.Find(SoundSpec.Default, _catalog, " "));
        }
    }
}
