using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class ButtonGlyphCatalogTests
    {
        private ButtonGlyphCatalog _catalog;
        private Texture2D _texture;
        private Sprite _space;
        private Sprite _south;

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<ButtonGlyphCatalog>();
            _texture = new Texture2D(2, 2);
            _space = Sprite.Create(_texture, new Rect(0, 0, 2, 2), Vector2.zero);
            _south = Sprite.Create(_texture, new Rect(0, 0, 2, 2), Vector2.zero);
            _catalog.Add("key.space", _space);
            _catalog.Add("pad.south", _south);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_space);
            Object.DestroyImmediate(_south);
            Object.DestroyImmediate(_texture);
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void EachKeyGivesItsSprite()
        {
            Assert.That(_catalog.Find("key.space"), Is.SameAs(_space));
            Assert.That(_catalog.Find("pad.south"), Is.SameAs(_south));
        }

        [Test]
        public void AFoundResultGivesItsSprite()
        {
            Assert.That(_catalog.Find(ButtonGlyphResult.Found("pad.south", InputDeviceKind.Gamepad, false)), Is.SameAs(_south));
            Assert.That(_catalog.Find(ButtonGlyphResult.NotFound), Is.Null);
        }

        [Test]
        public void AnUnknownOrDifferentlySpelledKeyGivesNothing()
        {
            Assert.That(_catalog.Find("pad.north"), Is.Null);
            Assert.That(_catalog.Find("PAD.SOUTH"), Is.Null);
            Assert.That(_catalog.Find(string.Empty), Is.Null);
            Assert.That(_catalog.Find((string)null), Is.Null);
        }

        [Test]
        public void AnEntryWithoutASpriteIsSkipped()
        {
            var catalog = ScriptableObject.CreateInstance<ButtonGlyphCatalog>();
            try
            {
                catalog.Add("pad.south", null);
                catalog.Add("pad.south", _south);

                Assert.That(catalog.Find("pad.south"), Is.SameAs(_south));
            }
            finally
            {
                Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void TheCatalogLivesInTheKitPresentationFolder()
        {
            Assert.That(ButtonGlyphCatalog.ResourcePath, Is.EqualTo("Presentation/ButtonGlyphCatalog"));
        }

        [Test]
        public void TheGameContentCatalogIsUsedFirst()
        {
            Assert.That(ButtonGlyphCatalog.Load(() => _catalog), Is.SameAs(_catalog));
        }
    }
}
