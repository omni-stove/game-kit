using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using Rpg.Core;
using Rpg.Runtime;

namespace Rpg.Tests
{
    // キットの Resources/Rpg の文の表に、キットの冒険と画面が引くキーがすべてあるかを確かめる。無いキーは画面にキーのまま出るため。
    public sealed class ShippedStringsTests
    {
        [Test]
        public void TheShippedStringsHoldEveryKeyTheShippedAdventureLooksUp()
        {
            var data = DataFiles.Create().WithResources();
            var strings = data[DataFiles.StringsFile];
            Assert.That(strings, Is.Not.Null, "Resources/" + DataFiles.ResourcePathOf(DataFiles.StringsFile) + ".json");
            Assert.That(StringTable.TryParse(strings.text, null, out var table, out var error), Is.True, error);

            var missing = new List<string>();
            foreach (var key in Keys(data))
            {
                if (key.Length > 0 && !table.Contains(key))
                {
                    missing.Add(key);
                }
            }

            Assert.That(missing, Is.Empty);
        }

        private static IEnumerable<string> Keys(GameKit.Runtime.DataFileSet data)
        {
            var content = Bootstrap.LoadContent(data);
            var field = Bootstrap.LoadField(content, data);
            var menu = Adventure.LoadMenu(content, field, data);

            foreach (var member in content.Members)
            {
                yield return member.NameKey;
                yield return member.DescriptionKey;
            }

            foreach (var enemy in content.Enemies)
            {
                yield return enemy.NameKey;
                yield return enemy.DescriptionKey;
            }

            foreach (var skill in content.Skills)
            {
                yield return skill.NameKey;
                yield return skill.DescriptionKey;
            }

            foreach (var item in content.Items)
            {
                yield return item.NameKey;
                yield return item.DescriptionKey;
            }

            foreach (var gear in content.Gear.Items)
            {
                yield return gear.NameKey;
                yield return gear.DescriptionKey;
            }

            foreach (var slot in content.Gear.Slots)
            {
                yield return slot.NameKey;
            }

            foreach (var map in content.Maps)
            {
                yield return map.NameKey;
            }

            foreach (var troop in content.Troops)
            {
                yield return troop.NameKey;
            }

            foreach (var status in content.BattleSpec.Statuses)
            {
                yield return status.NameKey;
            }

            var keys = new ScreenKeys();
            foreach (var stat in content.Stats.Stats)
            {
                yield return keys.Stat(stat.Id);
            }

            foreach (var map in field.Field.Maps)
            {
                foreach (var npc in map.Npcs)
                {
                    yield return npc.NameKey;
                }
            }

            foreach (var script in field.Scripts.Scripts)
            {
                foreach (var command in script.Commands)
                {
                    if (command.Data is StoryLine line)
                    {
                        yield return line.LineKey;
                        yield return line.SpeakerKey;
                    }
                }
            }

            foreach (var shop in menu.Shops)
            {
                yield return shop.NameKey;
            }

            foreach (var inn in menu.Inns)
            {
                yield return inn.NameKey;
            }

            foreach (BattleCommand command in Enum.GetValues(typeof(BattleCommand)))
            {
                yield return keys.Command(command);
            }

            foreach (BattleEventKind kind in Enum.GetValues(typeof(BattleEventKind)))
            {
                yield return keys.Event(kind);
            }

            foreach (BattleChoiceResult result in Enum.GetValues(typeof(BattleChoiceResult)))
            {
                yield return keys.Refused(result);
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
                    yield return keys.Result(group, result);
                }
            }

            foreach (var key in new[]
            {
                keys.Appeared, keys.Status, keys.Gear, keys.Items, keys.Shop, keys.Inn, keys.Close, keys.Buy, keys.Sell, keys.Stay, keys.Unequip,
                keys.Empty, keys.Level, keys.Hp, keys.Mp, keys.NextLevel, keys.Money,
            })
            {
                yield return key;
            }

            var system = new AdventureKeys();
            foreach (var key in new[]
            {
                system.Title, system.Continue, system.Load, system.NewGame, system.Save, system.Slot, system.EmptySlot, system.BrokenSlot,
                system.SaveFailed, system.GameOver, system.GameOverMessage, system.Cleared, system.ClearedMessage, system.ToTitle,
            })
            {
                yield return key;
            }
        }
    }
}
