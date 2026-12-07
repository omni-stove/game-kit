using System;
using System.Collections.Generic;
using System.Linq;
using GameKit.Core;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class RtsVoiceJsonTests
    {
        private const string _language =
            "'language': 'ja', 'words': [ { 'id': 'stop', 'forms': ['止まれ'] } ], "
            + "'intents': [ { 'id': 'stop', 'slots': [ { 'id': 'squad' } ], 'patterns': ['{squad}<stop>'] } ]";

        private static readonly string[] _jaAndEn = { "ja", "en" };
        private static readonly string[] _alphaForms = { "あるふぁ", "あるふぁ班" };
        private static readonly string[] _one = { "one" };

        [Test]
        public void TheShippedFileMatchesTheDefaultsAndHasJapaneseAndEnglish()
        {
            var spec = VoiceField.ShippedSpec(Content.Default);
            var expected = RtsVoiceSpec.Default;

            Assert.That(
                spec.Squads.Select(squad => (squad.Id, squad.Number, squad.NameKey)),
                Is.EqualTo(expected.Squads.Select(squad => (squad.Id, squad.Number, squad.NameKey))));
            Assert.That(spec.MaxCount, Is.EqualTo(expected.MaxCount));
            Assert.That(spec.ReplyGapSeconds, Is.EqualTo(expected.ReplyGapSeconds));
            Assert.That(spec.AlertRepeatSeconds, Is.EqualTo(expected.AlertRepeatSeconds));
            Assert.That(
                new[] { spec.AcceptedKey, spec.ArrivedKey, spec.UnderAttackKey, spec.RefusedKeyPrefix, spec.CommanderKey },
                Is.EqualTo(new[] { expected.AcceptedKey, expected.ArrivedKey, expected.UnderAttackKey, expected.RefusedKeyPrefix, expected.CommanderKey }));
            Assert.That(spec.Languages.Select(language => language.Language.Code), Is.EqualTo(_jaAndEn));
        }

        [Test]
        public void EveryShippedLanguageCoversEveryCommandSquadUnitAndBuilding()
        {
            var spec = VoiceField.ShippedSpec(Content.Default);

            foreach (var language in spec.Languages)
            {
                var code = language.Language.Code;
                Assert.That(language.Grammar.Intents.Select(intent => intent.Id), Is.EquivalentTo(VoiceSlots.Intents), code);
                Assert.That(language.Squads.Select(c => c.Id), Is.EqualTo(spec.Squads.Select(squad => squad.Id)), code);
                Assert.That(language.Units.Select(c => c.Id), Is.EquivalentTo(UnitSpec.Defaults.Items.Select(unit => unit.Id)), code);
                Assert.That(language.Buildings.Select(c => c.Id), Is.EquivalentTo(BuildingSpec.Defaults.Items.Select(building => building.Id)), code);
                Assert.That(language.AllSquads, Is.Not.Null, code);
                Assert.That(language.LastSquad, Is.Not.Null, code);
                Assert.That(language.LastTarget, Is.Not.Null, code);
            }
        }

        [Test]
        public void AnEmptyFileIsTheDefaultsWithoutAnyLanguage()
        {
            var spec = RtsVoiceJson.Parse("{}", "voice.json", UnitSpec.Defaults, BuildingSpec.Defaults);

            Assert.That(spec.Squads.Select(squad => squad.Id), Is.EqualTo(RtsVoiceSpec.Default.Squads.Select(squad => squad.Id)));
            Assert.That(spec.Languages, Is.Empty);
        }

        [Test]
        public void ALanguageReadsItsGrammarAndReadings()
        {
            var spec = RtsVoiceJson.Parse(
                Json.Of(
                    "{ 'languages': [ { " + _language + ", "
                    + "'squads': [ { 'id': 'alpha', 'reading': 'あるふぁ', 'aliases': ['アルファ班'] } ], "
                    + "'units': [ { 'id': 'soldier', 'reading': 'へいし' } ], "
                    + "'allSquads': { 'reading': 'ぜんぐん' }, 'numbers': ['one'] } ] }"),
                "voice.json",
                UnitSpec.Defaults,
                BuildingSpec.Defaults);

            var language = spec.FindLanguage(new GameLanguage("ja"));
            Assert.That(language.Grammar.FindIntent("stop"), Is.Not.Null);
            Assert.That(language.FindSquad("alpha").Forms, Is.EqualTo(_alphaForms));
            Assert.That(language.FindUnit("soldier").Reading, Is.EqualTo("へいし"));
            Assert.That(language.AllSquads.Id, Is.EqualTo(VoiceSlots.AllId));
            Assert.That(language.LastSquad, Is.Null);
            Assert.That(language.Numbers, Is.EqualTo(_one));
        }

        [TestCase("'intents': [ { 'id': 'dance', 'patterns': ['踊れ'] } ]", "languages[0].intents[0].id")]
        [TestCase("'intents': [ { 'id': 'stop', 'slots': [ { 'id': 'mood' } ], 'patterns': ['{mood}止まれ'] } ]", "languages[0].intents[0].slots[0].id")]
        [TestCase("'units': [ { 'id': 'dragon', 'reading': 'どらごん' } ]", "languages[0].units[0].id")]
        [TestCase("'buildings': [ { 'id': 'castle', 'reading': 'しろ' } ]", "languages[0].buildings[0].id")]
        [TestCase("'squads': [ { 'id': 'echo', 'reading': 'えこー' } ]", "languages")]
        [TestCase("'lastSquad': { 'reading': '' }", "languages[0].lastSquad.reading")]
        public void AWrongLanguageItemIsRefusedWhereItIsWritten(string item, string where)
        {
            var text = item.StartsWith("'intents'", StringComparison.Ordinal)
                ? "{ 'languages': [ { 'language': 'ja', " + item + " } ] }"
                : "{ 'languages': [ { " + _language + ", " + item + " } ] }";

            var e = Assert.Throws<TuningJsonException>(() => RtsVoiceJson.Parse(Json.Of(text), "voice.json", UnitSpec.Defaults, BuildingSpec.Defaults));

            Assert.That(e.Item, Is.EqualTo(where));
        }

        [Test]
        public void TwoSquadsOnOneNumberAreRefusedAtTheSquads()
        {
            var e = Assert.Throws<TuningJsonException>(() => RtsVoiceJson.Parse(
                Json.Of("{ 'squads': [ { 'id': 'alpha', 'number': 1 }, { 'id': 'bravo', 'number': 1 } ] }"),
                "voice.json",
                UnitSpec.Defaults,
                BuildingSpec.Defaults));

            Assert.That(e.Item, Is.EqualTo("squads"));
        }

        [Test]
        public void AnUnknownTopItemIsRefused()
        {
            var e = Assert.Throws<TuningJsonException>(() => RtsVoiceJson.Parse(
                Json.Of("{ 'volume': 3 }"), "voice.json", UnitSpec.Defaults, BuildingSpec.Defaults));

            Assert.That(e.Item, Is.EqualTo("volume"));
        }

        [Test]
        public void AMissingOrBrokenFileFallsBackToNoVoiceAndSaysWhy()
        {
            var problems = new List<string>();

            var missing = RtsVoiceJson.Read(new ContentSource(null, "Rts/voice"), Content.Default, problems);
            var broken = RtsVoiceJson.Read(new ContentSource("{ 'maxCount': 0 }".Replace('\'', '"'), "Rts/voice"), Content.Default, problems);

            Assert.That(missing, Is.SameAs(RtsVoiceSpec.Default));
            Assert.That(broken, Is.SameAs(RtsVoiceSpec.Default));
            Assert.That(problems, Has.Count.EqualTo(2));
            Assert.That(problems[0], Does.Contain("Rts/voice"));
            Assert.That(problems[1], Does.Contain("maxCount"));
        }
    }
}
