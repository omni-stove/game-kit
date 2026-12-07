using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class DataFileSetTests
    {
        private const string MissingFolder = "GameKitDataFileSetTests/Missing";

        private static readonly string[] _names = { "characters", "places", "input" };

        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
        }

        [Test]
        public void ANewSetHasEveryNameEmpty()
        {
            var files = new DataFileSet(_names);

            Assert.That(files.Names, Is.EqualTo(_names));
            foreach (var name in _names)
            {
                Assert.That(files.Contains(name), Is.True);
                Assert.That(files.Get(name), Is.Null);
                Assert.That(files.IsSet(name), Is.False);
            }
        }

        [Test]
        public void TheNamesAreCopied()
        {
            var names = new List<string>(_names);
            var files = new DataFileSet(names);
            names.Add("extra");

            Assert.That(files.Names.Count, Is.EqualTo(3));
            Assert.That(files.Contains("extra"), Is.False);
        }

        [Test]
        public void NullNamesAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => new DataFileSet(null));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void AnEmptyNameIsRefused(string name)
        {
            Assert.Throws<ArgumentException>(() => new DataFileSet(new[] { "characters", name }));
        }

        [Test]
        public void ARepeatedNameIsRefused()
        {
            var error = Assert.Throws<ArgumentException>(() => new DataFileSet(new[] { "characters", "characters" }));

            Assert.That(error.Message, Does.StartWith("the data file 'characters' is named more than once"));
        }

        [Test]
        public void ASetFileIsReadBack()
        {
            var asset = Text("characters-of-my-game");
            var files = new DataFileSet(_names).Set("characters", asset);

            Assert.That(files.Get("characters"), Is.SameAs(asset));
            Assert.That(files["characters"], Is.SameAs(asset));
            Assert.That(files.IsSet("characters"), Is.True);
            Assert.That(files.Get("places"), Is.Null);
        }

        [Test]
        public void TheIndexerSetsAFile()
        {
            var asset = Text("places");
            var files = new DataFileSet(_names);

            files["places"] = asset;

            Assert.That(files.Get("places"), Is.SameAs(asset));
        }

        [Test]
        public void AnUnknownNameIsRefused()
        {
            var files = new DataFileSet(_names);

            var error = Assert.Throws<ArgumentException>(() => files.Get("chapters"));
            Assert.That(error.Message, Does.StartWith("'chapters' is not one of the data files: characters, places, input"));
            Assert.Throws<ArgumentException>(() => files.Set("chapters", null));
            Assert.Throws<ArgumentNullException>(() => files.Get(null));
            Assert.That(files.Contains("chapters"), Is.False);
            Assert.That(files.Contains(null), Is.False);
        }

        [Test]
        public void ADestroyedFileReadsAsEmpty()
        {
            var asset = Text("gone");
            var files = new DataFileSet(_names).Set("input", asset);
            Object.DestroyImmediate(asset);

            Assert.That(ReferenceEquals(files.Get("input"), null), Is.True);
            Assert.That(files.IsSet("input"), Is.False);
        }

        [Test]
        public void OrPrefersTheFirstAsset()
        {
            var first = Text("first");
            var second = Text("second");

            Assert.That(DataFileSet.Or(first, second), Is.SameAs(first));
            Assert.That(DataFileSet.Or(null, second), Is.SameAs(second));
            Assert.That(DataFileSet.Or(null, null), Is.Null);
        }

        [Test]
        public void OrSkipsDestroyedAssets()
        {
            var destroyed = Text("destroyed");
            var fallback = Text("fallback");
            Object.DestroyImmediate(destroyed);

            Assert.That(DataFileSet.Or(destroyed, fallback), Is.SameAs(fallback));
            Assert.That(ReferenceEquals(DataFileSet.Or(null, destroyed), null), Is.True);
        }

        [Test]
        public void OrFillsOnlyTheEmptyFiles()
        {
            var mine = Text("my-characters");
            var kitCharacters = Text("kit-characters");
            var kitPlaces = Text("kit-places");
            var files = new DataFileSet(_names).Set("characters", mine);
            var kit = new DataFileSet(_names).Set("characters", kitCharacters).Set("places", kitPlaces);

            var filled = files.Or(kit);

            Assert.That(filled, Is.Not.SameAs(files));
            Assert.That(filled.Get("characters"), Is.SameAs(mine));
            Assert.That(filled.Get("places"), Is.SameAs(kitPlaces));
            Assert.That(filled.Get("input"), Is.Null);
            Assert.That(files.Get("places"), Is.Null, "the original set is left as it was");
        }

        [Test]
        public void OrWithNoFallbackCopiesTheSet()
        {
            var mine = Text("my-places");
            var files = new DataFileSet(_names).Set("places", mine);

            var copy = files.Or(null);

            Assert.That(copy, Is.Not.SameAs(files));
            Assert.That(copy.Names, Is.EqualTo(_names));
            Assert.That(copy.Get("places"), Is.SameAs(mine));
        }

        [Test]
        public void OrIgnoresNamesTheFallbackDoesNotHave()
        {
            var other = new DataFileSet(new[] { "places", "music" }).Set("places", Text("other-places")).Set("music", Text("music"));
            var files = new DataFileSet(_names);

            var filled = files.Or(other);

            Assert.That(filled.Names, Is.EqualTo(_names));
            Assert.That(filled.Get("places").name, Is.EqualTo("other-places"));
            Assert.That(filled.Contains("music"), Is.False);
        }

        [Test]
        public void FromResourcesLeavesMissingFilesEmpty()
        {
            var files = DataFileSet.FromResources(MissingFolder, _names);

            Assert.That(files.Names, Is.EqualTo(_names));
            foreach (var name in _names)
            {
                Assert.That(files.Get(name), Is.Null);
            }
        }

        [Test]
        public void FromResourcesRefusesAnEmptyFolder()
        {
            Assert.Throws<ArgumentException>(() => DataFileSet.FromResources(" ", _names));
        }

        [Test]
        public void WithResourcesKeepsTheSetFiles()
        {
            var mine = Text("my-input");
            var files = new DataFileSet(_names).Set("input", mine);

            var filled = files.WithResources(MissingFolder);

            Assert.That(filled.Get("input"), Is.SameAs(mine));
            Assert.That(filled.Get("characters"), Is.Null);
        }

        [Test]
        public void TheSourceOfASetFileIsItsText()
        {
            var files = new DataFileSet(_names).Set("characters", Text("my-characters", "{\"characters\": []}"));

            var source = files.Source("characters", "Adv");

            Assert.That(source.Found, Is.True);
            Assert.That(source.Text, Is.EqualTo("{\"characters\": []}"));
            Assert.That(source.Name, Is.EqualTo("my-characters"));
        }

        [Test]
        public void TheSourceOfAnEmptyFilePointsAtTheKitFile()
        {
            var source = new DataFileSet(_names).Source("places", @"Adv\");

            Assert.That(source.Found, Is.False);
            Assert.That(source.Name, Is.EqualTo("Resources/Adv/places.json"));
        }

        private TextAsset Text(string name, string text = "{}")
        {
            var asset = new TextAsset(text) { name = name };
            _created.Add(asset);
            return asset;
        }
    }
}
