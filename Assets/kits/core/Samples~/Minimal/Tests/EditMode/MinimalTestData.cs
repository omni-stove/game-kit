using System;
using System.Collections.Generic;
using System.Linq;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Samples.Minimal.Tests
{
    // サンプルの Resources を読む手助け。文の表には言語一覧の規則 (複数形と書式) を付け、Play のときと同じ文になるようにする。
    internal static class MinimalTestData
    {
        public static string Text(string resourcePath)
        {
            var asset = Resources.Load<TextAsset>(resourcePath);
            Assert.That(asset, Is.Not.Null, "Resources/" + resourcePath + ".json");
            return asset.text;
        }

        public static StringTable Table(GameLanguage language)
        {
            var lists = Resources.LoadAll<TextAsset>(MinimalResources.LanguageListFolder)
                .Select(a => new KeyValuePair<string, string>(a.name, a.text))
                .ToArray();
            Assert.That(GameLanguageList.TryRead(lists, null, out var list, out var error), Is.True, error);

            var tables = new List<StringTable>();
            foreach (var asset in Resources.LoadAll<TextAsset>(MinimalResources.LocalizationFolder + "/" + language.Code))
            {
                Assert.That(StringTable.TryParse(asset.text, null, out var table, out var parseError), Is.True, asset.name + ": " + parseError);
                tables.Add(table);
            }

            Assert.That(tables, Is.Not.Empty, language.Code);
            return StringTable.Merge(tables, null, list.RulesOf(language));
        }
    }

    internal sealed class MemoryStorage : ISaveStorage
    {
        public Dictionary<string, string> Slots { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

        public bool TryRead(string slot, out string text)
        {
            return Slots.TryGetValue(slot, out text);
        }

        public void Write(string slot, string text)
        {
            Slots[slot] = text;
        }

        public void Delete(string slot)
        {
            Slots.Remove(slot);
        }
    }
}
