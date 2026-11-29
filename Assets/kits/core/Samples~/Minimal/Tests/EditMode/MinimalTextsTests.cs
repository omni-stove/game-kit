using System;
using System.Collections.Generic;
using System.Linq;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Samples.Minimal.Tests
{
    public sealed class MinimalTextsTests
    {
        private static readonly string[] _languages = { "ja", "en" };

        private Func<GameLanguageList> _sourceBefore;
        private string _key;

        [SetUp]
        public void SetUp()
        {
            _sourceBefore = GameLanguages.Source;
            _key = "GameKit.Minimal.Tests.Language." + Guid.NewGuid().ToString("N");
        }

        [TearDown]
        public void TearDown()
        {
            GameLanguages.Use(_sourceBefore);
            PlayerPrefs.DeleteKey(_key);
            PlayerPrefs.Save();
        }

        [Test]
        public void EveryLanguageHasEveryKeyWithTheSamePlaceholders()
        {
            var tables = _languages.ToDictionary(code => code, Table);
            var keys = tables["ja"].Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();

            Assert.That(tables["en"].Keys.OrderBy(k => k, StringComparer.Ordinal), Is.EqualTo(keys), "ja and en list the same keys");
            foreach (var key in MinimalTextKeys.All.Append(MinimalSpec.DefaultTrophyNameKey))
            {
                Assert.That(keys, Has.Member(key), "every key the sample reads is in the tables");
            }

            foreach (var key in keys)
            {
                Assert.That(
                    StringTable.PlaceholdersOf(tables["en"].Get(key)),
                    Is.EqualTo(StringTable.PlaceholdersOf(tables["ja"].Get(key))),
                    key);
            }
        }

        [Test]
        public void TheLanguageListNamesJapaneseAndEnglish()
        {
            var lists = Resources.LoadAll<TextAsset>(MinimalResources.LanguageListFolder)
                .Select(a => new KeyValuePair<string, string>(a.name, a.text))
                .ToArray();

            Assert.That(GameLanguageList.TryRead(lists, null, out var list, out var error), Is.True, error);
            Assert.That(list.Languages.Select(l => l.Code), Is.EqualTo(_languages));
            Assert.That(list.OtherSystemLanguages, Is.EqualTo(GameLanguage.English));
        }

        [Test]
        public void TheLanguageListGivesEnglishOneAndOtherAndBothLanguagesTheirFormats()
        {
            var lists = Resources.LoadAll<TextAsset>(MinimalResources.LanguageListFolder)
                .Select(a => new KeyValuePair<string, string>(a.name, a.text))
                .ToArray();
            var warnings = new List<string>();

            Assert.That(GameLanguageList.TryRead(lists, warnings.Add, out var list, out var error), Is.True, error);
            Assert.That(warnings, Is.Empty);
            var english = list.RulesOf(GameLanguage.English);
            var japanese = list.RulesOf(GameLanguage.Japanese);
            Assert.That(english.PluralOf(1), Is.EqualTo(PluralCategory.One));
            Assert.That(english.PluralOf(2), Is.EqualTo(PluralCategory.Other));
            Assert.That(japanese.PluralOf(1), Is.EqualTo(PluralCategory.Other));
            Assert.That(english.FormatNumber(12500), Is.EqualTo("12,500"));
            Assert.That(english.FormatDate(new System.DateTime(2026, 11, 29), LanguageRules.ShortDateSpec), Is.EqualTo("11/29/2026"));
            Assert.That(japanese.FormatDate(new System.DateTime(2026, 11, 29), LanguageRules.ShortDateSpec), Is.EqualTo("2026/11/29"));
        }

        [Test]
        public void TheChosenLanguageIsTheOneTheNextStartUses()
        {
            var texts = new MinimalTexts(_key);
            texts.Select(GameLanguage.Japanese);

            var restarted = new MinimalTexts(_key);

            Assert.That(restarted.Language, Is.EqualTo(GameLanguage.Japanese));
            Assert.That(restarted.Table.Get(MinimalTextKeys.TimeUp), Is.EqualTo("時間切れ"));

            restarted.Select(GameLanguage.English);

            var again = new MinimalTexts(_key);
            Assert.That(again.Language, Is.EqualTo(GameLanguage.English));
            Assert.That(again.Table.Get(MinimalTextKeys.TimeUp), Is.EqualTo("Time is up"));
            Assert.That(PlayerPrefs.GetString(_key), Is.EqualTo("en"));
        }

        [Test]
        public void SwitchingGoesRoundTheLanguagesThatHaveStrings()
        {
            var texts = new MinimalTexts(_key);
            texts.Select(GameLanguage.Japanese);

            Assert.That(texts.Available.Select(l => l.Code), Is.EquivalentTo(_languages));
            var seen = new List<string> { texts.Language.Code };
            for (var i = 0; i < texts.Available.Count; i++)
            {
                seen.Add(texts.SelectNext().Code);
            }

            Assert.That(seen.First(), Is.EqualTo("ja"));
            Assert.That(seen.Last(), Is.EqualTo("ja"), "switching as many times as there are languages comes back");
            Assert.That(seen.Distinct(), Is.EquivalentTo(_languages));
            Assert.That(new MinimalTexts(_key).Language, Is.EqualTo(texts.Language), "every switch is saved");
        }

        [Test]
        public void TheSampleKeepsItsOwnLanguageKey()
        {
            Assert.That(MinimalTexts.DefaultLanguageKey, Is.Not.EqualTo(GameKit.Runtime.LanguagePreferenceStore.DefaultKey));
            Assert.That(new MinimalTexts(_key).Store.LegacyKey, Is.Null);
        }

        private static StringTable Table(string code)
        {
            var assets = Resources.LoadAll<TextAsset>(MinimalResources.LocalizationFolder + "/" + code);
            Assert.That(assets, Is.Not.Empty, "Resources/" + MinimalResources.LocalizationFolder + "/" + code);
            var tables = new List<StringTable>();
            foreach (var asset in assets)
            {
                Assert.That(StringTable.TryParse(asset.text, null, out var table, out var error), Is.True, asset.name + ": " + error);
                tables.Add(table);
            }

            return StringTable.Merge(tables);
        }
    }
}
