using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CutsceneCatalogTests
    {
        [Test]
        public void CutscenesAreLookedUpById()
        {
            var intro = Cutscene("intro");
            var outro = Cutscene("outro");
            var catalog = new CutsceneCatalog(new[] { intro, outro });

            Assert.That(catalog.Cutscenes, Is.EqualTo(new[] { intro, outro }));
            Assert.That(catalog.Count, Is.EqualTo(2));
            Assert.That(catalog.Find("outro"), Is.SameAs(outro));
            Assert.That(catalog.TryGet("intro", out var found), Is.True);
            Assert.That(found, Is.SameAs(intro));
            Assert.That(catalog.Contains("intro"), Is.True);
        }

        [Test]
        public void AnUnknownIdFindsNothing()
        {
            var catalog = new CutsceneCatalog(new[] { Cutscene("intro") });

            Assert.That(catalog.Find("Intro"), Is.Null);
            Assert.That(catalog.Find(" intro"), Is.Null);
            Assert.That(catalog.Find(null), Is.Null);
            Assert.That(catalog.TryGet("missing", out var found), Is.False);
            Assert.That(found, Is.Null);
            Assert.That(catalog.Contains(null), Is.False);
            Assert.That(CutsceneCatalog.Empty.Count, Is.EqualTo(0));
            Assert.That(CutsceneCatalog.Empty.Find("intro"), Is.Null);
        }

        [Test]
        public void TheCatalogKeepsItsOwnCopy()
        {
            var cutscenes = new[] { Cutscene("intro") };
            var catalog = new CutsceneCatalog(cutscenes);

            cutscenes[0] = Cutscene("swapped");

            Assert.That(catalog.Cutscenes[0].Id, Is.EqualTo("intro"));
            Assert.That(catalog.Find("swapped"), Is.Null);
        }

        [Test]
        public void BadListsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => new CutsceneCatalog(null));
            Assert.Throws<ArgumentException>(() => new CutsceneCatalog(new CutsceneSpec[] { null }));

            var twice = Assert.Throws<ArgumentException>(() => new CutsceneCatalog(new[] { Cutscene("intro"), Cutscene("intro") }));
            Assert.That(twice.ParamName, Is.EqualTo("cutscenes"));
        }

        private static CutsceneSpec Cutscene(string id)
        {
            return new CutsceneSpec(id, new[] { new CameraShot("only", "a", 1f) });
        }
    }
}
