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
    public sealed class AppliedVolumeSettingsTests
    {
        private VolumeSettings _currentBefore;
        private float _listenerBefore;
        private GameObject _host;

        [SetUp]
        public void SetUp()
        {
            _currentBefore = AppliedVolumeSettings.Current;
            _listenerBefore = AudioListener.volume;
            _host = new GameObject("AppliedVolumeSettingsTests");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
            AppliedVolumeSettings.Apply(_currentBefore);
            AudioListener.volume = _listenerBefore;
        }

        [Test]
        public void ChangedIsRaisedOnlyOnAChange()
        {
            var changed = new List<VolumeSettings>();
            AppliedVolumeSettings.Apply(VolumeSettings.Default);
            AppliedVolumeSettings.Changed += changed.Add;
            try
            {
                var settings = VolumeSettings.Default.WithVolume(VolumeChannel.Music, 20);
                AppliedVolumeSettings.Apply(settings);
                AppliedVolumeSettings.Apply(settings);

                Assert.That(changed, Is.EqualTo(new[] { settings }));
                Assert.That(AppliedVolumeSettings.Current, Is.SameAs(settings));
            }
            finally
            {
                AppliedVolumeSettings.Changed -= changed.Add;
            }
        }

        // AudioListener に書くのは VolumeApplier だけにし、二か所が上書きし合わないようにする。
        [Test]
        public void ApplyingLeavesTheAudioListenerToTheVolumeApplier()
        {
            AudioListener.volume = 0.6f;

            AppliedVolumeSettings.Apply(VolumeSettings.Default.WithVolume(VolumeChannel.Master, 20));

            Assert.That(AudioListener.volume, Is.EqualTo(0.6f).Within(1e-6f));
        }

        [Test]
        public void AThrowingHandlerIsLoggedAndTheOthersStillHear()
        {
            var changed = new List<VolumeSettings>();
            Action<VolumeSettings> throwing = _ => throw new InvalidOperationException("boom");
            AppliedVolumeSettings.Apply(VolumeSettings.Default);
            AppliedVolumeSettings.Changed += throwing;
            AppliedVolumeSettings.Changed += changed.Add;
            try
            {
                LogAssert.Expect(LogType.Error, new Regex(@"^\[Audio\] a volume change handler threw: boom"));
                LogAssert.Expect(LogType.Exception, new Regex("boom"));

                AppliedVolumeSettings.Apply(VolumeSettings.Default.WithVolume(VolumeChannel.Effects, 10));

                Assert.That(changed, Has.Count.EqualTo(1));
            }
            finally
            {
                AppliedVolumeSettings.Changed -= throwing;
                AppliedVolumeSettings.Changed -= changed.Add;
            }
        }

        [Test]
        public void LevelForGivesTheChannelLevelToASourceOutsideAMixer()
        {
            var source = _host.AddComponent<AudioSource>();
            AppliedVolumeSettings.Apply(VolumeSettings.Default
                .WithVolume(VolumeChannel.Master, 50)
                .WithVolume(VolumeChannel.Effects, 40)
                .WithMuted(VolumeChannel.Music, true));

            Assert.That(AppliedVolumeSettings.LevelFor(source, VolumeChannel.Effects), Is.EqualTo(0.4f).Within(1e-6f), "the master volume is not multiplied in");
            Assert.That(AppliedVolumeSettings.LevelFor(source, VolumeChannel.Music), Is.Zero);
            Assert.That(AppliedVolumeSettings.LevelFor(null, VolumeChannel.Voice), Is.EqualTo(1f));
        }

        [Test]
        public void LevelForRejectsTheMasterVolume()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => AppliedVolumeSettings.LevelFor(null, VolumeChannel.Master));
        }

        [Test]
        public void TheSinkReadsAndAppliesTheSettingsInEffect()
        {
            var settings = VolumeSettings.Default.WithVolume(VolumeChannel.Music, 55);

            AppliedVolumeSettings.Sink.Apply(settings);

            Assert.That(AppliedVolumeSettings.Sink.Current, Is.SameAs(settings));
            Assert.That(AppliedVolumeSettings.Current, Is.SameAs(settings));
        }

        [Test]
        public void RejectsMissingArguments()
        {
            Assert.Throws<ArgumentNullException>(() => AppliedVolumeSettings.Apply(null));
        }
    }
}
