using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class TextTableLoaderSingleTests
    {
        private const string Tag = "[TestStrings]";

        private TextAsset _asset;

        [TearDown]
        public void TearDown()
        {
            if (_asset != null)
            {
                Object.DestroyImmediate(_asset);
            }
        }

        [Test]
        public void ATableIsReadFromTheAsset()
        {
            var table = TextTableLoader.LoadSingle(Asset("{\"game.title\": \"Library\"}"), Tag);

            Assert.That(table, Is.Not.Null);
            Assert.That(table.Get("game.title"), Is.EqualTo("Library"));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void NoAssetGivesNoTableWithoutALog()
        {
            Assert.That(TextTableLoader.LoadSingle(null, Tag), Is.Null);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ABrokenTableIsLoggedAndTheKeysAreShown()
        {
            LogAssert.Expect(
                LogType.Error,
                new Regex("^" + Regex.Escape(Tag + " the strings 'broken-strings' could not be read (") + ".+" + Regex.Escape("); showing the keys instead") + "$"));

            Assert.That(TextTableLoader.LoadSingle(Asset("{not json"), Tag), Is.Null);
        }

        [Test]
        public void TheLogNeedsATag()
        {
            Assert.Throws<ArgumentNullException>(() => TextTableLoader.LoadSingle(null, null));
        }

        private TextAsset Asset(string text)
        {
            _asset = new TextAsset(text) { name = "broken-strings" };
            return _asset;
        }
    }
}
