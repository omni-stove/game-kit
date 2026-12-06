using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using GameKit.Runtime;
using NUnit.Framework;
using Rpg.Core;
using Rpg.Editor;
using Rpg.Runtime;
using Rpg.Samples.Demo.Editor;
using UnityEditor;
using UnityEngine;

namespace Rpg.Samples.Demo.Tests
{
    // サンプルは JSON だけを替えた別の冒険。キットのファイルが 1 つでも混ざると、キットの文や地図やセーブで遊ぶことになる。
    public sealed class DemoDataTests
    {
        private static readonly Regex _keyItems = new Regex("\"(?:nameKey|descriptionKey|lineKey|speakerKey)\"\\s*:\\s*\"([^\"]+)\"");

        [Test]
        public void EveryFileIsInTheSampleResourcesFolder()
        {
            foreach (var asset in Files(DemoSceneBuilder.LoadData()))
            {
                Assert.That(asset, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(asset), Does.Contain("/Resources/" + DemoSceneBuilder.ResourcesFolder + "/"));
                Assert.That(AssetDatabase.GetAssetPath(asset), Does.Not.Contain("kits/rpg/Resources"), "not the kit's own file");
            }
        }

        [Test]
        public void TheAdventureIsTheSamples()
        {
            var data = DemoSceneBuilder.LoadData();
            var content = Bootstrap.LoadContent(data);
            var field = Bootstrap.LoadField(content, data);
            var menu = SceneBuilder.CheckData(data);

            Assert.That(content.Maps.Select(m => m.Id), Is.EqualTo(new[] { "port", "shore", "lighthouse" }));
            Assert.That(content.Members.Select(m => m.Id), Is.EqualTo(new[] { "sailor", "cleric" }));
            Assert.That(content.FindTroop("storm-bird"), Is.Not.Null);
            Assert.That(field.Scripts.Find("demo.lighthouse.bird"), Is.Not.Null);
            Assert.That(menu.FindShop("harbor-shop"), Is.Not.Null);
            Assert.That(menu.FindInn("harbor-inn").Price, Is.EqualTo(15));
            Assert.That(content.FindMap("village"), Is.Null, "not the kit's adventure");
            Assert.That(menu.FindShop("village-shop"), Is.Null, "not the kit's adventure");
        }

        [Test]
        public void TheStringsHoldEveryKeyTheAdventureAndTheScreensName()
        {
            var data = DemoSceneBuilder.LoadData();
            var table = Adventure.LoadStrings(data.Strings);
            Assert.That(table, Is.Not.Null);

            var keys = new HashSet<string>();
            foreach (var asset in Files(data))
            {
                foreach (Match match in _keyItems.Matches(asset.text))
                {
                    keys.Add(match.Groups[1].Value);
                }
            }

            var screens = new ScreenKeys();
            foreach (var property in typeof(ScreenKeys).GetProperties().Where(p => p.PropertyType == typeof(string)))
            {
                keys.Add((string)property.GetValue(screens));
            }

            foreach (BattleCommand command in Enum.GetValues(typeof(BattleCommand)))
            {
                keys.Add(screens.Command(command));
            }

            foreach (BattleEventKind kind in Enum.GetValues(typeof(BattleEventKind)))
            {
                keys.Add(screens.Event(kind));
            }

            foreach (BattleChoiceResult result in Enum.GetValues(typeof(BattleChoiceResult)))
            {
                keys.Add(screens.Refused(result));
            }

            foreach (var stat in Bootstrap.LoadContent(data).Stats.Stats)
            {
                keys.Add(screens.Stat(stat.Id));
            }

            foreach (var (group, type) in new[]
            {
                (MenuScreen.EquipGroup, typeof(EquipResult)),
                (MenuScreen.ItemGroup, typeof(ItemUseResult)),
                (MenuScreen.TradeGroup, typeof(TradeResult)),
                (MenuScreen.InnGroup, typeof(InnResult)),
            })
            {
                foreach (Enum result in Enum.GetValues(type))
                {
                    keys.Add(screens.Result(group, result));
                }
            }

            var system = new AdventureKeys();
            foreach (var property in typeof(AdventureKeys).GetProperties().Where(p => p.PropertyType == typeof(string)))
            {
                keys.Add((string)property.GetValue(system));
            }

            Assert.That(keys.Where(key => key.Length > 0 && !table.Contains(key)), Is.Empty);
            Assert.That(table.Get(system.Title), Is.EqualTo("灯台の嵐"));
        }

        [Test]
        public void TheSavesAreKeptApartFromTheKits()
        {
            var data = DemoSceneBuilder.LoadData();

            var spec = StorySaveSlotFiles.ReadSpec(data.SaveSlots.text, data.SaveSlots.name);

            Assert.That(spec.SlotCount, Is.EqualTo(4));
            Assert.That(spec.SlotPrefix, Is.EqualTo("rpg-demo-slot-"));
        }

        private static IEnumerable<TextAsset> Files(DataFiles data)
        {
            foreach (var file in ContentFiles.All)
            {
                yield return data.Get(file);
            }

            foreach (var file in FieldFiles.All)
            {
                yield return data.Get(file);
            }

            yield return data.InputActions;
            yield return data.ScreenInput;
            yield return data.Menu;
            yield return data.Strings;
            yield return data.SaveSlots;
        }
    }
}
