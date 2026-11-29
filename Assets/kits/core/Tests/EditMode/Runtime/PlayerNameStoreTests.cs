using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameKit.Runtime.Tests
{
    public sealed class PlayerNameStoreTests
    {
        private const int _max = 8;

        private PlayerNameStore _store;

        [SetUp]
        public void SetUp()
        {
            // 本物の名前 (DefaultKey) を壊さないよう、テストごとに別のキーを使う。
            _store = New("GameKit.Tests.PlayerName." + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(_store.Key);
            PlayerPrefs.Save();
        }

        // 試すための決まり: 前後の空白を除き、改行を含むか長すぎる名前は断る
        private static string Sanitize(string name)
        {
            var trimmed = (name ?? string.Empty).Trim();
            return trimmed.Length == 0 || trimmed.Length > _max || trimmed.IndexOf('\n') >= 0 ? string.Empty : trimmed;
        }

        private static PlayerNameStore New(string key, int maxLength = _max)
        {
            return new PlayerNameStore(Sanitize, maxLength, key);
        }

        [Test]
        public void TheGameKeyIsItsOwn()
        {
            Assert.That(PlayerNameStore.DefaultKey, Is.EqualTo("Shooter.PlayerName"), "the key the shooter kit saved under before the move");
            Assert.That(PlayerNameStore.DefaultKey, Is.Not.EqualTo(VoiceSettingsStore.DefaultKey));
            Assert.That(new PlayerNameStore(Sanitize, _max).Key, Is.EqualTo(PlayerNameStore.DefaultKey));
            Assert.That(_store.MaxLength, Is.EqualTo(_max));
        }

        [Test]
        public void LoadsEmptySilentlyBeforeTheFirstSave()
        {
            Assert.That(_store.Load(), Is.EqualTo(string.Empty));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ASavedNameLoadsBackTrimmed()
        {
            Assert.That(_store.TrySave("  Ace 7  "), Is.True);

            Assert.That(PlayerPrefs.GetString(_store.Key), Is.EqualTo("Ace 7"));
            Assert.That(New(_store.Key).Load(), Is.EqualTo("Ace 7"));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ANameSavedBeforeTheMoveLoads()
        {
            PlayerPrefs.SetString(_store.Key, "Ace");

            Assert.That(_store.Load(), Is.EqualTo("Ace"));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ARefusedNameIsNotSavedAndKeepsTheOldOne()
        {
            _store.TrySave("Ace");

            Assert.That(_store.TrySave("Ace\nBob"), Is.False);

            Assert.That(_store.Load(), Is.EqualTo("Ace"));
        }

        [Test]
        public void ARefusedNameBeforeAnySaveLeavesNothingSaved()
        {
            Assert.That(_store.TrySave("Ace\nBob"), Is.False);

            Assert.That(PlayerPrefs.HasKey(_store.Key), Is.False);
            Assert.That(_store.Load(), Is.EqualTo(string.Empty));
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        public void AnEmptyNameForgetsTheSavedOne(string name)
        {
            _store.TrySave("Ace");

            Assert.That(_store.TrySave(name), Is.True);

            Assert.That(PlayerPrefs.HasKey(_store.Key), Is.False);
            Assert.That(_store.Load(), Is.EqualTo(string.Empty));
        }

        [Test]
        public void ANameOverTheLimitIsRefusedEvenIfTheRuleLetsItThrough()
        {
            var store = New(_store.Key, 4);

            Assert.That(store.TrySave("Alice"), Is.False);
            Assert.That(store.TrySave("Bob"), Is.True);
            Assert.That(store.Load(), Is.EqualTo("Bob"));
        }

        [Test]
        public void ARuleThatGivesNullRefusesTheName()
        {
            var store = new PlayerNameStore(name => null, _max, _store.Key);

            Assert.That(store.TrySave("Ace"), Is.False);
            Assert.That(PlayerPrefs.HasKey(_store.Key), Is.False);
        }

        [Test]
        public void SavingTellsTheKeyAndTheName()
        {
            var saved = new List<KeyValuePair<string, string>>();
            void Record(string key, string name) => saved.Add(new KeyValuePair<string, string>(key, name));
            PlayerNameStore.Saved += Record;
            try
            {
                _store.TrySave(" Ace ");
                _store.TrySave("Ace\nBob");
                _store.TrySave("");
            }
            finally
            {
                PlayerNameStore.Saved -= Record;
            }

            Assert.That(saved, Is.EqualTo(new[]
            {
                new KeyValuePair<string, string>(_store.Key, "Ace"),
                new KeyValuePair<string, string>(_store.Key, string.Empty),
            }));
        }

        [Test]
        public void ABrokenSavedNameWarnsAndLoadsEmpty()
        {
            PlayerPrefs.SetString(_store.Key, "Ace\nBob");
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Name\] saved name '.*' is not a name of 1 to 8 characters"));

            Assert.That(_store.Load(), Is.EqualTo(string.Empty));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ASavedNameWithSpacesAroundItWarnsAndLoadsEmpty()
        {
            PlayerPrefs.SetString(_store.Key, " Ace ");
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Name\] saved name"));

            Assert.That(_store.Load(), Is.EqualTo(string.Empty));
        }

        [Test]
        public void ANameLongerThanTheLimitUnderTheKeyWarnsAndLoadsEmpty()
        {
            PlayerPrefs.SetString(_store.Key, "Alice");
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Name\] saved name '.*' is not a name of 1 to 4 characters"));

            Assert.That(New(_store.Key, 4).Load(), Is.EqualTo(string.Empty));
        }

        [Test]
        public void ANumberUnderTheKeyWarnsAndLoadsEmpty()
        {
            PlayerPrefs.SetInt(_store.Key, 3);
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Name\] saved name"));

            Assert.That(_store.Load(), Is.EqualTo(string.Empty));
        }

        [Test]
        public void DeleteForgetsTheSavedName()
        {
            _store.TrySave("Ace");

            _store.Delete();

            Assert.That(_store.Load(), Is.EqualTo(string.Empty));
        }

        [Test]
        public void RejectsABadKeyLimitOrRule()
        {
            Assert.Throws<ArgumentException>(() => New(""));
            Assert.Throws<ArgumentNullException>(() => New(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => New(_store.Key, 0));
            Assert.Throws<ArgumentNullException>(() => new PlayerNameStore(null, _max, _store.Key));
        }
    }
}
