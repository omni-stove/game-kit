using System;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class KitDataPathsTests
    {
        private TextAsset _asset;

        [TearDown]
        public void TearDown()
        {
            if (_asset != null)
            {
                Object.DestroyImmediate(_asset);
                _asset = null;
            }
        }

        [TestCase("Rpg", "Rpg/")]
        [TestCase("Rpg/", "Rpg/")]
        [TestCase("Rpg///", "Rpg/")]
        [TestCase(@"Game\Rpg", "Game/Rpg/")]
        [TestCase(@"Game\Rpg\", "Game/Rpg/")]
        [TestCase("  Game/Rpg  ", "Game/Rpg/")]
        public void TheFolderEndsWithOneSlash(string folder, string expected)
        {
            Assert.That(KitDataPaths.Folder(folder), Is.EqualTo(expected));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("/")]
        [TestCase(@"\\")]
        public void AnEmptyFolderIsRefused(string folder)
        {
            var error = Assert.Throws<ArgumentException>(() => KitDataPaths.Folder(folder));

            Assert.That(error.ParamName, Is.EqualTo("folder"));
        }

        [TestCase("Rpg", "input", "Rpg/input")]
        [TestCase(@"Game\Rpg\", "strings", "Game/Rpg/strings")]
        [TestCase(" Adv/ ", "characters", "Adv/characters")]
        public void PathInJoinsTheFolderAndTheFile(string folder, string file, string expected)
        {
            Assert.That(KitDataPaths.PathIn(folder, file), Is.EqualTo(expected));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void AnEmptyFileIsRefused(string file)
        {
            var error = Assert.Throws<ArgumentException>(() => KitDataPaths.PathIn("Rpg", file));

            Assert.That(error.ParamName, Is.EqualTo("file"));
        }

        [Test]
        public void PathInRefusesAnEmptyFolder()
        {
            var error = Assert.Throws<ArgumentException>(() => KitDataPaths.PathIn(" ", "input"));

            Assert.That(error.ParamName, Is.EqualTo("folder"));
        }

        [Test]
        public void ASetAssetIsReadWithItsName()
        {
            _asset = new TextAsset("{\"a\": 1}") { name = "my-tuning" };

            var source = KitDataPaths.Source(_asset, "Platformer/tuning");

            Assert.That(source.Found, Is.True);
            Assert.That(source.Text, Is.EqualTo("{\"a\": 1}"));
            Assert.That(source.Name, Is.EqualTo("my-tuning"));
        }

        [Test]
        public void AnEmptyAssetPointsAtTheResourcesFile()
        {
            var source = KitDataPaths.Source(null, "Platformer/tuning");

            Assert.That(source.Found, Is.False);
            Assert.That(source.Text, Is.Null);
            Assert.That(source.Name, Is.EqualTo("Resources/Platformer/tuning.json"));
        }

        [Test]
        public void ADestroyedAssetCountsAsEmpty()
        {
            var asset = new TextAsset("{}") { name = "gone" };
            Object.DestroyImmediate(asset);

            var source = KitDataPaths.Source(asset, "Platformer/rooms");

            Assert.That(source.Found, Is.False);
            Assert.That(source.Name, Is.EqualTo("Resources/Platformer/rooms.json"));
        }

        [Test]
        public void TheSourceNameHasTheResourcesFolderAndTheExtension()
        {
            Assert.That(KitDataPaths.SourceName("Rts/voice"), Is.EqualTo("Resources/Rts/voice.json"));
            Assert.Throws<ArgumentException>(() => KitDataPaths.SourceName(""));
        }
    }
}
