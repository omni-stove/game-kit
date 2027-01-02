using System;
using Rpg.Core;
using UnityEngine;

namespace Rpg.Runtime
{
    // 戦闘とメニューの画面に出す、内容の JSON に無い文言のキー。文はゲームの表で引くので、ここにはキーと既定値だけを持つ。
    // 出来事・結果・ステータスのように種類の多いものは前置きだけを持ち、種類の名前を後ろに付けて引く。
    [Serializable]
    public sealed class ScreenKeys
    {
        public const string DefaultAttack = "rpg.battle.command.attack";
        public const string DefaultSkill = "rpg.battle.command.skill";
        public const string DefaultItem = "rpg.battle.command.item";
        public const string DefaultGuard = "rpg.battle.command.guard";
        public const string DefaultEscape = "rpg.battle.command.escape";
        public const string DefaultAppeared = "rpg.battle.appeared";
        public const string DefaultEventPrefix = "rpg.battle.event.";
        public const string DefaultRefusedPrefix = "rpg.battle.refused.";

        public const string DefaultStatus = "rpg.menu.status";
        public const string DefaultGear = "rpg.menu.gear";
        public const string DefaultItems = "rpg.menu.items";
        public const string DefaultShop = "rpg.menu.shop";
        public const string DefaultInn = "rpg.menu.inn";
        public const string DefaultClose = "rpg.menu.close";
        public const string DefaultSettings = "rpg.menu.settings";
        public const string DefaultBuy = "rpg.menu.buy";
        public const string DefaultSell = "rpg.menu.sell";
        public const string DefaultStay = "rpg.menu.stay";
        public const string DefaultUnequip = "rpg.menu.unequip";
        public const string DefaultEmpty = "rpg.menu.empty";
        public const string DefaultLevel = "rpg.menu.level";
        public const string DefaultHp = "rpg.menu.hp";
        public const string DefaultMp = "rpg.menu.mp";
        public const string DefaultNextLevel = "rpg.menu.nextLevel";
        public const string DefaultMoney = "rpg.menu.money";
        public const string DefaultStatPrefix = "rpg.stat.";
        public const string DefaultStatSuffix = ".name";
        public const string DefaultResultPrefix = "rpg.menu.result.";

        [SerializeField, Tooltip("戦闘の指示: たたかう")]
        private string _attack = DefaultAttack;

        [SerializeField, Tooltip("戦闘の指示: スキル")]
        private string _skill = DefaultSkill;

        [SerializeField, Tooltip("戦闘の指示: 道具")]
        private string _item = DefaultItem;

        [SerializeField, Tooltip("戦闘の指示: 防御")]
        private string _guard = DefaultGuard;

        [SerializeField, Tooltip("戦闘の指示: 逃げる")]
        private string _escape = DefaultEscape;

        [SerializeField, Tooltip("戦闘の始めに出す文。{0} を敵の群れの名前で埋める")]
        private string _appeared = DefaultAppeared;

        [SerializeField, Tooltip("戦闘の出来事の文の前置き。後ろに出来事の種類 (damaged など) を付けて引き、{0} 動いた者 {1} 受けた者 {2} スキル・道具・状態異常 {3} 数で埋める")]
        private string _eventPrefix = DefaultEventPrefix;

        [SerializeField, Tooltip("戦闘の指示が断られたときの文の前置き。後ろに理由 (notEnoughMp など) を付けて引く")]
        private string _refusedPrefix = DefaultRefusedPrefix;

        [SerializeField, Tooltip("メニュー: ステータス")]
        private string _status = DefaultStatus;

        [SerializeField, Tooltip("メニュー: 装備")]
        private string _gear = DefaultGear;

        [SerializeField, Tooltip("メニュー: 道具")]
        private string _items = DefaultItems;

        [SerializeField, Tooltip("メニュー: 店")]
        private string _shop = DefaultShop;

        [SerializeField, Tooltip("メニュー: 宿")]
        private string _inn = DefaultInn;

        [SerializeField, Tooltip("メニューを閉じる・店や宿を出る項目")]
        private string _close = DefaultClose;

        [SerializeField, Tooltip("メニュー: 音量や操作を変える設定の画面を開く項目")]
        private string _settings = DefaultSettings;

        [SerializeField, Tooltip("店: 買う")]
        private string _buy = DefaultBuy;

        [SerializeField, Tooltip("店: 売る")]
        private string _sell = DefaultSell;

        [SerializeField, Tooltip("宿: 泊まる")]
        private string _stay = DefaultStay;

        [SerializeField, Tooltip("装備の候補で、付けている物を外す項目")]
        private string _unequip = DefaultUnequip;

        [SerializeField, Tooltip("何も付けていない装備のスロット")]
        private string _empty = DefaultEmpty;

        [SerializeField, Tooltip("ステータスの見出し: レベル")]
        private string _level = DefaultLevel;

        [SerializeField, Tooltip("ステータスの見出し: HP")]
        private string _hp = DefaultHp;

        [SerializeField, Tooltip("ステータスの見出し: MP")]
        private string _mp = DefaultMp;

        [SerializeField, Tooltip("ステータスの見出し: 次のレベルまでの経験値")]
        private string _nextLevel = DefaultNextLevel;

        [SerializeField, Tooltip("所持金の見出し")]
        private string _money = DefaultMoney;

        [SerializeField, Tooltip("ステータスの名前の前置き。間にステータスの Id を挟んで引く")]
        private string _statPrefix = DefaultStatPrefix;

        [SerializeField, Tooltip("ステータスの名前の後ろ")]
        private string _statSuffix = DefaultStatSuffix;

        [SerializeField, Tooltip("装備・道具・店・宿の結果の文の前置き。後ろに equip.noRoom のような結果の名前を付けて引く")]
        private string _resultPrefix = DefaultResultPrefix;

        public string Attack => Or(_attack, DefaultAttack);

        public string Skill => Or(_skill, DefaultSkill);

        public string Item => Or(_item, DefaultItem);

        public string Guard => Or(_guard, DefaultGuard);

        public string Escape => Or(_escape, DefaultEscape);

        public string Appeared => Or(_appeared, DefaultAppeared);

        public string Status => Or(_status, DefaultStatus);

        public string Gear => Or(_gear, DefaultGear);

        public string Items => Or(_items, DefaultItems);

        public string Shop => Or(_shop, DefaultShop);

        public string Inn => Or(_inn, DefaultInn);

        public string Close => Or(_close, DefaultClose);

        public string Settings => Or(_settings, DefaultSettings);

        public string Buy => Or(_buy, DefaultBuy);

        public string Sell => Or(_sell, DefaultSell);

        public string Stay => Or(_stay, DefaultStay);

        public string Unequip => Or(_unequip, DefaultUnequip);

        public string Empty => Or(_empty, DefaultEmpty);

        public string Level => Or(_level, DefaultLevel);

        public string Hp => Or(_hp, DefaultHp);

        public string Mp => Or(_mp, DefaultMp);

        public string NextLevel => Or(_nextLevel, DefaultNextLevel);

        public string Money => Or(_money, DefaultMoney);

        public string Command(BattleCommand command)
        {
            switch (command)
            {
                case BattleCommand.Attack:
                    return Attack;
                case BattleCommand.Skill:
                    return Skill;
                case BattleCommand.Item:
                    return Item;
                case BattleCommand.Guard:
                    return Guard;
                case BattleCommand.Escape:
                    return Escape;
                default:
                    throw new ArgumentOutOfRangeException(nameof(command), command, "unknown battle command");
            }
        }

        // 例: rpg.battle.event.leveledUp
        public string Event(BattleEventKind kind)
        {
            return Or(_eventPrefix, DefaultEventPrefix) + Camel(kind.ToString());
        }

        // 例: rpg.battle.refused.notEnoughMp
        public string Refused(BattleChoiceResult result)
        {
            return Or(_refusedPrefix, DefaultRefusedPrefix) + Camel(result.ToString());
        }

        // 例: rpg.stat.attack.name
        public string Stat(string statId)
        {
            return Or(_statPrefix, DefaultStatPrefix) + statId + (_statSuffix ?? string.Empty);
        }

        // 例: rpg.menu.result.equip.noRoom
        public string Result(string group, Enum result)
        {
            return Or(_resultPrefix, DefaultResultPrefix) + group + "." + Camel(result.ToString());
        }

        // Inspector で欄を空にしても、引くキーが無くならないよう既定値へ戻す。
        private static string Or(string key, string fallback)
        {
            return string.IsNullOrEmpty(key) ? fallback : key;
        }

        private static string Camel(string name)
        {
            return name.Length == 0 ? name : char.ToLowerInvariant(name[0]) + name.Substring(1);
        }
    }
}
