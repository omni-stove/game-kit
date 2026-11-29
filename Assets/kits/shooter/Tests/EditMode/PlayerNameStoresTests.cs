using System;
using System.Text.RegularExpressions;
using GameKit.Runtime;
using NUnit.Framework;
using Shooter.Core;
using Shooter.Runtime;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shooter.Tests.EditMode
{
    public sealed class PlayerNameStoresTests
    {
        // 生の制御文字をファイルに置かないよう、数値の (char) で組み立てる
        private static readonly string[] _refusedNames =
        {
            "Ace\nBob",
            "Ace\tBob",
            "Ace" + (char)0x2028 + "Bob",
            "Ace" + (char)0x202E + "Bob",
            "Ace" + (char)0xD800,
            "ABCDEFGHIJKLMNOPQ",
        };

        private PlayerNameStore _store;

        [SetUp]
        public void SetUp()
        {
            // 本物の名前 (DefaultKey) を壊さないよう、テストごとに別のキーを使う。
            _store = PlayerNameStores.Create("Shooter.Tests.PlayerName." + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(_store.Key);
            PlayerPrefs.Save();
        }

        [Test]
        public void TheDefaultsAreTheKeyAndLimitTheShooterKitUsedBefore()
        {
            var store = PlayerNameStores.Create();

            Assert.That(store.Key, Is.EqualTo("Shooter.PlayerName"));
            Assert.That(store.MaxLength, Is.EqualTo(NetMatchSettings.DefaultMaxDisplayNameLength));
            Assert.That(store.MaxLength, Is.EqualTo(16));
        }

        [Test]
        public void AJapaneseNameUpToTheLimitIsKept()
        {
            Assert.That(_store.TrySave("あいうえおかきくけこさしすせそた"), Is.True);

            Assert.That(_store.Load(), Is.EqualTo("あいうえおかきくけこさしすせそた"));
        }

        [TestCaseSource(nameof(_refusedNames))]
        public void ANameTheServerWouldRefuseIsNotSaved(string name)
        {
            _store.TrySave("Ace");

            Assert.That(_store.TrySave(name), Is.False);

            Assert.That(_store.Load(), Is.EqualTo("Ace"));
        }

        [Test]
        public void ASavedNameWithALineBreakWarnsWithTheLimit()
        {
            PlayerPrefs.SetString(_store.Key, "Ace\nBob");
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Name\] saved name '.*' is not a name of 1 to 16 characters"));

            Assert.That(_store.Load(), Is.EqualTo(string.Empty));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ASmallerLimitRefusesALongerName()
        {
            var store = PlayerNameStores.Create(_store.Key, 4);

            Assert.That(store.TrySave("Alice"), Is.False);
            Assert.That(store.TrySave("Bob"), Is.True);
            Assert.That(store.Load(), Is.EqualTo("Bob"));
        }

        [Test]
        public void RejectsABadKeyOrLimit()
        {
            Assert.Throws<ArgumentException>(() => PlayerNameStores.Create(""));
            Assert.Throws<ArgumentNullException>(() => PlayerNameStores.Create(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => PlayerNameStores.Create(_store.Key, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => PlayerNameStores.Create(_store.Key, NetMatchSettings.MaxMaxDisplayNameLength + 1));
            Assert.DoesNotThrow(() => PlayerNameStores.Create(_store.Key, NetMatchSettings.MaxMaxDisplayNameLength));
        }
    }
}
