using System;
using System.Linq;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    // Edit Mode では Update が走らないので、Tick を直接呼び、時刻と乱数は渡した値で決める。
    public sealed class SoundPlayerTests
    {
        private static readonly string[] _hitClips = { "hit.a", "hit.b" };

        private VolumeSettings _volumeBefore;
        private GameObject _host;
        private SoundPlayer _player;
        private SoundCatalog _catalog;
        private AudioClip _hitA;
        private AudioClip _hitB;
        private AudioClip _coin;
        private double _now;

        [SetUp]
        public void SetUp()
        {
            _volumeBefore = AppliedVolumeSettings.Current;
            AppliedVolumeSettings.Apply(VolumeSettings.Default.WithVolume(VolumeChannel.Effects, 100));

            _hitA = AudioClip.Create("hit.a", 44100, 1, 44100, false);
            _hitB = AudioClip.Create("hit.b", 44100, 1, 44100, false);
            _coin = AudioClip.Create("coin", 22050, 1, 44100, false);
            _catalog = ScriptableObject.CreateInstance<SoundCatalog>();
            _catalog.Clips = new[]
            {
                new LookEntry<AudioClip>("hit.a", _hitA),
                new LookEntry<AudioClip>("hit.b", _hitB),
                new LookEntry<AudioClip>("coin", _coin),
            };

            _now = 100.0;
            _host = new GameObject("SoundPlayerTests");
            _player = _host.AddComponent<SoundPlayer>();
            _player.Catalog = _catalog;
            _player.Clock = () => _now;
            _player.Random = () => 0.0;
            _player.Use(new SoundSpec(8, new[]
            {
                new SoundEntry("hit", _hitClips, volume: 0.8f, maxVoices: 2, minIntervalSeconds: 0.05f),
                new SoundEntry("mute", Array.Empty<string>()),
                new SoundEntry("gone", new[] { "nowhere" }),
            }));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_hitA);
            Object.DestroyImmediate(_hitB);
            Object.DestroyImmediate(_coin);
            AppliedVolumeSettings.Apply(_volumeBefore);
        }

        [Test]
        public void TwoClipsTakeTurns()
        {
            var played = new AudioClip[4];
            for (var i = 0; i < played.Length; i++)
            {
                Assert.That(_player.Play("hit"), Is.True);
                played[i] = PlayedSource().clip;
                _now += 0.1;
            }

            Assert.That(played, Is.EqualTo(new[] { _hitA, _hitB, _hitA, _hitB }));
        }

        [Test]
        public void PlayingFasterThanTheIntervalAddsNothing()
        {
            Assert.That(_player.Play("hit"), Is.True);
            _now += 0.02;

            Assert.That(_player.Play("hit"), Is.False);
            Assert.That(_player.LastPlay.Outcome, Is.EqualTo(SoundOutcome.TooSoon));
            Assert.That(_player.ActiveVoices, Is.EqualTo(1));
        }

        [Test]
        public void TheRowLimitStopsTheOldestAndReusesItsSource()
        {
            _player.Play("hit");
            var first = _player.LastPlay.Voice;
            _now += 0.1;
            _player.Play("hit");
            _now += 0.1;
            _player.Play("hit");

            Assert.That(_player.LastPlay.StoppedVoice, Is.EqualTo(first));
            Assert.That(_player.SourceOf(first), Is.Null);
            Assert.That(_player.ActiveVoices, Is.EqualTo(2));
            Assert.That(_host.GetComponentsInChildren<AudioSource>(true), Has.Length.EqualTo(2), "the stopped source is used again");
        }

        [Test]
        public void TheVolumeFollowsTheEffectsSetting()
        {
            AppliedVolumeSettings.Apply(VolumeSettings.Default.WithVolume(VolumeChannel.Effects, 50));

            _player.Play("hit");
            var source = PlayedSource();

            Assert.That(source.volume, Is.EqualTo(0.4f).Within(1e-5f));

            AppliedVolumeSettings.Apply(VolumeSettings.Default.WithVolume(VolumeChannel.Effects, 0));
            _player.Tick();

            Assert.That(source.volume, Is.Zero, "lowering the setting quiets a sound already playing");
        }

        [Test]
        public void PlayIs2DAndPlayAtAPositionIs3D()
        {
            var position = new Vector3(3f, 1f, -2f);

            _player.Play("hit");
            var flat = PlayedSource();
            _now += 0.1;
            _player.Play("coin", position);
            var placed = PlayedSource();

            Assert.That(flat.spatialBlend, Is.Zero);
            Assert.That(placed.spatialBlend, Is.EqualTo(1f));
            Assert.That(placed.transform.position, Is.EqualTo(position));
            Assert.That(placed.minDistance, Is.EqualTo(SoundPlayer.DefaultMinDistance));
            Assert.That(placed.maxDistance, Is.EqualTo(SoundPlayer.DefaultMaxDistance));
        }

        [Test]
        public void AKeyWithNoRowPlaysTheCatalogClipWithTheDefaults()
        {
            Assert.That(_player.Play("coin"), Is.True);

            var source = PlayedSource();
            Assert.That(source.clip, Is.SameAs(_coin));
            Assert.That(source.volume, Is.EqualTo(1f));
            Assert.That(source.pitch, Is.EqualTo(1f));
        }

        [Test]
        public void ARowWithoutClipsIsQuiet()
        {
            Assert.That(_player.Play("mute"), Is.False);
            Assert.That(_player.Play("gone"), Is.False);

            Assert.That(_player.LastPlay.Outcome, Is.EqualTo(SoundOutcome.NoClip));
            Assert.That(_player.ActiveVoices, Is.Zero);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AnUnknownKeyWarnsOncePerKey()
        {
            LogAssert.Expect(LogType.Warning, "[Sound] unknown key 'missing'; add it to the sounds of the sound data or a clip with that id to the SoundCatalog");
            LogAssert.Expect(LogType.Warning, "[Sound] unknown key 'other'; add it to the sounds of the sound data or a clip with that id to the SoundCatalog");

            Assert.That(_player.Play("missing"), Is.False);
            Assert.That(_player.Play(" missing "), Is.False);
            Assert.That(_player.Play("other"), Is.False);

            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AFinishedSoundGivesBackItsSource()
        {
            _player.Play("coin");
            var voice = _player.LastPlay.Voice;
            var source = PlayedSource();

            _now += 0.4;
            _player.Tick();
            Assert.That(_player.ActiveVoices, Is.EqualTo(1));

            _now += 0.2;
            _player.Tick();
            Assert.That(_player.ActiveVoices, Is.Zero);
            Assert.That(_player.SourceOf(voice), Is.Null);
            Assert.That(source.clip, Is.Null);
        }

        [Test]
        public void StopAllStopsEverySound()
        {
            _player.Play("hit");
            _player.Play("coin");

            _player.StopAll();

            Assert.That(_player.ActiveVoices, Is.Zero);
            Assert.That(_host.GetComponentsInChildren<AudioSource>(true).All(s => s.clip == null), Is.True);
        }

        [Test]
        public void NewDataStopsTheSoundsAndWarnsAboutUnknownKeysAgain()
        {
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Sound\] unknown key 'missing'"));
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Sound\] unknown key 'missing'"));

            _player.Play("missing");
            _player.Play("hit");
            _player.Use(new SoundSpec(2));
            _player.Play("missing");

            Assert.That(_player.ActiveVoices, Is.Zero);
            Assert.That(_player.Spec.MaxVoices, Is.EqualTo(2));
        }

        [Test]
        public void ReadingBrokenDataLogsTheItemAndKeepsNoRow()
        {
            LogAssert.Expect(LogType.Error, new Regex(@"^\[Sound\] .*sounds\[0\]\.volume.*; playing the catalog clips with the default values$", RegexOptions.Singleline));

            var spec = SoundPlayer.ReadSpec("{\"sounds\": [{\"key\": \"hit\", \"volume\": 3}]}", "sounds.json");

            Assert.That(spec, Is.SameAs(SoundSpec.Default));
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => _player.Use(null));
            Assert.Throws<ArgumentNullException>(() => _player.Clock = null);
        }

        private AudioSource PlayedSource()
        {
            var source = _player.SourceOf(_player.LastPlay.Voice);
            Assert.That(source, Is.Not.Null);
            return source;
        }
    }
}
