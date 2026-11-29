using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameKit.Runtime.Tests
{
    public sealed class VolumeSettingsStoreTests
    {
        private static readonly VolumeSettings _gameDefaults = VolumeSettings.Default
            .WithVolume(VolumeChannel.Music, 60)
            .WithVolume(VolumeChannel.Voice, 90);

        private VolumeSettingsStore _store;

        [SetUp]
        public void SetUp()
        {
            // 本物の設定 (DefaultKey) を壊さないよう、テストごとに別のキーを使う。
            _store = new VolumeSettingsStore("GameKit.Tests.VolumeSettings." + Guid.NewGuid().ToString("N"), _gameDefaults);
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(_store.Key);
            PlayerPrefs.Save();
        }

        [Test]
        public void TheKeyIsTheKitsOwnAndApartFromTheOtherSettings()
        {
            Assert.That(VolumeSettingsStore.DefaultKey, Is.EqualTo("GameKit.VolumeSettings"));
            Assert.That(VolumeSettingsStore.DefaultKey, Is.Not.EqualTo(ControlSettingsStore.DefaultKey));
            Assert.That(VolumeSettingsStore.DefaultKey, Is.Not.EqualTo(GraphicsSettingsStore.DefaultKey));
            Assert.That(VolumeSettingsStore.DefaultKey, Is.Not.EqualTo(VoiceSettingsStore.DefaultKey));
            Assert.That(new VolumeSettingsStore().Key, Is.EqualTo("GameKit.VolumeSettings"));
            Assert.That(new VolumeSettingsStore().Defaults, Is.SameAs(VolumeSettings.Default));
            Assert.That(new VolumeSettingsStore(_gameDefaults).Key, Is.EqualTo("GameKit.VolumeSettings"));
        }

        [Test]
        public void LoadsTheGivenDefaultsSilentlyBeforeTheFirstSave()
        {
            Assert.That(_store.Defaults, Is.SameAs(_gameDefaults));
            Assert.That(_store.Load(), Is.SameAs(_gameDefaults));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void SavedSettingsLoadBackAfterARestart()
        {
            var settings = VolumeSettings.Default
                .WithVolume(VolumeChannel.Master, 45)
                .WithMuted(VolumeChannel.Effects, true)
                .WithVolume(VolumeChannel.Voice, 10);

            _store.Save(settings);

            Assert.That(PlayerPrefs.GetString(_store.Key), Is.EqualTo(settings.ToJson()));
            Assert.That(new VolumeSettingsStore(_store.Key, VolumeSettings.Default).Load(), Is.EqualTo(settings));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void SavingTellsTheKeyAndTheSettings()
        {
            var saved = new List<KeyValuePair<string, VolumeSettings>>();
            void Record(string key, VolumeSettings settings) => saved.Add(new KeyValuePair<string, VolumeSettings>(key, settings));
            var settings = VolumeSettings.Default.WithMuted(VolumeChannel.Music, true);
            VolumeSettingsStore.Saved += Record;
            try
            {
                _store.Save(settings);
            }
            finally
            {
                VolumeSettingsStore.Saved -= Record;
            }

            Assert.That(saved, Has.Count.EqualTo(1));
            Assert.That(saved[0].Key, Is.EqualTo(_store.Key));
            Assert.That(saved[0].Value, Is.SameAs(settings));
        }

        [Test]
        public void ABrokenValueWarnsAndUsesTheDefaults()
        {
            PlayerPrefs.SetString(_store.Key, "{not json");
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Audio\] volume settings '.*': not valid JSON"));

            Assert.That(_store.Load(), Is.SameAs(_gameDefaults));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AVolumeOutOfRangeWarnsAndIsClamped()
        {
            PlayerPrefs.SetString(
                _store.Key,
                "{\"version\":1,\"masterVolume\":250,\"masterMuted\":false,\"effectsVolume\":100,\"effectsMuted\":false,"
                + "\"musicVolume\":60,\"musicMuted\":false,\"voiceVolume\":90,\"voiceMuted\":false}");
            LogAssert.Expect(
                LogType.Warning,
                new Regex(@"^\[Audio\] volume settings '.*': 'masterVolume' 250 is outside 0 to 100; using 100; using the default or the nearest valid value$"));

            Assert.That(_store.Load(), Is.EqualTo(_gameDefaults));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AMissingValueWarnsAndUsesTheGivenDefault()
        {
            PlayerPrefs.SetString(
                _store.Key,
                "{\"version\":1,\"masterVolume\":30,\"masterMuted\":true,\"effectsVolume\":100,\"effectsMuted\":false,"
                + "\"musicMuted\":false,\"voiceVolume\":90,\"voiceMuted\":false}");
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Audio\] volume settings '.*': missing 'musicVolume'"));

            var loaded = _store.Load();

            Assert.That(loaded.VolumePercent(VolumeChannel.Music), Is.EqualTo(60));
            Assert.That(loaded.VolumePercent(VolumeChannel.Master), Is.EqualTo(30));
            Assert.That(loaded.IsMuted(VolumeChannel.Master), Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ANumberUnderTheKeyWarnsAndUsesTheDefaults()
        {
            PlayerPrefs.SetInt(_store.Key, 3);
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Audio\] volume settings '.*': not valid JSON"));

            Assert.That(_store.Load(), Is.SameAs(_gameDefaults));
        }

        [Test]
        public void DeleteForgetsTheSavedSettings()
        {
            _store.Save(VolumeSettings.Default.WithVolume(VolumeChannel.Effects, 5));

            _store.Delete();

            Assert.That(PlayerPrefs.HasKey(_store.Key), Is.False);
            Assert.That(_store.Load(), Is.SameAs(_gameDefaults));
        }

        [Test]
        public void AnEmptyKeyOrMissingDefaultsAreRejected()
        {
            Assert.Throws<ArgumentException>(() => new VolumeSettingsStore("", _gameDefaults));
            Assert.Throws<ArgumentNullException>(() => new VolumeSettingsStore(null, _gameDefaults));
            Assert.Throws<ArgumentNullException>(() => new VolumeSettingsStore(_store.Key, null));
            Assert.Throws<ArgumentNullException>(() => new VolumeSettingsStore((VolumeSettings)null));
            Assert.Throws<ArgumentNullException>(() => _store.Save(null));
        }
    }
}
