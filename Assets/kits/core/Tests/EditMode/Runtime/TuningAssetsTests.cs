using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class TuningAssetsTests
    {
        private const string Path = "GameKitRuntimeTests/tuning";
        private const int Fallback = -1;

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
        public void TheFieldIsReadUnderItsOwnNameWithoutAskingResources()
        {
            var field = Json("field-tuning", "abc");
            var asked = 0;
            var released = 0;

            var source = TuningAssets.Read(field, Path, _ => { asked++; return null; }, _ => released++);

            Assert.That(source.Found, Is.True);
            Assert.That(source.Text, Is.EqualTo("abc"));
            Assert.That(source.Name, Is.EqualTo("field-tuning"));
            Assert.That(asked, Is.EqualTo(0));
            Assert.That(released, Is.EqualTo(0), "the field's asset belongs to the scene and is not unloaded");
        }

        [Test]
        public void AnEmptyFieldReadsResourcesUnderTheResourcesPathAndReleasesWhatItLoaded()
        {
            var loaded = Json("tuning", "from resources");
            string asked = null;
            TextAsset released = null;

            var source = TuningAssets.Read(null, Path, path => { asked = path; return loaded; }, asset => released = asset);

            Assert.That(asked, Is.EqualTo(Path));
            Assert.That(source.Text, Is.EqualTo("from resources"));
            Assert.That(source.Name, Is.EqualTo("Resources/" + Path + ".json"));
            Assert.That(released, Is.SameAs(loaded));
        }

        [Test]
        public void ADestroyedFieldCountsAsEmpty()
        {
            var destroyed = new TextAsset("gone");
            Object.DestroyImmediate(destroyed);
            var loaded = Json("tuning", "from resources");

            var source = TuningAssets.Read(destroyed, Path, _ => loaded);

            Assert.That(source.Text, Is.EqualTo("from resources"));
        }

        [Test]
        public void NothingAnywhereGivesASourceWithoutText()
        {
            var source = TuningAssets.Read(null, Path, _ => null, _ => Assert.Fail("nothing was loaded, so nothing is released"));

            Assert.That(source.Found, Is.False);
            Assert.That(source.Name, Is.EqualTo("Resources/" + Path + ".json"));
            Assert.That(TuningAssets.Read(null, "GameKitRuntimeTests/NoSuchTuning").Found, Is.False);
        }

        [Test]
        public void ReadOrParsesFallsBackQuietlyWhenMissingAndReportsWhenRejected()
        {
            var rejected = new List<string>();

            Assert.That(TuningAssets.ReadOr("four", "file", Parse, Fallback, rejected.Add), Is.EqualTo(4));
            Assert.That(TuningAssets.ReadOr(null, "file", Parse, Fallback, rejected.Add), Is.EqualTo(Fallback));
            Assert.That(rejected, Is.Empty, "a missing file is not an error");

            Assert.That(TuningAssets.ReadOr("bad", "file", Parse, Fallback, rejected.Add), Is.EqualTo(Fallback));
            Assert.That(rejected, Is.EqualTo(new[] { "file is broken" }));
        }

        [Test]
        public void LoadReadsTheFieldAndParsesIt()
        {
            var rejected = new List<string>();

            Assert.That(TuningAssets.Load(Json("field-tuning", "seven"), Path, Parse, Fallback, rejected.Add), Is.EqualTo(5));
            Assert.That(TuningAssets.Load(Json("field-tuning", "bad"), Path, Parse, Fallback, rejected.Add), Is.EqualTo(Fallback));
            Assert.That(rejected, Is.EqualTo(new[] { "field-tuning is broken" }));
        }

        [Test]
        public void ItRefusesMissingParts()
        {
            Assert.Throws<ArgumentNullException>(() => TuningAssets.Read(null, Path, null));
            Assert.Throws<ArgumentNullException>(() => TuningAssets.Read(null, Path, _ => null, null));
            Assert.Throws<ArgumentException>(() => TuningAssets.Read(null, " ", _ => null));
            Assert.Throws<ArgumentNullException>(() => TuningAssets.ReadOr("x", "file", Parse, Fallback, null));
            Assert.Throws<ArgumentNullException>(() => TuningAssets.ReadOr<int>("x", "file", null, Fallback, _ => { }));
        }

        private static int Parse(string text, string sourceName)
        {
            if (text == "bad")
            {
                throw new TuningJsonException(sourceName, null, sourceName + " is broken");
            }

            return text.Length;
        }

        private TextAsset Json(string name, string text)
        {
            var asset = new TextAsset(text) { name = name };
            _created.Add(asset);
            return asset;
        }
    }
}
