using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameKit.Runtime.Tests
{
    public sealed class StashStoreTests
    {
        private const string _ammo = "5b0c55a4-8f0e-4a43-9c55-0b1f3ad1e001";
        private const string _bandage = "5b0c55a4-8f0e-4a43-9c55-0b1f3ad1e002";

        private StashStore _store;
        private StashStore _moving;

        [SetUp]
        public void SetUp()
        {
            // 本物の持ち物庫 (DefaultKey) を壊さないよう、テストごとに別のキーを使う。
            var id = Guid.NewGuid().ToString("N");
            _store = new StashStore("GameKit.Tests.Stash." + id);
            _moving = new StashStore("GameKit.Tests.Stash.New." + id, "GameKit.Tests.Stash.Old." + id);
        }

        [TearDown]
        public void TearDown()
        {
            _store.Delete();
            _moving.Delete();
        }

        private static string Json(string itemId, int count)
        {
            return "{\"version\":1,\"stacks\":[{\"itemId\":\"" + itemId + "\",\"count\":" + count + "}]}";
        }

        private static void AssertStacks(IReadOnlyList<StashEntry> stacks, params (string ItemId, int Count)[] expected)
        {
            Assert.That(stacks.Count, Is.EqualTo(expected.Length));
            for (var i = 0; i < expected.Length; i++)
            {
                Assert.That(stacks[i].ItemId, Is.EqualTo(expected[i].ItemId), "stack " + i);
                Assert.That(stacks[i].Count, Is.EqualTo(expected[i].Count), "stack " + i);
            }
        }

        [Test]
        public void UsesItsOwnKey()
        {
            Assert.That(StashStore.DefaultKey, Is.EqualTo("GameKit.Stash"));
            Assert.That(StashStore.LegacyDefaultKey, Is.EqualTo("Shooter.Stash"), "the key the shooter kit saved under before the move");
            Assert.That(new StashStore().Key, Is.EqualTo(StashStore.DefaultKey));
            Assert.That(new StashStore().LegacyKey, Is.EqualTo(StashStore.LegacyDefaultKey));
            Assert.That(_store.LegacyKey, Is.Null, "a store given only its key moves nothing");
            Assert.That(_store.BrokenKey, Is.EqualTo(_store.Key + ".broken"));
            Assert.Throws<ArgumentNullException>(() => new StashStore(null));
            Assert.Throws<ArgumentException>(() => new StashStore(string.Empty));
            Assert.Throws<ArgumentException>(() => new StashStore("a", string.Empty));
            Assert.Throws<ArgumentException>(() => new StashStore("a", "a"));
        }

        [Test]
        public void ASaveUnderTheOldKeyIsMovedToTheNewKeyAndLoaded()
        {
            PlayerPrefs.SetString(_moving.LegacyKey, Json(_ammo, 20));
            Assert.That(_moving.HasSave, Is.True, "the old save counts before it is moved");
            LogAssert.Expect(LogType.Log, "[Stash] moved the saved stash from '" + _moving.LegacyKey + "' to '" + _moving.Key + "'");

            Assert.That(_moving.TryLoad(10, out var stacks), Is.True);

            AssertStacks(stacks, (_ammo, 20));
            Assert.That(PlayerPrefs.GetString(_moving.Key), Is.EqualTo(Json(_ammo, 20)));
            Assert.That(PlayerPrefs.HasKey(_moving.LegacyKey), Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void TheNewKeyWinsOverTheOldKeyAndTheOldKeyIsLeftAlone()
        {
            PlayerPrefs.SetString(_moving.Key, Json(_bandage, 3));
            PlayerPrefs.SetString(_moving.LegacyKey, Json(_ammo, 20));

            Assert.That(_moving.MoveLegacySave(), Is.False);
            Assert.That(_moving.TryLoad(10, out var stacks), Is.True);

            AssertStacks(stacks, (_bandage, 3));
            Assert.That(PlayerPrefs.GetString(_moving.LegacyKey), Is.EqualTo(Json(_ammo, 20)));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void NothingIsMovedWithoutAnOldSave()
        {
            Assert.That(_moving.MoveLegacySave(), Is.False);
            Assert.That(_moving.TryLoad(10, out var stacks), Is.False);

            Assert.That(stacks, Is.Null);
            Assert.That(PlayerPrefs.HasKey(_moving.Key), Is.False);
            Assert.That(_moving.HasSave, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ABrokenOldSaveIsMovedAndKeptAsTheBrokenCopyOfTheNewKey()
        {
            PlayerPrefs.SetString(_moving.LegacyKey, "{not json");
            LogAssert.Expect(LogType.Log, new Regex(@"^\[Stash\] moved "));
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Stash\] .*not valid JSON.*\.broken"));

            Assert.That(_moving.TryLoad(10, out var stacks), Is.False);

            Assert.That(stacks, Is.Null);
            Assert.That(PlayerPrefs.GetString(_moving.BrokenKey), Is.EqualTo("{not json"));
            Assert.That(PlayerPrefs.HasKey(_moving.LegacyKey), Is.False);
        }

        [Test]
        public void DeleteAlsoRemovesTheOldSaveSoItDoesNotComeBack()
        {
            PlayerPrefs.SetString(_moving.LegacyKey, Json(_ammo, 20));
            PlayerPrefs.SetString(_moving.LegacyKey + StashStore.BrokenSuffix, "{not json");

            _moving.Delete();

            Assert.That(PlayerPrefs.HasKey(_moving.LegacyKey), Is.False);
            Assert.That(PlayerPrefs.HasKey(_moving.LegacyKey + StashStore.BrokenSuffix), Is.False);
            Assert.That(_moving.TryLoad(10, out _), Is.False);
        }

        [Test]
        public void HasNothingToLoadSilentlyBeforeTheFirstSave()
        {
            Assert.That(_store.TryLoad(10, out var stacks), Is.False);

            Assert.That(stacks, Is.Null);
            Assert.That(_store.HasSave, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void SavesToPlayerPrefsAndLoadsItBackFromANewStore()
        {
            _store.Save(new[] { new StashEntry(_ammo, 30), new StashEntry(_bandage, 5), new StashEntry(_bandage, 2) });

            Assert.That(
                PlayerPrefs.GetString(_store.Key),
                Is.EqualTo("{\"version\":1,\"stacks\":[{\"itemId\":\"" + _ammo + "\",\"count\":30},{\"itemId\":\"" + _bandage
                    + "\",\"count\":5},{\"itemId\":\"" + _bandage + "\",\"count\":2}]}"));
            Assert.That(new StashStore(_store.Key).TryLoad(10, out var stacks), Is.True);
            AssertStacks(stacks, (_ammo, 30), (_bandage, 5), (_bandage, 2));
            Assert.That(_store.HasSave, Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void TextSavedByTheShooterKitBeforeTheMoveLoads()
        {
            PlayerPrefs.SetString(_store.Key, "{\"version\":1,\"stacks\":[{\"itemId\":\"" + _ammo + "\",\"count\":20}]}");

            Assert.That(_store.TryLoad(10, out var stacks), Is.True);

            AssertStacks(stacks, (_ammo, 20));
        }

        [Test]
        public void BrokenTextIsNotLoadedWithAWarningAndTheTextIsKept()
        {
            PlayerPrefs.SetString(_store.Key, "{not json");
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Stash\] .*not valid JSON.*\.broken"));

            Assert.That(_store.TryLoad(10, out var stacks), Is.False);

            Assert.That(stacks, Is.Null);
            Assert.That(PlayerPrefs.GetString(_store.BrokenKey), Is.EqualTo("{not json"));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ASaveLargerThanTheCapacityKeepsEveryStackWithAWarning()
        {
            _store.Save(new[] { new StashEntry(_ammo, 30), new StashEntry(_bandage, 5), new StashEntry(_bandage, 5) });
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Stash\] .*has 3 stacks, more than the capacity 1"));

            Assert.That(_store.TryLoad(1, out var stacks), Is.True);

            AssertStacks(stacks, (_ammo, 30), (_bandage, 5), (_bandage, 5));
        }

        [Test]
        public void DeleteRemovesTheSaveAndTheBrokenCopy()
        {
            PlayerPrefs.SetString(_store.Key, "{not json");
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Stash\] "));
            _store.TryLoad(10, out _);

            _store.Delete();

            Assert.That(PlayerPrefs.HasKey(_store.Key), Is.False);
            Assert.That(PlayerPrefs.HasKey(_store.BrokenKey), Is.False);
        }

        [Test]
        public void RejectsMissingArguments()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _store.TryLoad(0, out _));
            Assert.Throws<ArgumentNullException>(() => _store.Save(null));
        }
    }
}
