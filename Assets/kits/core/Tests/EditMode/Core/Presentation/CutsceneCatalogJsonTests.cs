using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CutsceneCatalogJsonTests
    {
        private const string _source = "cutscenes.json";

        private const string _oneShot = "\"shots\": [{\"id\": \"s\", \"fromAnchorId\": \"a\", \"seconds\": 1}]";

        private static readonly string[] _expectedItemNames = { "cutscenes" };
        private static readonly string[] _expectedIds = { "intro", "outro" };

        [Test]
        public void ReadsEveryCutsceneTheWayCutsceneJsonDoes()
        {
            var catalog = CutsceneCatalogJson.Parse(
                "{\"cutscenes\": ["
                + "{\"id\": \"intro\", \"skippable\": false, \"timeScaleReason\": \"\", "
                + "\"shots\": [{\"id\": \"wide\", \"fromAnchorId\": \"cam.a\", \"seconds\": 2},"
                + " {\"id\": \"close\", \"fromAnchorId\": \"cam.b\", \"seconds\": 3, \"blend\": {\"kind\": \"Linear\", \"seconds\": 1}}],"
                + " \"subtitles\": [{\"textKey\": \"intro.line1\", \"atSeconds\": 1}]},"
                + " {\"id\": \" outro \", " + _oneShot + "}]}",
                _source);

            Assert.That(catalog.Count, Is.EqualTo(2));
            Assert.That(new[] { catalog.Cutscenes[0].Id, catalog.Cutscenes[1].Id }, Is.EqualTo(_expectedIds));

            var intro = catalog.Find("intro");
            Assert.That(intro, Is.SameAs(catalog.Cutscenes[0]));
            Assert.That(intro.Skippable, Is.False);
            Assert.That(intro.StopsTime, Is.False);
            Assert.That(intro.TotalSeconds, Is.EqualTo(5f));
            Assert.That(intro.FindShot("close").Blend.Kind, Is.EqualTo(CameraBlendKind.Linear));
            Assert.That(intro.Subtitles.Count, Is.EqualTo(1));
            Assert.That(intro.Subtitles[0].TextKey, Is.EqualTo("intro.line1"));

            var outro = catalog.Find("outro");
            Assert.That(outro.Skippable, Is.True);
            Assert.That(outro.UnskippableSeconds, Is.EqualTo(1f));
            Assert.That(outro.TimeScaleReason, Is.EqualTo("cutscene"));
        }

        [Test]
        public void AnEmptyListIsAnEmptyCatalog()
        {
            Assert.That(CutsceneCatalogJson.Parse("{\"cutscenes\": []}", _source).Cutscenes, Is.Empty);
        }

        [Test]
        public void TheItemNamesAndPathAreFixed()
        {
            Assert.That(CutsceneCatalogJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(CutsceneCatalogJson.ResourcePath, Is.EqualTo("Tuning/cutscenes"));
        }

        [Test]
        public void ABadValueNamesItsItemInsideTheList()
        {
            Assert.That(Reject("{}").Item, Is.EqualTo("cutscenes"));
            Assert.That(Reject("{\"cutscenes\": {}}").Item, Is.EqualTo("cutscenes"));
            Assert.That(Reject("{\"cutscenes\": [], \"cutscene\": []}").Item, Is.EqualTo("cutscene"));
            Assert.That(Reject("{\"cutscenes\": [{" + _oneShot + "}]}").Item, Is.EqualTo("cutscenes[0].id"));
            Assert.That(Reject("{\"cutscenes\": [{\"id\": \"intro\"}]}").Item, Is.EqualTo("cutscenes[0].shots"));
            Assert.That(Reject("{\"cutscenes\": [{\"id\": \"intro\", \"shots\": []}]}").Item, Is.EqualTo("cutscenes[0].shots"));
            Assert.That(
                Reject("{\"cutscenes\": [{\"id\": \"intro\", " + _oneShot + "}, {\"id\": \"outro\", \"shots\": [{\"id\": \"s\", \"fromAnchorId\": \"a\"}]}]}").Item,
                Is.EqualTo("cutscenes[1].shots[0].seconds"));
            Assert.That(
                Reject("{\"cutscenes\": [{\"id\": \"intro\", \"speed\": 2, " + _oneShot + "}]}").Item,
                Is.EqualTo("cutscenes[0].speed"));

            var unskippable = Reject("{\"cutscenes\": [{\"id\": \"intro\", \"unskippableSeconds\": -1, " + _oneShot + "}]}");
            Assert.That(unskippable.Item, Is.EqualTo("cutscenes[0].unskippableSeconds"));
            Assert.That(unskippable.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void TheSameIdTwiceIsRefusedAtTheSecondOne()
        {
            var twice = Reject("{\"cutscenes\": [{\"id\": \"intro\", " + _oneShot + "}, {\"id\": \"intro\", " + _oneShot + "}]}");

            Assert.That(twice.Item, Is.EqualTo("cutscenes[1].id"));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => CutsceneCatalogJson.Parse("{\"cutscenes\": [", _source));
            Assert.Throws<TuningJsonException>(() => CutsceneCatalogJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => CutsceneCatalogJson.Parse(null, _source));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => CutsceneCatalogJson.Parse(json, _source));
        }
    }
}
