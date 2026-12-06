using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameKit.Runtime.Tests
{
    public sealed class VoiceCommandSettingsTests
    {
        private VoiceCommandSettingsStore _store;

        [SetUp]
        public void SetUp()
        {
            // 本物の設定 (DefaultKey) を壊さないよう、テストごとに別のキーを使う。
            _store = new VoiceCommandSettingsStore("GameKit.Tests.VoiceCommandSettings." + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(_store.Key);
            PlayerPrefs.Save();
        }

        [Test]
        public void TheDefaultsUseTheDefaultMicrophonePushToTalkAndTheGameLanguage()
        {
            var settings = VoiceCommandSettings.Default;

            Assert.That(settings.Microphone, Is.Empty);
            Assert.That(settings.Mode, Is.EqualTo(VoiceCaptureMode.PushToTalk));
            Assert.That(settings.PushToTalk, Is.True);
            Assert.That(settings.FollowsGameLanguage, Is.True);
            Assert.That(settings.LanguageOr(GameLanguage.English), Is.EqualTo(GameLanguage.English));
        }

        [Test]
        public void AChosenLanguageWinsOverTheGameLanguage()
        {
            var settings = VoiceCommandSettings.Default.WithLanguageCode("ja");

            Assert.That(settings.FollowsGameLanguage, Is.False);
            Assert.That(settings.LanguageOr(GameLanguage.English), Is.EqualTo(GameLanguage.Japanese));
        }

        [Test]
        public void TheJsonRoundTrips()
        {
            var settings = new VoiceCommandSettings("USB Mic \"2\"", VoiceCaptureMode.VoiceActivity, "en");

            var json = settings.ToJson();
            var read = VoiceCommandSettings.FromJson(json, out var problems);

            Assert.That(json, Is.EqualTo("{\"version\":1,\"microphone\":\"USB Mic \\\"2\\\"\",\"mode\":\"VoiceActivity\",\"language\":\"en\"}"));
            Assert.That(read, Is.EqualTo(settings));
            Assert.That(problems, Is.Empty);
        }

        [TestCase("not json")]
        [TestCase("[]")]
        [TestCase("{\"version\":2,\"mode\":\"VoiceActivity\"}")]
        public void AnUnreadableSaveIsTheDefaults(string json)
        {
            var read = VoiceCommandSettings.FromJson(json, out var problems);

            Assert.That(read, Is.EqualTo(VoiceCommandSettings.Default));
            Assert.That(problems.Count, Is.EqualTo(1));
        }

        [Test]
        public void BadItemsFallBackOneByOne()
        {
            const string json = "{\"version\":1,\"microphone\":3,\"mode\":\"1\",\"language\":\"??\",\"extra\":true}";

            var read = VoiceCommandSettings.FromJson(json, out var problems);

            Assert.That(read, Is.EqualTo(VoiceCommandSettings.Default));
            Assert.That(problems.Count, Is.EqualTo(4));
        }

        [Test]
        public void BadValuesAreRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceCommandSettings(string.Empty, (VoiceCaptureMode)7, string.Empty));
            Assert.Throws<ArgumentException>(() => new VoiceCommandSettings(string.Empty, VoiceCaptureMode.PushToTalk, "日本語"));
        }

        [Test]
        public void TheStoreLoadsDefaultsSilentlyBeforeTheFirstSave()
        {
            Assert.That(VoiceCommandSettingsStore.DefaultKey, Is.EqualTo("GameKit.VoiceCommandSettings"));
            Assert.That(_store.Load(), Is.EqualTo(VoiceCommandSettings.Default));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void SavedSettingsLoadBackAndAreAnnounced()
        {
            var settings = new VoiceCommandSettings("Desk Mic", VoiceCaptureMode.VoiceActivity, "ja");
            var saved = new List<KeyValuePair<string, VoiceCommandSettings>>();
            void Record(string key, VoiceCommandSettings value) => saved.Add(new KeyValuePair<string, VoiceCommandSettings>(key, value));
            VoiceCommandSettingsStore.Saved += Record;
            try
            {
                _store.Save(settings);
            }
            finally
            {
                VoiceCommandSettingsStore.Saved -= Record;
            }

            Assert.That(new VoiceCommandSettingsStore(_store.Key).Load(), Is.EqualTo(settings));
            Assert.That(saved.Count, Is.EqualTo(1));
            Assert.That(saved[0].Key, Is.EqualTo(_store.Key));
            Assert.That(saved[0].Value, Is.EqualTo(settings));
        }

        [Test]
        public void ABrokenSaveWarnsAndLoadsTheDefaults()
        {
            PlayerPrefs.SetString(_store.Key, "{\"version\":1,\"mode\":\"Shout\"}");
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Voice\] voice command settings .*'mode'"));

            Assert.That(_store.Load(), Is.EqualTo(VoiceCommandSettings.Default));
        }

        [Test]
        public void DeleteForgetsTheSave()
        {
            _store.Save(VoiceCommandSettings.Default.WithMode(VoiceCaptureMode.VoiceActivity));

            _store.Delete();

            Assert.That(PlayerPrefs.HasKey(_store.Key), Is.False);
        }
    }
}
