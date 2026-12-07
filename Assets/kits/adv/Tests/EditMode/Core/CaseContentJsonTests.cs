using System;
using GameKit.Core;
using NUnit.Framework;

namespace Adv.Core.Tests
{
    public sealed class CaseContentJsonTests
    {
        private static readonly string[] _calmAndSurprised = { "calm", "surprised" };
        private static readonly string[] _idAndType = { ChapterJson.IdItem, ChapterJson.TypeItem };
        private static readonly string[] _novelOnly = { NovelStageType.NovelId };

        [Test]
        public void EveryFileIsReadIntoOneCase()
        {
            var content = TestCase.Read();
            var catalog = content.Catalog;

            Assert.That(catalog.Characters, Has.Count.EqualTo(2));
            var detective = catalog.FindCharacter("detective");
            Assert.That(detective.NameKey, Is.EqualTo("character.detective"));
            Assert.That(detective.ExpressionIds, Is.EqualTo(_calmAndSurprised));
            Assert.That(detective.HasExpression("surprised"), Is.True);
            Assert.That(detective.HasExpression("angry"), Is.False);
            Assert.That(catalog.FindCharacter("narrator").ExpressionIds, Is.Empty, "a character without expressions has no portrait");

            var cellar = catalog.FindPlace("cellar");
            Assert.That(cellar.NameKey, Is.EqualTo("place.cellar"));
            Assert.That(cellar.DescriptionKey, Is.EqualTo("place.cellar.description"));

            Assert.That(catalog.FindEvidence("knife").DescriptionKey, Is.EqualTo("evidence.knife.description"));
            Assert.That(catalog.FindEvidence("letter").DescriptionKey, Is.Empty);
            Assert.That(catalog.Scripts.Find("opening").Commands, Has.Count.EqualTo(4));

            Assert.That(content.Chapters, Has.Count.EqualTo(2));
            var first = content.Chapters[0];
            Assert.That(first.Id, Is.EqualTo("ch1"));
            Assert.That(first.NameKey, Is.EqualTo("chapter.1"));
            Assert.That(first.Stages, Has.Count.EqualTo(2));
            Assert.That(first.Stages[1].Type, Is.EqualTo(NovelStageType.NovelId));
            Assert.That(((NovelStage)first.Stages[1].Data).ScriptId, Is.EqualTo("interlude"));
            Assert.That(((NovelStage)first.Stages[0].Data).PlaceId, Is.EqualTo("cellar"));
            Assert.That(((NovelStage)first.Stages[1].Data).PlaceId, Is.Empty, "a novel stage without placeId shows no background");
            Assert.That(first.IndexOf("interlude"), Is.EqualTo(1));
            Assert.That(content.IndexOfChapter("ch2"), Is.EqualTo(1));
        }

        [TestCase(CaseFiles.CharactersFile)]
        [TestCase(CaseFiles.PlacesFile)]
        [TestCase(CaseFiles.EvidenceFile)]
        [TestCase(CaseFiles.ScriptsFile)]
        [TestCase(CaseFiles.ChaptersFile)]
        public void BrokenJsonIsRefusedWithItsFileName(string file)
        {
            var e = Assert.Throws<TuningJsonException>(() => TestCase.Read(TestCase.Files(file, "{ \"broken\": ")));

            Assert.That(e.SourceName, Is.EqualTo("Adv/" + file + ".json"));
            Assert.That(e.Message, Does.Contain("Adv/" + file + ".json"));
        }

        [TestCase(CaseFiles.CharactersFile)]
        [TestCase(CaseFiles.ChaptersFile)]
        public void AMissingFileIsRefusedWithItsFileName(string file)
        {
            var e = Assert.Throws<TuningJsonException>(() => TestCase.Read(TestCase.Files(file, null)));

            Assert.That(e.SourceName, Is.EqualTo(TestCase.SourceOf(file)));
            Assert.That(e.Item, Is.Null);
        }

        [TestCase(CaseFiles.CharactersFile,
            "{\"characters\": [{\"id\": \"a\", \"nameKey\": \"k\"}, {\"id\": \" a \", \"nameKey\": \"k\"}]}", "characters[1].id")]
        [TestCase(CaseFiles.CharactersFile,
            "{\"characters\": [{\"id\": \"a\", \"nameKey\": \"k\", \"expressionIds\": [\"calm\", \"calm\"]}]}", "characters[0].expressionIds")]
        [TestCase(CaseFiles.PlacesFile,
            "{\"places\": [{\"id\": \"cellar\", \"nameKey\": \"k\"}, {\"id\": \"cellar\", \"nameKey\": \"k\"}]}", "places[1].id")]
        [TestCase(CaseFiles.EvidenceFile,
            "{\"evidence\": [{\"id\": \"knife\", \"nameKey\": \"k\"}, {\"id\": \"letter\", \"nameKey\": \"k\"}, {\"id\": \"knife\", \"nameKey\": \"k\"}]}",
            "evidence[2].id")]
        [TestCase(CaseFiles.ChaptersFile,
            "{\"chapters\": [{\"id\": \"ch\", \"nameKey\": \"k\", \"stages\": [{\"id\": \"s\", \"type\": \"novel\", \"scriptId\": \"opening\"}]},"
            + " {\"id\": \"ch\", \"nameKey\": \"k\", \"stages\": [{\"id\": \"s\", \"type\": \"novel\", \"scriptId\": \"opening\"}]}]}",
            "chapters[1].id")]
        [TestCase(CaseFiles.ChaptersFile,
            "{\"chapters\": [{\"id\": \"ch\", \"nameKey\": \"k\", \"stages\": [{\"id\": \"s\", \"type\": \"novel\", \"scriptId\": \"opening\"},"
            + " {\"id\": \"s\", \"type\": \"novel\", \"scriptId\": \"interlude\"}]}]}",
            "chapters[0].stages[1].id")]
        public void AnIdUsedTwiceIsRefusedWhereItIsWrittenAgain(string file, string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => TestCase.Read(TestCase.Files(file, json)));

            Assert.That(e.SourceName, Is.EqualTo(TestCase.SourceOf(file)));
            Assert.That(e.Item, Is.EqualTo(item));
        }

        [TestCase(CaseFiles.ChaptersFile,
            "{\"chapters\": [{\"id\": \"ch\", \"nameKey\": \"k\", \"stages\": [{\"id\": \"s\", \"type\": \"novel\", \"scriptId\": \"missing\"}]}]}",
            "chapters[0].stages[0].scriptId")]
        [TestCase(CaseFiles.ChaptersFile,
            "{\"chapters\": [{\"id\": \"ch\", \"nameKey\": \"k\", \"stages\": [{\"id\": \"s\", \"type\": \"novel\", \"scriptId\": \"opening\", \"placeId\": \"attic\"}]}]}",
            "chapters[0].stages[0].placeId")]
        [TestCase(CaseFiles.ChaptersFile,
            "{\"chapters\": [{\"id\": \"ch\", \"nameKey\": \"k\", \"stages\": [{\"id\": \"s\", \"type\": \"trial\"}]}]}",
            "chapters[0].stages[0].type")]
        [TestCase(CaseFiles.ScriptsFile,
            "{\"scripts\": [{\"id\": \"opening\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"l\"}, {\"type\": \"give\", \"itemId\": \"gun\"}]},"
            + " {\"id\": \"interlude\", \"commands\": []}, {\"id\": \"epilogue\", \"commands\": []}]}",
            "scripts[0].commands[1].itemId")]
        [TestCase(CaseFiles.ScriptsFile,
            "{\"scripts\": [{\"id\": \"opening\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"l\"}, {\"type\": \"line\", \"speakerId\": \"stranger\", \"lineKey\": \"m\"}]},"
            + " {\"id\": \"interlude\", \"commands\": []}, {\"id\": \"epilogue\", \"commands\": []}]}",
            "scripts[0].commands[1].speakerId")]
        public void AReferenceToAnUnknownIdIsRefusedWhereItIsWritten(string file, string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => TestCase.Read(TestCase.Files(file, json)));

            Assert.That(e.SourceName, Is.EqualTo(TestCase.SourceOf(file)));
            Assert.That(e.Item, Is.EqualTo(item));
        }

        [TestCase("{\"chapters\": []}", "chapters")]
        [TestCase("{\"chapters\": [{\"id\": \"ch\", \"nameKey\": \"k\", \"stages\": []}]}", "chapters[0].stages")]
        [TestCase("{\"chapters\": [{\"id\": \"ch\", \"nameKey\": \"k\"}]}", "chapters[0].stages")]
        [TestCase("{\"chapters\": [{\"id\": \"ch\", \"stages\": [{\"id\": \"s\", \"type\": \"novel\", \"scriptId\": \"opening\"}]}]}", "chapters[0].nameKey")]
        [TestCase("{\"chapters\": [{\"id\": \"ch\", \"nameKey\": \"k\", \"stages\": [{\"id\": \"s\", \"type\": \"novel\", \"script\": \"opening\"}]}]}",
            "chapters[0].stages[0].script")]
        [TestCase("{\"chapters\": [{\"id\": \"ch\", \"nameKey\": \"k\", \"stages\": [{\"id\": \"s\", \"type\": \"novel\"}]}]}",
            "chapters[0].stages[0].scriptId")]
        public void AChapterWithoutWhatItNeedsIsRefusedAtTheItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => TestCase.Read(TestCase.Files(CaseFiles.ChaptersFile, json)));

            Assert.That(e.SourceName, Is.EqualTo(TestCase.SourceOf(CaseFiles.ChaptersFile)));
            Assert.That(e.Item, Is.EqualTo(item));
        }

        [Test]
        public void AStageTypeAddedByTheGameReadsItsOwnItemsAndChecksItsReferences()
        {
            var types = StageTypeSets.Default.With(new HeldStageType());
            var chapters = "{\"chapters\": [{\"id\": \"ch\", \"nameKey\": \"k\", \"stages\": ["
                + "{\"id\": \"search\", \"type\": \"held\", \"placeId\": \"cellar\"}]}]}";

            var content = TestCase.Read(TestCase.Files(CaseFiles.ChaptersFile, chapters), types);

            Assert.That(content.Chapters[0].Stages[0].Data, Is.EqualTo("cellar"));

            var unknown = chapters.Replace("\"cellar\"", "\"attic\"", StringComparison.Ordinal);
            var e = Assert.Throws<TuningJsonException>(() => TestCase.Read(TestCase.Files(CaseFiles.ChaptersFile, unknown), types));
            Assert.That(e.Item, Is.EqualTo("chapters[0].stages[0].placeId"));

            Assert.Throws<TuningJsonException>(
                () => TestCase.Read(TestCase.Files(CaseFiles.ChaptersFile, chapters)), "the default stage types do not know the held stage");
        }

        [Test]
        public void AStageTypeCannotTakeTheItemsTheChapterReads()
        {
            var e = Assert.Throws<ArgumentException>(() => StageTypeSets.Default.With(new ClashingStageType()));

            Assert.That(e.Message, Does.StartWith("the stage type 'clash' cannot have its own 'type' item"));
            Assert.That(StageTypeSets.ReservedItems, Is.EqualTo(_idAndType));
            Assert.That(StageTypeSets.Default.Ids, Is.EqualTo(_novelOnly));
        }

        [Test]
        public void AMissingFileIsRefusedWithTheFolderItBelongsIn()
        {
            var e = Assert.Throws<TuningJsonException>(() => TestCase.Read(TestCase.Files(CaseFiles.PlacesFile, null)));

            Assert.That(e.Message, Does.Contain("'Adv/places.json' was not found; an adventure needs every file under Resources/Adv"));
        }

        [Test]
        public void ContentBuiltInCodeIsCheckedLikeTheJson()
        {
            var catalog = TestCase.Read().Catalog;
            var stage = new StageSpec("s", NovelStageType.NovelId, new NovelStage("missing"));

            Assert.Throws<ArgumentException>(() => new CaseContent(catalog, new[] { new ChapterSpec("ch", "k", new[] { stage }) }));
            var unknownPlace = new StageSpec("s", NovelStageType.NovelId, new NovelStage("opening", "attic"));
            Assert.Throws<ArgumentException>(() => new CaseContent(catalog, new[] { new ChapterSpec("ch", "k", new[] { unknownPlace }) }));
            Assert.Throws<ArgumentException>(() => new CaseContent(catalog, Array.Empty<ChapterSpec>()));
        }

        private sealed class ClashingStageType : IStageType
        {
            private static readonly string[] _itemNames = { ChapterJson.TypeItem };

            public string Id => "clash";

            public System.Collections.Generic.IReadOnlyList<string> ItemNames => _itemNames;

            public object Read(ServerDataJson.Fields fields) => null;

            public void Check(StageCheck check)
            {
            }

            public IStageRun Begin(StageSpec stage, CaseProgress progress, int position) => null;
        }
    }
}
