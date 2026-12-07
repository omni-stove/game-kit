using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class AudioClipOverridesTests
    {
        private GameObject _host;
        private AudioSource _source;
        private AudioClip _clip;
        private AudioClip _other;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("AudioClipOverridesTests");
            _source = _host.AddComponent<AudioSource>();
            _clip = AudioClip.Create("AudioClipOverridesTests.Clip", 441, 1, 44100, false);
            _other = AudioClip.Create("AudioClipOverridesTests.Other", 441, 1, 44100, false);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
            Object.DestroyImmediate(_clip);
            Object.DestroyImmediate(_other);
        }

        [Test]
        public void PlayingASetClipPlaysItOnce()
        {
            Assert.That(new AssetOverride<AudioClip>(_clip).Play(_source), Is.True);
            Assert.That(_source.clip, Is.Null, "a one-shot leaves the looping clip alone");
        }

        [Test]
        public void PlayingAnEmptyClipDoesNothing()
        {
            _source.clip = _other;

            Assert.That(default(AssetOverride<AudioClip>).Play(_source), Is.False);
            Assert.That(_source.clip, Is.SameAs(_other));
        }

        [Test]
        public void PlayingWithNoSourceDoesNothing()
        {
            Assert.That(new AssetOverride<AudioClip>(_clip).Play(null), Is.False);
        }

        [Test]
        public void PlayingADestroyedClipDoesNothing()
        {
            var clip = AudioClip.Create("AudioClipOverridesTests.Gone", 441, 1, 44100, false);
            var slot = new AssetOverride<AudioClip>(clip);
            Object.DestroyImmediate(clip);

            Assert.That(slot.Play(_source), Is.False);
        }

        [Test]
        public void LoopingASetClipPutsItOnTheSourceAndLoops()
        {
            _source.loop = false;

            Assert.That(new AssetOverride<AudioClip>(_clip).Loop(_source), Is.True);
            Assert.That(_source.clip, Is.SameAs(_clip));
            Assert.That(_source.loop, Is.True);
        }

        [Test]
        public void LoopingAnotherClipReplacesTheFirst()
        {
            new AssetOverride<AudioClip>(_clip).Loop(_source);

            Assert.That(new AssetOverride<AudioClip>(_other).Loop(_source), Is.True);
            Assert.That(_source.clip, Is.SameAs(_other));
        }

        [Test]
        public void LoopingAnEmptyClipStopsAndClearsTheSource()
        {
            new AssetOverride<AudioClip>(_clip).Loop(_source);

            Assert.That(default(AssetOverride<AudioClip>).Loop(_source), Is.False);
            Assert.That(_source.clip, Is.Null);
            Assert.That(_source.isPlaying, Is.False);
        }

        [Test]
        public void LoopingWithNoSourceDoesNothing()
        {
            Assert.That(new AssetOverride<AudioClip>(_clip).Loop(null), Is.False);
        }

        [Test]
        public void TheHelpersAreExtensionsOfTheAudioClipOverride()
        {
            foreach (var name in new[] { nameof(AudioClipOverrides.Play), nameof(AudioClipOverrides.Loop) })
            {
                var method = typeof(AudioClipOverrides).GetMethod(name);
                Assert.That(method.IsDefined(typeof(System.Runtime.CompilerServices.ExtensionAttribute), false), Is.True, name);
                Assert.That(method.GetParameters()[0].ParameterType, Is.EqualTo(typeof(AssetOverride<AudioClip>)), name);
                Assert.That(method.GetParameters()[1].ParameterType, Is.EqualTo(typeof(AudioSource)), name);
            }
        }
    }
}
