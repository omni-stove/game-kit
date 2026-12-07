using System;
using GameKit.Core;

namespace Rpg.Core
{
    // フィールドと、そこで流すイベントのスクリプトを、内容と突き合わせて 1 つにする。知らないマップ・群れ・道具・スクリプトは
    // 遊び始める前に ContentReferenceProblem で断り、話しかけたり宝箱を開けたりしてから止まるのを避ける。
    public sealed class FieldContent
    {
        public FieldContent(
            Content content, FieldSpec field, StoryScriptSpec scripts = null, StoryCommandSet commands = null, StoryFlagRules flagRules = null)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            Field = field ?? throw new ArgumentNullException(nameof(field));
            Scripts = scripts ?? StoryScriptSpec.Default;
            Commands = commands ?? FieldCommands.Set;
            FlagRules = flagRules ?? StoryFlagRules.Default;

            CheckRegions();
            CheckMaps();
            CheckScriptItems();
        }

        public Content Content { get; }

        public FieldSpec Field { get; }

        public StoryScriptSpec Scripts { get; }

        // スクリプトを読んだときと走らせるときで命令の種類とフラグのキーがずれないよう、ここで 1 つに決める。
        public StoryCommandSet Commands { get; }

        public StoryFlagRules FlagRules { get; }

        public static FieldContent Empty(Content content)
        {
            return new FieldContent(content, FieldSpec.Empty);
        }

        private static string At(string arrayName, int index) => FieldSpec.At(arrayName, index);

        private static ContentReferenceProblem Problem(FieldFile file, string item, string problem)
        {
            return new ContentReferenceProblem(FieldFiles.NameOf(file), item, problem);
        }

        private void CheckRegions()
        {
            for (var i = 0; i < Field.Regions.Count; i++)
            {
                var troops = Field.Regions[i].Troops;
                for (var j = 0; j < troops.Count; j++)
                {
                    if (Content.FindTroop(troops[j].TroopId) == null)
                    {
                        throw Problem(
                            FieldFile.Field,
                            At(At(FieldJson.RegionsItem, i) + "." + FieldJson.TroopsItem, j) + "." + FieldJson.TroopIdItem,
                            "uses the troop '" + troops[j].TroopId + "', which is not in the troops");
                    }
                }
            }
        }

        private void CheckMaps()
        {
            for (var i = 0; i < Field.Maps.Count; i++)
            {
                var map = Field.Maps[i];
                var at = At(FieldJson.MapsItem, i) + ".";
                if (Content.FindMap(map.Id) == null)
                {
                    throw Problem(FieldFile.Field, at + ContentJsonParts.IdItem, "is the map '" + map.Id + "', which is not in the maps");
                }

                for (var j = 0; j < map.Npcs.Count; j++)
                {
                    var scriptId = map.Npcs[j].ScriptId;
                    if (scriptId.Length > 0)
                    {
                        CheckScript(At(at + FieldJson.NpcsItem, j) + "." + FieldJson.ScriptIdItem, scriptId);
                    }
                }

                for (var j = 0; j < map.Things.Count; j++)
                {
                    CheckScript(At(at + FieldJson.ThingsItem, j) + "." + FieldJson.ScriptIdItem, map.Things[j].ScriptId);
                }

                for (var j = 0; j < map.Chests.Count; j++)
                {
                    var items = map.Chests[j].Items;
                    for (var k = 0; k < items.Count; k++)
                    {
                        if (!Content.ItemCatalog.TryFind(items[k].ItemId, out _))
                        {
                            throw Problem(
                                FieldFile.Field,
                                At(At(at + FieldJson.ChestsItem, j) + "." + FieldJson.ItemsItem, k) + "." + ContentJsonParts.ItemIdItem,
                                "uses the item '" + items[k].ItemId + "', which is in neither the items nor the gear items");
                        }
                    }
                }
            }
        }

        private void CheckScript(string item, string scriptId)
        {
            if (Scripts.Find(scriptId) == null)
            {
                throw Problem(FieldFile.Field, item, "uses the script '" + scriptId + "', which is not in the field scripts");
            }
        }

        // 店と宿は menu.json にあり、フィールドを読む時点では手元に無いので、メニューを読んだ側がここへ渡して確かめる。
        public void CheckFacilities(MenuSpec menu)
        {
            if (menu == null)
            {
                throw new ArgumentNullException(nameof(menu));
            }

            for (var s = 0; s < Scripts.Scripts.Count; s++)
            {
                var commands = Scripts.Scripts[s].Commands;
                for (var c = 0; c < commands.Count; c++)
                {
                    if (!(commands[c].Data is FieldFacility facility))
                    {
                        continue;
                    }

                    var isShop = string.Equals(commands[c].Type, FieldCommands.ShopId, StringComparison.Ordinal);
                    if (isShop ? menu.FindShop(facility.Id) == null : menu.FindInn(facility.Id) == null)
                    {
                        throw Problem(
                            FieldFile.Scripts,
                            CommandAt(s, c) + "." + (isShop ? FieldCommands.ShopIdItem : FieldCommands.InnIdItem),
                            "uses the " + (isShop ? "shop" : "inn") + " '" + facility.Id + "', which is not in the menu");
                    }
                }
            }
        }

        private static string CommandAt(int script, int command)
        {
            return At(At(StoryScriptJson.ScriptsItem, script) + "." + StoryScriptJson.CommandsItem, command);
        }

        // 渡す・受け取る道具と戦う群れはスクリプトの読み込みでは確かめられないので、内容の道具と群れに突き合わせる。
        private void CheckScriptItems()
        {
            for (var s = 0; s < Scripts.Scripts.Count; s++)
            {
                var commands = Scripts.Scripts[s].Commands;
                for (var c = 0; c < commands.Count; c++)
                {
                    if (commands[c].Data is StoryItemChange change && !Content.ItemCatalog.TryFind(change.ItemId, out _))
                    {
                        throw Problem(
                            FieldFile.Scripts,
                            CommandAt(s, c) + "." + StoryCommands.ItemIdItem,
                            "uses the item '" + change.ItemId + "', which is in neither the items nor the gear items");
                    }

                    if (commands[c].Data is FieldBattle battle && Content.FindTroop(battle.TroopId) == null)
                    {
                        throw Problem(
                            FieldFile.Scripts,
                            CommandAt(s, c) + "." + FieldCommands.TroopIdItem,
                            "uses the troop '" + battle.TroopId + "', which is not in the troops");
                    }
                }
            }
        }
    }
}
