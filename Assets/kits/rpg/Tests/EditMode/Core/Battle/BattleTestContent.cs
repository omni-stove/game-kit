using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core.Tests
{
    // 戦闘のテストで使う内容。素早さは勇者 10・敵 1 (brute だけ 50) にし、どちらが先に動くかを決め打ちにする。
    internal static class BattleTestContent
    {
        public const string Potion = TestContent.Potion;

        public static readonly string Stats = @"{
  ""stats"": [
    { ""id"": ""maxHp"", ""baseValue"": 1, ""min"": 1 },
    { ""id"": ""maxMp"", ""baseValue"": 0, ""min"": 0 },
    { ""id"": ""attack"", ""baseValue"": 0, ""min"": 0 },
    { ""id"": ""defense"", ""baseValue"": 0, ""min"": 0 },
    { ""id"": ""speed"", ""baseValue"": 0, ""min"": 0 }
  ]
}";

        public static readonly string LevelCurve = @"{
  ""maxLevel"": 5,
  ""experienceTable"": [10, 20, 30, 40],
  ""growth"": [{ ""statId"": ""maxHp"", ""gains"": [5] }]
}";

        public static readonly string Members = @"{
  ""members"": [
    {
      ""id"": ""hero"",
      ""stats"": [
        { ""statId"": ""maxHp"", ""value"": 30 },
        { ""statId"": ""maxMp"", ""value"": 10 },
        { ""statId"": ""attack"", ""value"": 20 },
        { ""statId"": ""defense"", ""value"": 4 },
        { ""statId"": ""speed"", ""value"": 10 }
      ],
      ""skillIds"": [""fireball""]
    }
  ]
}";

        public static readonly string Enemies = @"{
  ""enemies"": [
    {
      ""id"": ""slime"",
      ""stats"": [{ ""statId"": ""maxHp"", ""value"": 10 }, { ""statId"": ""attack"", ""value"": 8 }, { ""statId"": ""defense"", ""value"": 4 }, { ""statId"": ""speed"", ""value"": 1 }],
      ""experience"": 12,
      ""money"": 5
    },
    {
      ""id"": ""snake"",
      ""stats"": [{ ""statId"": ""maxHp"", ""value"": 50 }, { ""statId"": ""speed"", ""value"": 1 }],
      ""skillIds"": [""venom""],
      ""experience"": 1
    },
    {
      ""id"": ""brute"",
      ""stats"": [{ ""statId"": ""maxHp"", ""value"": 999 }, { ""statId"": ""attack"", ""value"": 400 }, { ""statId"": ""defense"", ""value"": 100 }, { ""statId"": ""speed"", ""value"": 50 }]
    },
    {
      ""id"": ""golem"",
      ""stats"": [{ ""statId"": ""maxHp"", ""value"": 500 }, { ""statId"": ""defense"", ""value"": 4 }, { ""statId"": ""speed"", ""value"": 1 }]
    }
  ]
}";

        public static readonly string Skills = @"{
  ""skills"": [
    { ""id"": ""fireball"", ""mpCost"": 3 },
    { ""id"": ""venom"" }
  ]
}";

        public static readonly string Items = @"{
  ""items"": [{ ""id"": """ + Potion + @""" }]
}";

        public static readonly string Troops = @"{
  ""troops"": [
    { ""id"": ""slimes"", ""enemyIds"": [""slime""] },
    { ""id"": ""twoSlimes"", ""enemyIds"": [""slime"", ""slime""] },
    { ""id"": ""snake"", ""enemyIds"": [""snake""] },
    { ""id"": ""brute"", ""enemyIds"": [""brute""] },
    { ""id"": ""golem"", ""enemyIds"": [""golem""] }
  ]
}";

        public static readonly string Rules = @"{
  ""maxMoney"": 1000,
  ""start"": {
    ""members"": [""hero""],
    ""items"": [{ ""itemId"": """ + Potion + @""", ""count"": 2 }]
  }
}";

        public static Content Read()
        {
            return TestContent.Read(new Dictionary<ContentFile, string>
            {
                { ContentFile.Stats, Stats },
                { ContentFile.LevelCurve, LevelCurve },
                { ContentFile.Members, Members },
                { ContentFile.Enemies, Enemies },
                { ContentFile.Skills, Skills },
                { ContentFile.Items, Items },
                { ContentFile.Troops, Troops },
                { ContentFile.Rules, Rules },
            });
        }

        public static Game NewGame()
        {
            return new Game(Read());
        }

        // ばらつきと会心を既定で 0 にし、ダメージを式どおりの数で確かめられるようにする。
        public static BattleSpec Spec(float variance = 0f, float criticalChance = 0f, float escapeChance = BattleSpec.DefaultEscapeChance)
        {
            return new BattleSpec(
                formula: new BattleFormulaSpec(variance: variance, criticalChance: criticalChance),
                escapeChance: escapeChance,
                statuses: new[]
                {
                    new BattleStatusSpec("poison", turns: 3, phase: BattleStatusPhase.TurnEnd, damagePerTurn: 2),
                },
                skills: new[]
                {
                    new BattleUseSpec("fireball", new BattleEffectSpec(BattleTarget.AllFoes, power: 1.5f, elementId: "fire")),
                    new BattleUseSpec("venom", new BattleEffectSpec(BattleTarget.OneFoe, BattleEffectKind.Afflict, statusId: "poison")),
                },
                items: new[]
                {
                    new BattleUseSpec(Potion, new BattleEffectSpec(BattleTarget.OneAlly, BattleEffectKind.Heal, power: 0f, flat: 20)),
                },
                enemies: new[]
                {
                    new BattleEnemySpec("slime", drops: new LootTable("slime-drops", new[] { new LootEntry(Potion, 1f) })),
                    new BattleEnemySpec(
                        "snake",
                        new[]
                        {
                            new EnemyActionSpec(BattleCommand.Skill, "venom", untilTurn: 1),
                            new EnemyActionSpec(BattleCommand.Guard, fromTurn: 2),
                        }),
                    new BattleEnemySpec("golem", elementRates: new[] { new ElementRate("fire", 2f) }),
                });
        }

        public static Battle Start(Game game, string troopId, BattleSpec spec, int seed = 1)
        {
            return new Battle(game, game.Content.FindTroop(troopId), spec, seed);
        }
    }
}
