using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class LookEntriesTests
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
        public void AnEntryIsFoundByItsExactId()
        {
            var walker = Make("Walker");
            var entries = new[] { new LookEntry<GameObject>("enemy.walker", walker) };

            Assert.That(LookEntries.Find(entries, "enemy.walker"), Is.SameAs(walker));
            Assert.That(LookEntries.Find(entries, "ENEMY.WALKER"), Is.Null, "ids are matched exactly");
            Assert.That(LookEntries.Find(entries, "enemy.walker "), Is.Null);
        }

        [Test]
        public void AnEmptyOrMissingIdFindsNothing()
        {
            var walker = Make("Walker");
            var entries = new[] { new LookEntry<GameObject>("enemy.walker", walker), new LookEntry<GameObject>(string.Empty, walker) };

            Assert.That(LookEntries.Find(entries, string.Empty), Is.Null, "an empty id matches no entry, even one with an empty id");
            Assert.That(LookEntries.Find(entries, null), Is.Null);
            Assert.That(LookEntries.Find(entries, "enemy.chaser"), Is.Null);
        }

        [Test]
        public void NoListOrAnEmptyListFindsNothing()
        {
            Assert.That(LookEntries.Find<GameObject>(null, "enemy.walker"), Is.Null);
            Assert.That(LookEntries.Find(new List<LookEntry<GameObject>>(), "enemy.walker"), Is.Null);
        }

        [Test]
        public void ARowWithAnEmptyAssetOrNoRowIsSkippedSoALaterRowIsUsed()
        {
            var walker = Make("Walker");
            var entries = new List<LookEntry<GameObject>>
            {
                new LookEntry<GameObject>("enemy.walker", null),
                null,
                new LookEntry<GameObject>("enemy.walker", walker),
                new LookEntry<GameObject>("enemy.chaser", null),
            };

            Assert.That(LookEntries.Find(entries, "enemy.walker"), Is.SameAs(walker));
            Assert.That(LookEntries.Find(entries, "enemy.chaser"), Is.Null, "a row with no asset is a stand-in");
        }

        [Test]
        public void TheFirstRowWithTheIdWins()
        {
            var first = Make("First");
            var second = Make("Second");
            var entries = new[] { new LookEntry<GameObject>("enemy.walker", first), new LookEntry<GameObject>("enemy.walker", second) };

            Assert.That(LookEntries.Find(entries, "enemy.walker"), Is.SameAs(first));
        }

        [Test]
        public void ADestroyedAssetCountsAsEmptyAndReadsAsARealNull()
        {
            var gone = new GameObject("Gone");
            var entries = new[] { new LookEntry<GameObject>("enemy.walker", gone) };
            Object.DestroyImmediate(gone);

            Assert.That(ReferenceEquals(LookEntries.Find(entries, "enemy.walker"), null), Is.True, "so a caller's ?? falls back to the shared asset");
        }

        [Test]
        public void AnyAssetTypeCanBeLookedUp()
        {
            var texture = new Texture2D(2, 2);
            _made.Add(texture);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f));
            _made.Add(sprite);
            var entries = new[] { new LookEntry<Sprite>("wall", sprite) };

            Assert.That(LookEntries.Find(entries, "wall"), Is.SameAs(sprite));
            Assert.That(LookEntries.Find(entries, "floor"), Is.Null);
        }

        [Test]
        public void AnExpressionEntryIsFoundByIdAndExpression()
        {
            var calm = MakeSprite();
            var any = MakeSprite();
            var entries = new[]
            {
                new ExpressionLookEntry<Sprite>("detective", calm, "calm"),
                new ExpressionLookEntry<Sprite>("detective", any),
            };

            Assert.That(LookEntries.Find(entries, "detective", "calm"), Is.SameAs(calm));
            Assert.That(LookEntries.Find(entries, "detective", "CALM"), Is.SameAs(any), "expressions are matched exactly");
            Assert.That(LookEntries.Find(entries, "detective", "surprised"), Is.SameAs(any), "a missing expression falls back to the empty one");
            Assert.That(LookEntries.Find(entries, "detective", null), Is.SameAs(any));
            Assert.That(LookEntries.Find(entries, "detective", string.Empty), Is.SameAs(any));
        }

        [Test]
        public void AnExpressionEntryWithAnEmptyIdOrNoFallbackFindsNothing()
        {
            var calm = MakeSprite();
            var entries = new List<ExpressionLookEntry<Sprite>>
            {
                null,
                new ExpressionLookEntry<Sprite>("detective", null, "surprised"),
                new ExpressionLookEntry<Sprite>("detective", calm, "calm"),
                new ExpressionLookEntry<Sprite>(string.Empty, calm),
            };

            Assert.That(LookEntries.Find(entries, "detective", "surprised"), Is.Null, "a row with no asset is skipped and there is no empty-expression row");
            Assert.That(LookEntries.Find(entries, "witness", "calm"), Is.Null);
            Assert.That(LookEntries.Find(entries, string.Empty, string.Empty), Is.Null, "an empty id matches no entry, even one with an empty id");
            Assert.That(LookEntries.Find(entries, null, "calm"), Is.Null);
            Assert.That(LookEntries.Find<Sprite>((IReadOnlyList<ExpressionLookEntry<Sprite>>)null, "detective", "calm"), Is.Null);
        }

        [Test]
        public void AnEmptyExpressionEntryReadsAsEmptyStrings()
        {
            var entry = new ExpressionLookEntry<Sprite>();

            Assert.That(entry.Id, Is.Empty);
            Assert.That(entry.ExpressionId, Is.Empty);
            Assert.That(entry.Asset.IsSet, Is.False);
        }

        private Sprite MakeSprite()
        {
            var texture = new Texture2D(2, 2);
            _made.Add(texture);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f));
            _made.Add(sprite);
            return sprite;
        }

        private GameObject Make(string name)
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made;
        }
    }
}
