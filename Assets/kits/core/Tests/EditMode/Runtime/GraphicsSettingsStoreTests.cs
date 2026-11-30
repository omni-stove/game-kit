using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameKit.Runtime.Tests
{
    public sealed class GraphicsSettingsStoreTests
    {
        private static readonly GraphicsSettings _gameDefaults = new GraphicsSettings(ScreenResolution.Native, 1, true, 60);

        private GraphicsSettingsStore _store;

        [SetUp]
        public void SetUp()
        {
            // 本物の設定 (DefaultKey) を壊さないよう、テストごとに別のキーを使う。
            _store = new GraphicsSettingsStore("GameKit.Tests.GraphicsSettings." + Guid.NewGuid().ToString("N"), _gameDefaults);
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(_store.Key);
            PlayerPrefs.Save();
        }

        [Test]
        public void TheKeyIsTheOneTheShooterKitSavedUnder()
        {
            Assert.That(GraphicsSettingsStore.DefaultKey, Is.EqualTo("Shooter.GraphicsSettings"));
            Assert.That(GraphicsSettingsStore.DefaultKey, Is.Not.EqualTo(VoiceSettingsStore.DefaultKey));
            Assert.That(new GraphicsSettingsStore(_gameDefaults).Key, Is.EqualTo("Shooter.GraphicsSettings"));
        }

        [Test]
        public void SettingsSavedByTheShooterKitStillLoad()
        {
            // 移す前の版が "Shooter.GraphicsSettings" に書いた形のまま置き、画質を低 (0) にした設定がそのまま読めることを確かめる。
            const string savedBefore = "{\"version\":1,\"resolutionWidth\":1280,\"resolutionHeight\":720,\"qualityLevel\":0,\"vSync\":true,\"frameRateLimit\":30}";
            PlayerPrefs.SetString(_store.Key, savedBefore);

            var loaded = _store.Load();

            Assert.That(loaded, Is.EqualTo(new GraphicsSettings(new ScreenResolution(1280, 720), 0, true, 30)));
            Assert.That(loaded.ToJson(), Is.EqualTo("{\"version\":2,\"resolutionWidth\":1280,\"resolutionHeight\":720,\"qualityLevel\":0,\"vSync\":true,\"frameRateLimit\":30,\"renderScale\":0}"), "saving again writes the current version, with the tier render scale");
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void LoadsTheGivenDefaultsSilentlyBeforeTheFirstSave()
        {
            Assert.That(_store.Defaults, Is.SameAs(_gameDefaults));
            Assert.That(_store.Load(), Is.EqualTo(_gameDefaults));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void SavedSettingsLoadBackAfterARestart()
        {
            var settings = new GraphicsSettings(new ScreenResolution(1600, 900), 0, false, 144);

            _store.Save(settings);

            Assert.That(PlayerPrefs.GetString(_store.Key), Is.EqualTo(settings.ToJson()));
            Assert.That(new GraphicsSettingsStore(_store.Key, GraphicsSettings.Default).Load(), Is.EqualTo(settings));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void SavingTellsTheKeyAndTheSettings()
        {
            var saved = new List<KeyValuePair<string, GraphicsSettings>>();
            void Record(string key, GraphicsSettings settings) => saved.Add(new KeyValuePair<string, GraphicsSettings>(key, settings));
            GraphicsSettingsStore.Saved += Record;
            try
            {
                _store.Save(GraphicsSettings.Default.WithVSync(true));
            }
            finally
            {
                GraphicsSettingsStore.Saved -= Record;
            }

            Assert.That(saved, Has.Count.EqualTo(1));
            Assert.That(saved[0].Key, Is.EqualTo(_store.Key));
            Assert.That(saved[0].Value, Is.EqualTo(GraphicsSettings.Default.WithVSync(true)));
        }

        [Test]
        public void ABrokenValueWarnsAndUsesTheDefaults()
        {
            PlayerPrefs.SetString(_store.Key, "{not json");
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Graphics\] graphics settings '.*': not valid JSON"));

            Assert.That(_store.Load(), Is.EqualTo(_gameDefaults));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AFrameRateOutOfRangeWarnsAndIsClamped()
        {
            PlayerPrefs.SetString(
                _store.Key,
                "{\"version\":1,\"resolutionWidth\":0,\"resolutionHeight\":0,\"qualityLevel\":-1,\"vSync\":false,\"frameRateLimit\":9000}");
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Graphics\] graphics settings '.*': 'frameRateLimit' 9000 is not"));

            Assert.That(_store.Load(), Is.EqualTo(GraphicsSettings.Default.WithFrameRateLimit(1000)));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ANumberUnderTheKeyWarnsAndUsesTheDefaults()
        {
            PlayerPrefs.SetInt(_store.Key, 3);
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Graphics\] graphics settings '.*': not valid JSON"));

            Assert.That(_store.Load(), Is.EqualTo(_gameDefaults));
        }

        [Test]
        public void DeleteForgetsTheSavedSettings()
        {
            _store.Save(GraphicsSettings.Default.WithFrameRateLimit(30));

            _store.Delete();

            Assert.That(_store.Load(), Is.EqualTo(_gameDefaults));
        }

        [Test]
        public void AnEmptyKeyOrMissingDefaultsAreRejected()
        {
            Assert.Throws<ArgumentException>(() => new GraphicsSettingsStore("", _gameDefaults));
            Assert.Throws<ArgumentNullException>(() => new GraphicsSettingsStore(null, _gameDefaults));
            Assert.Throws<ArgumentNullException>(() => new GraphicsSettingsStore(_store.Key, null));
            Assert.Throws<ArgumentNullException>(() => new GraphicsSettingsStore((GraphicsSettings)null));
            Assert.Throws<ArgumentNullException>(() => _store.Save(null));
        }
    }
}
