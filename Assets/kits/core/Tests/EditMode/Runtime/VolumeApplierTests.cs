using System;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    // AudioMixer はコードから作れないので、AudioMixer が空のときの適用と、欄の既定値を確かめる。
    public sealed class VolumeApplierTests
    {
        private GameObject _host;
        private VolumeApplier _applier;
        private float _volumeBefore;
        private VolumeSettingsStore _store;
        private VolumeSettings _appliedBefore;
        private ControlSettings _controlsBefore;

        [SetUp]
        public void SetUp()
        {
            _volumeBefore = AudioListener.volume;
            _appliedBefore = AppliedVolumeSettings.Current;
            _controlsBefore = AppliedControlSettings.Current;
            _host = new GameObject("VolumeApplierTests");
            _applier = _host.AddComponent<VolumeApplier>();
            _store = new VolumeSettingsStore("GameKit.Tests.VolumeApplier." + Guid.NewGuid().ToString("N"), VolumeSettings.Default);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
            AppliedVolumeSettings.Apply(_appliedBefore);
            AppliedControlSettings.Apply(_controlsBefore);
            AudioListener.volume = _volumeBefore;
            _store.Delete();
        }

        [Test]
        public void TheParametersDefaultToOneNamePerChannel()
        {
            Assert.That(_applier.ParameterOf(VolumeChannel.Master), Is.EqualTo("MasterVolume"));
            Assert.That(_applier.ParameterOf(VolumeChannel.Effects), Is.EqualTo("EffectsVolume"));
            Assert.That(_applier.ParameterOf(VolumeChannel.Music), Is.EqualTo("MusicVolume"));
            Assert.That(_applier.ParameterOf(VolumeChannel.Voice), Is.EqualTo("VoiceVolume"));
            Assert.That(_applier.Mixer, Is.Null);
            Assert.That(_applier.HasMixer, Is.False);
            Assert.That(_applier.Current, Is.Null);
        }

        [Test]
        public void AParameterCanBeRenamedOrLeftEmpty()
        {
            _applier.SetParameter(VolumeChannel.Music, "BgmLevel");
            _applier.SetParameter(VolumeChannel.Voice, null);

            Assert.That(_applier.ParameterOf(VolumeChannel.Music), Is.EqualTo("BgmLevel"));
            Assert.That(_applier.ParameterOf(VolumeChannel.Voice), Is.Empty);
            Assert.That(_applier.ParameterOf(VolumeChannel.Master), Is.EqualTo("MasterVolume"));
        }

        [Test]
        public void WithoutAMixerTheMasterVolumeGoesToTheAudioListener()
        {
            var settings = VolumeSettings.Default.WithVolume(VolumeChannel.Master, 40);

            _applier.Apply(settings);

            Assert.That(AudioListener.volume, Is.EqualTo(0.4f).Within(1e-6f));
            Assert.That(_applier.Current, Is.SameAs(settings));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void WithoutAMixerAMutedMasterSilencesTheAudioListener()
        {
            _applier.Apply(VolumeSettings.Default.WithVolume(VolumeChannel.Master, 70).WithMuted(VolumeChannel.Master, true));

            Assert.That(AudioListener.volume, Is.EqualTo(0f));

            _applier.Apply(VolumeSettings.Default.WithVolume(VolumeChannel.Master, 70));

            Assert.That(AudioListener.volume, Is.EqualTo(0.7f).Within(1e-6f));
        }

        [Test]
        public void WithoutAMixerTheOtherChannelsLeaveTheAudioListenerAtTheMasterVolume()
        {
            var settings = VolumeSettings.Default
                .WithVolume(VolumeChannel.Master, 90)
                .WithVolume(VolumeChannel.Effects, 10)
                .WithMuted(VolumeChannel.Music, true)
                .WithVolume(VolumeChannel.Voice, 0);

            _applier.Apply(settings);

            Assert.That(AudioListener.volume, Is.EqualTo(0.9f).Within(1e-6f));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ApplySavedLoadsTheStoreAndAppliesIt()
        {
            var saved = VolumeSettings.Default.WithVolume(VolumeChannel.Master, 25);
            _store.Save(saved);

            var applied = _applier.ApplySaved(_store);

            Assert.That(applied, Is.EqualTo(saved));
            Assert.That(_applier.Current, Is.EqualTo(saved));
            Assert.That(AudioListener.volume, Is.EqualTo(0.25f).Within(1e-6f));
        }

        [Test]
        public void ApplyMakesTheSettingsTheOnesInEffect()
        {
            var settings = VolumeSettings.Default.WithVolume(VolumeChannel.Effects, 35);

            _applier.Apply(settings);

            Assert.That(AppliedVolumeSettings.Current, Is.SameAs(settings));
            Assert.That(AppliedVolumeSettings.LevelFor(null, VolumeChannel.Effects), Is.EqualTo(0.35f).Within(1e-6f));
        }

        // 全体の音量は VolumeSettings だけが持つので、感度を変えても入れた音量のまま残る。
        [Test]
        public void TheMasterVolumeStaysWhenTheSensitivityChanges()
        {
            _applier.Apply(VolumeSettings.Default.WithVolume(VolumeChannel.Master, 30));

            AppliedControlSettings.Apply(AppliedControlSettings.Current.With(ControlValue.MouseSensitivity, 250));

            Assert.That(AudioListener.volume, Is.EqualTo(0.3f).Within(1e-6f));
        }

        [Test]
        public void RejectsMissingArguments()
        {
            Assert.Throws<ArgumentNullException>(() => _applier.Apply(null));
            Assert.Throws<ArgumentNullException>(() => _applier.ApplySaved(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => _applier.ParameterOf((VolumeChannel)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => _applier.SetParameter((VolumeChannel)99, "x"));
        }
    }
}
