using GameKit.Runtime;
using NUnit.Framework;
using Rpg.Core;
using Rpg.Runtime;
using UnityEngine;

namespace Rpg.Tests
{
    public sealed class LookTests
    {
        private Texture2D _texture;
        private Sprite _down;
        private Sprite _left;

        [SetUp]
        public void SetUp()
        {
            _texture = new Texture2D(4, 4);
            _down = Sprite.Create(_texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0f), 4f);
            _left = Sprite.Create(_texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0f), 4f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_down);
            Object.DestroyImmediate(_left);
            Object.DestroyImmediate(_texture);
        }

        [Test]
        public void SpritesAreFoundByTheirVisualId()
        {
            var look = new Look(
                tiles: new[] { new LookEntry<Sprite>("wall", _down) },
                things: new[] { new LookEntry<Sprite>("sign", _left) },
                walkers: new[] { new WalkerLookEntry("hero", _down, null, _left, null) });

            Assert.That(look.TileSprite("wall"), Is.SameAs(_down));
            Assert.That(look.TileSprite("floor"), Is.Null);
            Assert.That(look.TileSprite(string.Empty), Is.Null);
            Assert.That(look.ThingSprite("sign"), Is.SameAs(_left));
            Assert.That(look.WalkerSprite("hero", FieldDirection.Left), Is.SameAs(_left));
            Assert.That(look.WalkerSprite("hero", FieldDirection.Up), Is.SameAs(_down), "a missing direction falls back to facing down");
            Assert.That(look.WalkerSprite("mage", FieldDirection.Down), Is.Null);
        }

        [Test]
        public void AnOpenedChestWithoutItsOwnSpriteKeepsTheClosedOne()
        {
            var look = new Look(chests: new[] { new ChestLookEntry("box", _down, null), new ChestLookEntry("crate", _down, _left) });

            Assert.That(look.ChestSprite("box", false), Is.SameAs(_down));
            Assert.That(look.ChestSprite("box", true), Is.SameAs(_down));
            Assert.That(look.ChestSprite("crate", true), Is.SameAs(_left));
            Assert.That(look.ChestSprite("barrel", false), Is.Null);
        }

        [Test]
        public void SizesAndSecondsThatCannotBeUsedFallBack()
        {
            var look = new Look(cellSize: 0f, viewHeight: float.NaN, walkSeconds: -1f, cameraDistance: -3f);

            Assert.That(look.CellSize, Is.EqualTo(Look.DefaultCellSize));
            Assert.That(look.ViewHeight, Is.EqualTo(Look.DefaultViewHeight));
            Assert.That(look.WalkSeconds, Is.Zero);
            Assert.That(look.CameraDistance, Is.EqualTo(Look.DefaultCameraDistance));
        }

        [Test]
        public void MapMusicFallsBackToTheDefaultMusic()
        {
            var town = AudioClip.Create("town", 16, 1, 8000, false);
            var field = AudioClip.Create("field", 16, 1, 8000, false);
            try
            {
                var sounds = new Sounds(music: field, mapMusic: new[] { new LookEntry<AudioClip>("town", town), new LookEntry<AudioClip>("cave", null) });

                Assert.That(sounds.MusicFor("town").Asset, Is.SameAs(town));
                Assert.That(sounds.MusicFor("cave").Asset, Is.SameAs(field));
                Assert.That(sounds.MusicFor(string.Empty).Asset, Is.SameAs(field));
            }
            finally
            {
                Object.DestroyImmediate(town);
                Object.DestroyImmediate(field);
            }
        }
    }
}
