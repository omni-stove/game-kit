using System.Collections.Generic;
using GameKit.Runtime;
using NUnit.Framework;
using Platformer.Core;
using Platformer.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Platformer.Tests
{
    public sealed class LookTests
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
        public void AnEmptyLookHasNothingToSwapIn()
        {
            var look = new Look();

            foreach (var tile in new[] { Tile.Empty, Tile.Solid, Tile.Platform, Tile.Spike })
            {
                Assert.That(look.TilePrefab(tile), Is.Null, tile.ToString());
            }

            Assert.That(look.Prefab("enemy.walker"), Is.Null);
            Assert.That(look.Prefab(null), Is.Null);
            Assert.That(look.Prefab(string.Empty), Is.Null);
            Assert.That(look.Ghost.IsSet, Is.False);
        }

        [Test]
        public void EachTileKindIsLookedUpInItsOwnSlot()
        {
            var solid = Make("Solid");
            var platform = Make("Platform");
            var spike = Make("Spike");

            var look = new Look(solid: solid, platform: platform, spike: spike);

            Assert.That(look.TilePrefab(Tile.Solid), Is.SameAs(solid));
            Assert.That(look.TilePrefab(Tile.Platform), Is.SameAs(platform));
            Assert.That(look.TilePrefab(Tile.Spike), Is.SameAs(spike));
            Assert.That(look.TilePrefab(Tile.Empty), Is.Null, "an empty tile has nothing to show");
        }

        [Test]
        public void EntriesAreLookedUpByVisualIdAndSkipEmptyPrefabs()
        {
            var walker = Make("Walker");
            var look = new Look(entries: new[]
            {
                new LookEntry<GameObject>("enemy.walker", null),
                new LookEntry<GameObject>("enemy.walker", walker),
                null,
            });

            Assert.That(look.Prefab("enemy.walker"), Is.SameAs(walker));
            Assert.That(look.Prefab("Enemy.Walker"), Is.Null, "the visualId is matched exactly");
            Assert.That(look.Prefab("enemy.chaser"), Is.Null);
        }

        [Test]
        public void ASetClipIsKeptForItsCueOnly()
        {
            var clip = AudioClip.Create("CustomJumpPad", 1, 1, 44100, false);
            _made.Add(clip);

            var sounds = new Sounds(abilityGained: clip);

            Assert.That(sounds.AbilityGained.Asset, Is.SameAs(clip));
            Assert.That(sounds.Saved.IsSet || sounds.Attack.IsSet || sounds.Lost.IsSet, Is.False);
        }

        private GameObject Make(string name)
        {
            var prefab = new GameObject(name);
            _made.Add(prefab);
            return prefab;
        }
    }
}
