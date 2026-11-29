using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameKit.Runtime.Tests
{
    public sealed class TextTableLoaderTests
    {
        // Resources に無いフォルダーにして、外から渡した層だけで確かめる。
        private const string Strings = "GameKitTests/Missing/Strings";
        private const string Layers = "GameKitTests/Missing/Localization";
        private const string Lists = "GameKitTests/Missing/Languages";
        private const string Tag = "[TestText]";

        private Func<GameLanguageList> _sourceBefore;
        private string _key;

        [SetUp]
        public void SetUp()
        {
            _sourceBefore = GameLanguages.Source;
            _key = "GameKit.Tests.Language." + Guid.NewGuid().ToString("N");
        }

        [TearDown]
        public void TearDown()
        {
            GameLanguages.Use(_sourceBefore);
            PlayerPrefs.DeleteKey(_key);
            PlayerPrefs.Save();
        }

        [Test]
        public void TheFoldersAndTheFallbackAreTheOnesPassedIn()
        {
            var loader = Loader(GameLanguage.English);

            Assert.That(loader.ResourceFolder, Is.EqualTo(Strings));
            Assert.That(loader.LayerFolder, Is.EqualTo(Layers));
            Assert.That(loader.LanguageListFolder, Is.EqualTo(Lists));
            Assert.That(loader.FallbackLanguage, Is.EqualTo(GameLanguage.English));
            Assert.That(loader.LogTag, Is.EqualTo(Tag));
            Assert.That(loader.ResourcePathOf(GameLanguage.Japanese), Is.EqualTo(Strings + "/ja"));
            Assert.That(loader.LayerFolderOf(GameLanguage.English), Is.EqualTo(Layers + "/en"));
        }

        [Test]
        public void RejectsMissingFoldersAnUndefinedFallbackAndANullTag()
        {
            Assert.Throws<ArgumentNullException>(() => new TextTableLoader(null, Layers, Lists, GameLanguage.Japanese));
            Assert.Throws<ArgumentException>(() => new TextTableLoader(" ", Layers, Lists, GameLanguage.Japanese));
            Assert.Throws<ArgumentNullException>(() => new TextTableLoader(Strings, null, Lists, GameLanguage.Japanese));
            Assert.Throws<ArgumentException>(() => new TextTableLoader(Strings, string.Empty, Lists, GameLanguage.Japanese));
            Assert.Throws<ArgumentNullException>(() => new TextTableLoader(Strings, Layers, null, GameLanguage.Japanese));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TextTableLoader(Strings, Layers, Lists, default));
            Assert.Throws<ArgumentNullException>(() => new TextTableLoader(Strings, Layers, Lists, GameLanguage.Japanese, null, null));
        }

        [Test]
        public void TheContentLayersComeAfterTheResourcesAndWinForTheSameKey()
        {
            var loader = Loader(GameLanguage.Japanese, language => language == GameLanguage.Japanese
                ? new[] { Layer("first", "{\"a\":\"1\",\"b\":\"1\"}"), Layer("second", "{\"b\":\"2\"}") }
                : null);

            Assert.That(loader.ReadLayers(GameLanguage.Japanese).Select(l => l.Key), Is.EqualTo(new[] { "first", "second" }));
            Assert.That(loader.ReadResources(GameLanguage.Japanese).Select(l => l.Key), Is.EqualTo(new[] { "first", "second" }));
            Assert.That(loader.ReadLayers(GameLanguage.English), Is.Empty, "a null content result reads as no layers");

            var table = loader.TableOf(GameLanguage.Japanese);
            Assert.That(table.Get("a"), Is.EqualTo("1"));
            Assert.That(table.Get("b"), Is.EqualTo("2"));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void WithoutContentLayersOnlyTheResourcesAreRead()
        {
            var loader = new TextTableLoader(Strings, Layers, Lists, GameLanguage.Japanese);

            Assert.That(loader.ReadResources(GameLanguage.Japanese), Is.Empty);
            Assert.That(loader.LogTag, Is.EqualTo(TextTableLoader.DefaultLogTag));
        }

        [Test]
        public void TableOfKeepsTheTableUntilReload()
        {
            var reads = 0;
            var loader = Loader(GameLanguage.Japanese, _ =>
            {
                reads++;
                return new[] { Layer("ja", "{\"a\":\"日本語\"}") };
            });

            var first = loader.TableOf(GameLanguage.Japanese);
            Assert.That(loader.TableOf(GameLanguage.Japanese), Is.SameAs(first));
            Assert.That(reads, Is.EqualTo(1));

            loader.Reload();

            Assert.That(loader.TableOf(GameLanguage.Japanese), Is.Not.SameAs(first));
            Assert.That(reads, Is.EqualTo(2));
        }

        [Test]
        public void ALanguageWithoutStringsFallsBackToTheGivenLanguageWithItsTagAndFolders()
        {
            LogAssert.Expect(
                LogType.Warning,
                new Regex("^" + Regex.Escape($"{Tag} ja: no strings were found at Resources/{Strings}/ja.json or in Resources/{Layers}/ja/; using en instead") + "$"));
            var loader = Loader(GameLanguage.English);

            var table = loader.Build(GameLanguage.Japanese, language => language == GameLanguage.English
                ? new[] { Layer("en", "{\"a\":\"English\"}") }
                : Array.Empty<KeyValuePair<string, string>>());

            Assert.That(table.Get("a"), Is.EqualTo("English"));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ABrokenFallbackLayerIsSkippedAndNoneLeftShowsTheKeys()
        {
            LogAssert.Expect(LogType.Error, new Regex("^" + Regex.Escape(Tag) + @" ja: strings 'broken' could not be read: .*; skipping it$"));
            LogAssert.Expect(LogType.Error, new Regex("^" + Regex.Escape(Tag) + " ja: none of the strings could be read; showing the keys instead$"));
            var loader = Loader(GameLanguage.Japanese);

            var table = loader.Build(GameLanguage.Japanese, _ => new[] { Layer("broken", "{\"a\":") });

            Assert.That(table.Count, Is.Zero);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void NoListFallsBackToTheBuiltInOneNamingTheGivenFolder()
        {
            LogAssert.Expect(LogType.Error, new Regex("^" + Regex.Escape(Tag) + " .* in " + Regex.Escape($"Resources/{Lists}/") + "; using ja, en instead$"));
            var loader = Loader(GameLanguage.Japanese);

            Assert.That(loader.ReadLanguageLists(), Is.Empty);
            Assert.That(loader.LoadLanguageList(() => null), Is.SameAs(GameLanguageList.BuiltIn));
            Assert.Throws<ArgumentNullException>(() => loader.LoadLanguageList(null));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AListFromTheGivenReaderIsUsed()
        {
            var loader = Loader(GameLanguage.Japanese);

            var list = loader.LoadLanguageList(() => new[]
            {
                Layer("kit", "{\"languages\":[{\"code\":\"ja\",\"name\":\"日本語\",\"systemLanguages\":[\"Japanese\"]},{\"code\":\"fr\",\"name\":\"Français\",\"systemLanguages\":[\"French\"]}]}"),
            });

            Assert.That(list.Languages, Is.EqualTo(new[] { GameLanguage.Japanese, new GameLanguage("fr") }));
            Assert.That(list.ForSystemLanguage(SystemLanguage.French.ToString()), Is.EqualTo(new GameLanguage("fr")));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void EnsureLanguageListKeepsASourceAlreadyInUse()
        {
            Func<GameLanguageList> builtIn = () => GameLanguageList.BuiltIn;
            GameLanguages.Use(builtIn);
            var loader = Loader(GameLanguage.Japanese);

            loader.EnsureLanguageList();

            Assert.That(GameLanguages.Source, Is.SameAs(builtIn));
        }

        [Test]
        public void EnsureLanguageListUsesTheLoadersListWhenNoneIsInUse()
        {
            GameLanguages.Use(null);
            var loader = Loader(GameLanguage.Japanese);
            LogAssert.Expect(LogType.Error, new Regex("^" + Regex.Escape(Tag) + " .* in " + Regex.Escape($"Resources/{Lists}/")));

            loader.EnsureLanguageList();

            Assert.That(GameLanguages.Source, Is.Not.Null);
            Assert.That(GameLanguages.Current, Is.SameAs(loader.LanguageList));
        }

        [Test]
        public void OnlyLanguagesWithLayersAreAvailable()
        {
            GameLanguages.Use(() => GameLanguageList.BuiltIn);

            var onlyEnglish = TextTableLoader.AvailableLanguages(language => language == GameLanguage.English
                ? new[] { Layer("en", "{}") }
                : null);

            Assert.That(onlyEnglish, Is.EqualTo(new[] { GameLanguage.English }));
            Assert.Throws<ArgumentNullException>(() => TextTableLoader.AvailableLanguages(null));
        }

        [Test]
        public void TheStoreWarnsWithTheLoadersTagAndSavesTheCode()
        {
            GameLanguages.Use(() => GameLanguageList.BuiltIn);
            var store = new LanguagePreferenceStore(_key, null, GameLanguage.Japanese, Loader(GameLanguage.Japanese));
            PlayerPrefs.SetString(_key, "xx");
            LogAssert.Expect(LogType.Warning, "[TestText] language '" + _key + "': 'xx' is not a known language code; using ja");

            Assert.That(store.Load(), Is.EqualTo(GameLanguage.Japanese));

            store.Save(GameLanguage.English);
            Assert.That(PlayerPrefs.GetString(_key), Is.EqualTo("en"));
            Assert.That(store.Load(), Is.EqualTo(GameLanguage.English));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void TheStoreWithoutALoaderWarnsWithTheDefaultTag()
        {
            GameLanguages.Use(() => GameLanguageList.BuiltIn);
            var store = new LanguagePreferenceStore(_key, null, GameLanguage.English);
            PlayerPrefs.SetString(_key, "xx");
            LogAssert.Expect(LogType.Warning, "[Localization] language '" + _key + "': 'xx' is not a known language code; using en");

            Assert.That(store.Load(), Is.EqualTo(GameLanguage.English));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void TheStoreCarriesTheLanguageOverFromTheLegacyKey()
        {
            GameLanguages.Use(() => GameLanguageList.BuiltIn);
            var legacyKey = _key + ".Legacy";
            PlayerPrefs.SetString(legacyKey, "{\"version\":7,\"language\":\"en\"}");
            try
            {
                var store = new LanguagePreferenceStore(_key, legacyKey, GameLanguage.Japanese);

                Assert.That(store.Load(), Is.EqualTo(GameLanguage.English));
                Assert.That(PlayerPrefs.GetString(_key), Is.EqualTo("en"));
            }
            finally
            {
                PlayerPrefs.DeleteKey(legacyKey);
            }
        }

        [Test]
        public void TheTableUsesThePluralRulesOfItsLanguageFromTheList()
        {
            var russian = new GameLanguage("ru");
            var list = new GameLanguageList(new[]
            {
                new GameLanguageEntry(GameLanguage.English, "English", null, new LanguageRules(PluralRules.Parse(new Dictionary<string, string> { ["one"] = "i = 1 and v = 0" }))),
                new GameLanguageEntry(russian, "Русский", null, new LanguageRules(PluralRules.Parse(new Dictionary<string, string>
                {
                    ["one"] = "v = 0 and i % 10 = 1 and i % 100 != 11",
                    ["few"] = "v = 0 and i % 10 = 2..4 and i % 100 != 12..14",
                    ["many"] = "v = 0 and i % 10 = 0 or v = 0 and i % 10 = 5..9 or v = 0 and i % 100 = 11..14",
                }))),
            });
            GameLanguages.Use(() => list);
            var loader = Loader(GameLanguage.English, language => language == russian
                ? new[] { Layer("ru", "{\"k.one\":\"один\",\"k.few\":\"несколько\",\"k.many\":\"много\",\"k.other\":\"дробь\"}") }
                : new[] { Layer("en", "{\"k.one\":\"one\",\"k.other\":\"other\"}") });

            var table = loader.TableOf(russian);

            Assert.That(table.Rules, Is.SameAs(list.RulesOf(russian)));
            Assert.That(table.FormatPlural("k", 3), Is.EqualTo("несколько"));
            Assert.That(table.FormatPlural("k", 5), Is.EqualTo("много"));
            Assert.That(loader.TableOf(GameLanguage.English).FormatPlural("k", 3), Is.EqualTo("other"));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void TheFallbackTableUsesTheRulesOfTheFallbackLanguage()
        {
            var russian = new GameLanguage("ru");
            var english = new LanguageRules(PluralRules.Parse(new Dictionary<string, string> { ["one"] = "i = 1 and v = 0" }));
            GameLanguages.Use(() => new GameLanguageList(new[]
            {
                new GameLanguageEntry(GameLanguage.English, "English", null, english),
                new GameLanguageEntry(russian, "Русский"),
            }));
            LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape($"{Tag} ru: no strings were found")));
            var loader = Loader(GameLanguage.English);

            var table = loader.Build(russian, language => language == GameLanguage.English
                ? new[] { Layer("en", "{\"k.one\":\"one\",\"k.other\":\"other\"}") }
                : Array.Empty<KeyValuePair<string, string>>());

            Assert.That(table.Rules, Is.SameAs(english));
            Assert.That(table.FormatPlural("k", 1), Is.EqualTo("one"));
        }

        private static TextTableLoader Loader(
            GameLanguage fallback,
            Func<GameLanguage, IReadOnlyList<KeyValuePair<string, string>>> contentLayers = null)
        {
            return new TextTableLoader(Strings, Layers, Lists, fallback, contentLayers, Tag);
        }

        private static KeyValuePair<string, string> Layer(string name, string json)
        {
            return new KeyValuePair<string, string>(name, json);
        }
    }
}
