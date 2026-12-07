using GameKit.Core;
using Rpg.Core;

namespace Rpg.Tests
{
    // 画面のテストで使う内容。戦闘は勇者の素早さ 10・敵 1 にして勇者が先に動き、ばらつきと会心を 0 にして 2 ラウンドでスライムを倒すようにする。
    // メニューは装備の差が分かるよう、鎧で HP が 10 増え、ローブは魔法使いしか着られない。
    internal static class ScreenTestContent
    {
        public const string Potion = "11111111-1111-4111-8111-111111111111";
        public const string Sword = "22222222-2222-4222-8222-222222222222";
        public const string Armor = "33333333-3333-4333-8333-333333333333";
        public const string Robe = "44444444-4444-4444-8444-444444444444";

        public const string Hero = "hero";
        public const string Mage = "mage";
        public const string Slime = "slime#1";

        public const string Stats = @"{
  ""stats"": [
    { ""id"": ""maxHp"", ""baseValue"": 1, ""min"": 1 },
    { ""id"": ""maxMp"", ""baseValue"": 0, ""min"": 0 },
    { ""id"": ""attack"", ""baseValue"": 0, ""min"": 0 },
    { ""id"": ""defense"", ""baseValue"": 0, ""min"": 0 },
    { ""id"": ""speed"", ""baseValue"": 0, ""min"": 0 }
  ]
}";

        public const string LevelCurve = @"{
  ""maxLevel"": 5,
  ""experienceTable"": [10, 20, 30, 40],
  ""growth"": [{ ""statId"": ""maxHp"", ""gains"": [5] }]
}";

        public const string Members = @"{
  ""members"": [
    {
      ""id"": ""hero"",
      ""nameKey"": ""member.hero"",
      ""stats"": [
        { ""statId"": ""maxHp"", ""value"": 30 },
        { ""statId"": ""maxMp"", ""value"": 10 },
        { ""statId"": ""attack"", ""value"": 17 },
        { ""statId"": ""defense"", ""value"": 4 },
        { ""statId"": ""speed"", ""value"": 10 }
      ],
      ""skillIds"": [""fireball"", ""dance""],
      ""equipment"": [{ ""slotId"": ""weapon"", ""itemId"": """ + Sword + @""" }]
    },
    {
      ""id"": ""mage"",
      ""nameKey"": ""member.mage"",
      ""stats"": [
        { ""statId"": ""maxHp"", ""value"": 12 },
        { ""statId"": ""maxMp"", ""value"": 10 },
        { ""statId"": ""speed"", ""value"": 5 }
      ]
    }
  ]
}";

        public const string Enemies = @"{
  ""enemies"": [
    {
      ""id"": ""slime"",
      ""nameKey"": ""enemy.slime"",
      ""stats"": [{ ""statId"": ""maxHp"", ""value"": 10 }, { ""statId"": ""attack"", ""value"": 8 }, { ""statId"": ""defense"", ""value"": 4 }, { ""statId"": ""speed"", ""value"": 1 }],
      ""experience"": 12,
      ""money"": 5
    }
  ]
}";

        public const string Skills = @"{
  ""skills"": [
    { ""id"": ""fireball"", ""nameKey"": ""skill.fireball"", ""mpCost"": 3 },
    { ""id"": ""dance"" }
  ]
}";

        public const string Items = @"{
  ""items"": [{ ""id"": """ + Potion + @""", ""nameKey"": ""item.potion"", ""descriptionKey"": ""item.potion.description"", ""price"": 10, ""maxStack"": 9 }]
}";

        public const string Gear = @"{
  ""slots"": [
    { ""id"": ""weapon"", ""itemKinds"": [""sword""], ""nameKey"": ""slot.weapon"" },
    { ""id"": ""body"", ""itemKinds"": [""armor""], ""nameKey"": ""slot.body"" }
  ],
  ""items"": [
    { ""id"": """ + Sword + @""", ""kind"": ""sword"", ""nameKey"": ""gear.sword"", ""price"": 30, ""modifiers"": [{ ""statId"": ""attack"", ""kind"": ""Flat"", ""value"": 3 }] },
    { ""id"": """ + Armor + @""", ""kind"": ""armor"", ""nameKey"": ""gear.armor"", ""price"": 40, ""modifiers"": [{ ""statId"": ""maxHp"", ""kind"": ""Flat"", ""value"": 10 }] },
    { ""id"": """ + Robe + @""", ""kind"": ""armor"", ""nameKey"": ""gear.robe"", ""price"": 25, ""modifiers"": [{ ""statId"": ""maxHp"", ""kind"": ""Flat"", ""value"": 4 }] }
  ]
}";

        public const string Troops = @"{
  ""troops"": [{ ""id"": ""slimes"", ""enemyIds"": [""slime""], ""nameKey"": ""troop.slimes"" }]
}";

        public const string Rules = @"{
  ""maxMoney"": 1000,
  ""start"": {
    ""members"": [""hero""],
    ""money"": 50,
    ""items"": [{ ""itemId"": """ + Potion + @""", ""count"": 2 }]
  }
}";

        public const string Menu = @"{
  ""wearers"": [{ ""itemId"": """ + Robe + @""", ""memberIds"": [""mage""] }],
  ""items"": [{ ""itemId"": """ + Potion + @""", ""hp"": 10 }],
  ""shops"": [
    { ""id"": ""village-shop"", ""nameKey"": ""shop.village"", ""stock"": [""" + Potion + @""", """ + Sword + @""", """ + Armor + @"""], ""sellRate"": 0.5 }
  ],
  ""inns"": [{ ""id"": ""village-inn"", ""nameKey"": ""inn.village"", ""price"": 30 }]
}";

        public static Content Read()
        {
            return ContentJson.Read(file => new ContentSource(TextOf(file), Rpg.Runtime.DataFiles.ResourcePathOf(file) + ".json"));
        }

        public static MenuSpec ReadMenu(Content content)
        {
            return MenuJson.Read(content, new ContentSource(Menu, Rpg.Runtime.DataFiles.ResourcePathOf(Rpg.Runtime.DataFiles.MenuFile) + ".json"));
        }

        // ばらつきと会心を 0 にし、ダメージを式どおりの数にする。dance は戦闘での効き目を書かないスキル
        public static BattleSpec Spec(float escapeChance = BattleSpec.DefaultEscapeChance)
        {
            return new BattleSpec(
                formula: new BattleFormulaSpec(variance: 0f, criticalChance: 0f),
                escapeChance: escapeChance,
                skills: new[]
                {
                    new BattleUseSpec("fireball", new BattleEffectSpec(BattleTarget.AllFoes, power: 1.5f, elementId: "fire")),
                },
                items: new[]
                {
                    new BattleUseSpec(Potion, new BattleEffectSpec(BattleTarget.OneAlly, BattleEffectKind.Heal, power: 0f, flat: 20)),
                },
                enemies: new[]
                {
                    new BattleEnemySpec("slime", drops: new LootTable("slime-drops", new[] { new LootEntry(Potion, 1f) })),
                });
        }

        private static string TextOf(ContentFile file)
        {
            switch (file)
            {
                case ContentFile.Stats:
                    return Stats;
                case ContentFile.LevelCurve:
                    return LevelCurve;
                case ContentFile.Members:
                    return Members;
                case ContentFile.Enemies:
                    return Enemies;
                case ContentFile.Skills:
                    return Skills;
                case ContentFile.Items:
                    return Items;
                case ContentFile.Gear:
                    return Gear;
                case ContentFile.Troops:
                    return Troops;
                case ContentFile.Rules:
                    return Rules;
                default:
                    return null;
            }
        }
    }
}
