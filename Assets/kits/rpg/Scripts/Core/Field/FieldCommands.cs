using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // フィールドのイベントから店・宿・戦闘・セーブ・クリアを呼ぶ命令。どれも走らせる側 (画面) が操作を終えるまで Suspend で止め、
    // 画面が Resume で続けさせる。進行は画面を知らないので、何を開くかは命令の中身だけで伝える。
    public static class FieldCommands
    {
        public const string ShopId = "shop";
        public const string InnId = "inn";
        public const string BattleId = "battle";
        public const string SaveId = "save";
        public const string ClearId = "clear";

        public const string ShopIdItem = "shopId";
        public const string InnIdItem = "innId";
        public const string TroopIdItem = "troopId";
        public const string OtherwiseItem = "otherwise";

        public static IReadOnlyList<string> ShopItemNames { get; } = new[] { ShopIdItem };

        public static IReadOnlyList<string> InnItemNames { get; } = new[] { InnIdItem };

        public static IReadOnlyList<string> BattleItemNames { get; } = new[] { TroopIdItem, OtherwiseItem };

        // フィールドのスクリプトを読むときと走らせるときに使う命令の組。core の命令にこのキットの命令を足したもの。
        public static StoryCommandSet Set { get; } = AddTo(StoryCommandSet.Default);

        // ゲームが自分の命令を足した組にも、このキットの命令を足せるようにする。
        public static StoryCommandSet AddTo(StoryCommandSet commands)
        {
            if (commands == null)
            {
                throw new ArgumentNullException(nameof(commands));
            }

            return commands
                .With(new StoryCommandType<FieldFacility>(
                    ShopId, ShopItemNames, (fields, rules) => ReadFacility(fields, ShopIdItem, ShopItemNames), (shop, runner) => StoryStep.Suspend))
                .With(new StoryCommandType<FieldFacility>(
                    InnId, InnItemNames, (fields, rules) => ReadFacility(fields, InnIdItem, InnItemNames), (inn, runner) => StoryStep.Suspend))
                .With(new StoryCommandType<FieldBattle>(
                    BattleId, BattleItemNames, ReadBattle, (battle, runner) => StoryStep.Suspend, (battle, check) => check.Label(battle.Otherwise)))
                .With(new StoryCommandType<FieldSignal>(
                    SaveId, Array.Empty<string>(), (fields, rules) => FieldSignal.Instance, (save, runner) => StoryStep.Suspend))
                .With(new StoryCommandType<FieldSignal>(
                    ClearId, Array.Empty<string>(), (fields, rules) => FieldSignal.Instance, (clear, runner) => StoryStep.Suspend));
        }

        private static FieldFacility ReadFacility(ServerDataJson.Fields fields, string item, IReadOnlyList<string> names)
        {
            var id = SpecJsonReader.RequireText(fields, item);
            return SpecJsonReader.Build(fields, names, () => new FieldFacility(id));
        }

        private static FieldBattle ReadBattle(ServerDataJson.Fields fields, StoryFlagRules rules)
        {
            var troopId = SpecJsonReader.RequireText(fields, TroopIdItem);
            var otherwise = fields.ReadString(OtherwiseItem, null);
            return SpecJsonReader.Build(fields, BattleItemNames, () => new FieldBattle(troopId, otherwise));
        }
    }

    // 店か宿の Id (menu.json)
    public sealed class FieldFacility
    {
        public FieldFacility(string id)
        {
            Id = SpecLists.Id(id, nameof(id));
        }

        public string Id { get; }
    }

    public sealed class FieldBattle
    {
        public FieldBattle(string troopId, string otherwise = null)
        {
            TroopId = SpecLists.Id(troopId, nameof(troopId));
            Otherwise = SpecGuard.ReferenceId(otherwise);
        }

        public string TroopId { get; }

        // 勝てずに逃げたときに飛ぶラベル。空なら次の命令へ進む。全滅したときはスクリプトを続けない。
        public string Otherwise { get; }
    }

    // 中身の無い命令 (セーブ・クリア) の印
    public sealed class FieldSignal
    {
        public static FieldSignal Instance { get; } = new FieldSignal();

        private FieldSignal()
        {
        }
    }
}
