using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class LookEntryTests
    {
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
        }

        [Test]
        public void AnEmptyEntryHasNoIdAndNoAsset()
        {
            foreach (var entry in new[] { new LookEntry<GameObject>(), new LookEntry<GameObject>(null, null) })
            {
                Assert.That(entry.Id, Is.EqualTo(string.Empty));
                Assert.That(entry.Asset.IsSet, Is.False);
                Assert.That(entry.Asset.Asset, Is.Null);
            }
        }

        [Test]
        public void ASetEntryKeepsItsIdAndAsset()
        {
            var prefab = Make("Walker");

            var entry = new LookEntry<GameObject>("enemy.walker", prefab);

            Assert.That(entry.Id, Is.EqualTo("enemy.walker"));
            Assert.That(entry.Asset.IsSet, Is.True);
            Assert.That(entry.Asset.Asset, Is.SameAs(prefab));
        }

        [Test]
        public void AnEntrySavedUnderTheCurrentNamesReadsBack()
        {
            var prefab = Make("Walker");
            var json = JsonUtility.ToJson(new LookEntry<GameObject>("enemy.walker", prefab));
            var read = new LookEntry<GameObject>();

            JsonUtility.FromJsonOverwrite(json, read);

            Assert.That(read.Id, Is.EqualTo("enemy.walker"));
            Assert.That(read.Asset.Asset, Is.SameAs(prefab));
        }

        [Test]
        public void AnEntrySavedWithVisualIdAndPrefabReadsIntoIdAndAsset()
        {
            var prefab = Make("Walker");
            var json = SavedUnder(new LookEntry<GameObject>("enemy.walker", prefab), "_visualId", "_prefab");
            var read = new LookEntry<GameObject>();

            JsonUtility.FromJsonOverwrite(json, read);

            Assert.That(read.Id, Is.EqualTo("enemy.walker"));
            Assert.That(read.Asset.Asset, Is.SameAs(prefab));
        }

        [Test]
        public void AnEntrySavedWithVisualIdAndSpriteReadsIntoIdAndAsset()
        {
            var texture = new Texture2D(2, 2);
            _made.Add(texture);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f));
            _made.Add(sprite);
            var json = SavedUnder(new LookEntry<Sprite>("wall", sprite), "_visualId", "_sprite");
            var read = new LookEntry<Sprite>();

            JsonUtility.FromJsonOverwrite(json, read);

            Assert.That(read.Id, Is.EqualTo("wall"));
            Assert.That(read.Asset.Asset, Is.SameAs(sprite));
        }

        [Test]
        public void AnEntrySavedWithEnemyIdAndSpriteReadsIntoIdAndAsset()
        {
            var texture = new Texture2D(2, 2);
            _made.Add(texture);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f));
            _made.Add(sprite);
            var json = SavedUnder(new LookEntry<Sprite>("slime", sprite), "_enemyId", "_sprite");
            var read = new LookEntry<Sprite>();

            JsonUtility.FromJsonOverwrite(json, read);

            Assert.That(read.Id, Is.EqualTo("slime"));
            Assert.That(read.Asset.Asset, Is.SameAs(sprite));
        }

        [Test]
        public void AnEntrySavedWithVisualIdAndClipReadsIntoIdAndAsset()
        {
            var clip = AudioClip.Create("town", 8, 1, 8000, false);
            _made.Add(clip);
            var json = SavedUnder(new LookEntry<AudioClip>("town", clip), "_visualId", "_clip");
            var read = new LookEntry<AudioClip>();

            JsonUtility.FromJsonOverwrite(json, read);

            Assert.That(read.Id, Is.EqualTo("town"));
            Assert.That(read.Asset.Asset, Is.SameAs(clip));
        }

        [Test]
        public void AnEntrySavedWithRobotIdReadsIntoId()
        {
            var read = new LookEntry<GameObject>();

            JsonUtility.FromJsonOverwrite("{\"_robotId\":\"robot.swift\"}", read);

            Assert.That(read.Id, Is.EqualTo("robot.swift"));
            Assert.That(read.Asset.IsSet, Is.False);
        }

        [Test]
        public void AnOldIdWithNoAssetReadsAsAnEmptyAsset()
        {
            var read = new LookEntry<GameObject>();

            JsonUtility.FromJsonOverwrite("{\"_visualId\":\"enemy.walker\"}", read);

            Assert.That(read.Id, Is.EqualTo("enemy.walker"));
            Assert.That(read.Asset.IsSet, Is.False);
        }

        // 参照を JSON に書く形は Unity の版で替わりうるので、手で書かず ToJson の出力の欄の名前だけを前の名前に替える。
        // 外の _asset の欄は中の AssetOverride の _asset より先に書かれるので、最初の 1 つだけを替える。
        private static string SavedUnder<T>(LookEntry<T> entry, string idName, string assetName)
            where T : Object
        {
            var json = JsonUtility.ToJson(entry);
            json = ReplaceFirst(json, "\"_id\":", "\"" + idName + "\":");
            json = ReplaceFirst(json, "\"_asset\":", "\"" + assetName + "\":");
            Assert.That(json, Does.Contain("\"" + idName + "\":").And.Contain("\"" + assetName + "\":").And.Not.Contain("\"_id\":"));
            return json;
        }

        private static string ReplaceFirst(string text, string oldValue, string newValue)
        {
            var at = text.IndexOf(oldValue, StringComparison.Ordinal);
            Assert.That(at, Is.GreaterThanOrEqualTo(0), oldValue + " is in " + text);
            return text.Substring(0, at) + newValue + text.Substring(at + oldValue.Length);
        }

        private GameObject Make(string name)
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made;
        }
    }
}
