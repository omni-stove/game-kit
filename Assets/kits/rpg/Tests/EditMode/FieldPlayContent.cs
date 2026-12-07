using System.Collections.Generic;
using Rpg.Core;
using Rpg.Runtime;

namespace Rpg.Tests
{
    // ブートストラップのテストで遊ぶ小さな内容とフィールド。Rpg.Core.Tests の TestContent と FieldTestContent と同じ形にし、見た目のキーだけを足す。
    //
    // village (8x6)            meadow (10x3)
    //   ########                 ##########
    //   #C.SE.T#                 =,,,,,,,,#   , は出会いのある草地 (plains)
    //   #......#                 ##########
    //   #.@...e=   @ は開始位置 (2, 3)、e は入口 east、= は出口
    //   #.t..G.#   C は宝箱、S は看板、E は長老、T は行き先を選ばせる立て札、t は罠、G は見張り
    //   ########
    internal static class FieldPlayContent
    {
        public const string Potion = "11111111-1111-4111-8111-111111111111";
        public const string Sword = "22222222-2222-4222-8222-222222222222";

        public static readonly string Stats = @"{
  ""stats"": [
    { ""id"": ""maxHp"", ""baseValue"": 1, ""min"": 1 },
    { ""id"": ""maxMp"", ""baseValue"": 0, ""min"": 0 },
    { ""id"": ""attack"", ""baseValue"": 0, ""min"": 0 }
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
      ""nameKey"": ""member.hero"",
      ""visualId"": ""hero"",
      ""stats"": [{ ""statId"": ""maxHp"", ""value"": 20 }, { ""statId"": ""maxMp"", ""value"": 6 }, { ""statId"": ""attack"", ""value"": 5 }],
      ""skillIds"": [""slash""],
      ""equipment"": [{ ""slotId"": ""weapon"", ""itemId"": """ + Sword + @""" }]
    }
  ]
}";

        public static readonly string Enemies = @"{
  ""enemies"": [
    { ""id"": ""slime"", ""stats"": [{ ""statId"": ""maxHp"", ""value"": 8 }], ""experience"": 3, ""money"": 2 }
  ]
}";

        public static readonly string Skills = @"{
  ""skills"": [{ ""id"": ""slash"" }]
}";

        public static readonly string Items = @"{
  ""items"": [{ ""id"": """ + Potion + @""", ""nameKey"": ""item.potion"", ""price"": 10, ""maxStack"": 9 }]
}";

        public static readonly string Gear = @"{
  ""slots"": [{ ""id"": ""weapon"", ""itemKinds"": [""sword""] }],
  ""items"": [{ ""id"": """ + Sword + @""", ""kind"": ""sword"" }]
}";

        public static readonly string Maps = @"{
  ""maps"": [
    { ""id"": ""village"", ""visualId"": ""town"" },
    { ""id"": ""meadow"", ""troopIds"": [""slimes""] }
  ]
}";

        public static readonly string Troops = @"{
  ""troops"": [{ ""id"": ""slimes"", ""enemyIds"": [""slime"", ""slime""] }]
}";

        public static readonly string Rules = @"{
  ""maxPartySize"": 3,
  ""maxMoney"": 1000,
  ""start"": {
    ""mapId"": ""village"",
    ""x"": 2,
    ""y"": 3,
    ""members"": [""hero""],
    ""money"": 50,
    ""items"": [{ ""itemId"": """ + Potion + @""", ""count"": 2 }]
  }
}";

        public static readonly string FieldText = @"{
  ""regions"": [
    { ""id"": ""plains"", ""troops"": [{ ""troopId"": ""slimes"" }], ""safeSteps"": 1, ""chancePerStep"": 0.3, ""maxChance"": 0.95 }
  ],
  ""maps"": [
    {
      ""id"": ""village"",
      ""rows"": [
        ""########"",
        ""#......#"",
        ""#......#"",
        ""#......="",
        ""#......#"",
        ""########""
      ],
      ""legend"": [
        { ""symbol"": ""#"", ""passable"": false, ""visualId"": ""wall"" },
        { ""symbol"": ""."", ""visualId"": ""floor"" },
        { ""symbol"": ""="", ""visualId"": ""road"" }
      ],
      ""npcs"": [
        { ""id"": ""elder"", ""x"": 4, ""y"": 1, ""scriptId"": ""elder-talk"", ""visualId"": ""elder"" },
        { ""id"": ""guard"", ""x"": 5, ""y"": 4, ""route"": [""Right"", ""Left""], ""stepSeconds"": 1 }
      ],
      ""things"": [
        { ""id"": ""sign"", ""x"": 3, ""y"": 1, ""scriptId"": ""sign"", ""solid"": true },
        { ""id"": ""post"", ""x"": 6, ""y"": 1, ""scriptId"": ""post-ask"", ""solid"": true },
        { ""id"": ""trap"", ""x"": 2, ""y"": 4, ""scriptId"": ""trap"", ""trigger"": ""Step"" }
      ],
      ""chests"": [
        { ""id"": ""chest"", ""x"": 1, ""y"": 1, ""items"": [{ ""itemId"": """ + Potion + @""", ""count"": 1 }], ""money"": 5, ""visualId"": ""box"" }
      ],
      ""entrances"": [{ ""id"": ""east"", ""x"": 6, ""y"": 3, ""facing"": ""Left"" }],
      ""exits"": [{ ""id"": ""to-meadow"", ""x"": 7, ""y"": 3, ""toMapId"": ""meadow"", ""toEntranceId"": ""west"" }]
    },
    {
      ""id"": ""meadow"",
      ""rows"": [
        ""##########"",
        ""=,,,,,,,,#"",
        ""##########""
      ],
      ""legend"": [
        { ""symbol"": ""#"", ""passable"": false, ""visualId"": ""wall"" },
        { ""symbol"": "","", ""regionId"": ""plains"" },
        { ""symbol"": ""="" }
      ],
      ""entrances"": [{ ""id"": ""west"", ""x"": 1, ""y"": 1, ""facing"": ""Right"" }],
      ""exits"": [{ ""id"": ""to-village"", ""x"": 0, ""y"": 1, ""toMapId"": ""village"", ""toEntranceId"": ""east"" }]
    }
  ]
}";

        public static readonly string ScriptsText = @"{
  ""scripts"": [
    {
      ""id"": ""elder-talk"",
      ""commands"": [
        { ""type"": ""line"", ""speakerKey"": ""npc.elder"", ""lineKey"": ""elder.hello"" },
        { ""type"": ""line"", ""speakerKey"": ""npc.elder"", ""lineKey"": ""elder.bye"" }
      ]
    },
    { ""id"": ""sign"", ""commands"": [{ ""type"": ""line"", ""lineKey"": ""sign.read"" }] },
    {
      ""id"": ""post-ask"",
      ""commands"": [
        { ""type"": ""line"", ""lineKey"": ""post.ask"" },
        { ""type"": ""choice"", ""options"": [
          { ""lineKey"": ""post.east"", ""to"": ""east"" },
          { ""lineKey"": ""post.west"", ""to"": ""west"" },
          { ""lineKey"": ""post.stay"", ""to"": ""stay"" }
        ] },
        { ""label"": ""east"", ""type"": ""line"", ""lineKey"": ""post.went-east"" },
        { ""type"": ""end"" },
        { ""label"": ""west"", ""type"": ""line"", ""lineKey"": ""post.went-west"" },
        { ""type"": ""end"" },
        { ""label"": ""stay"", ""type"": ""line"", ""lineKey"": ""post.stayed"" }
      ]
    },
    { ""id"": ""trap"", ""commands"": [{ ""type"": ""line"", ""lineKey"": ""trap.sprung"" }] }
  ]
}";

        public static Content ReadContent()
        {
            var files = new Dictionary<ContentFile, string>
            {
                { ContentFile.Stats, Stats },
                { ContentFile.LevelCurve, LevelCurve },
                { ContentFile.Members, Members },
                { ContentFile.Enemies, Enemies },
                { ContentFile.Skills, Skills },
                { ContentFile.Items, Items },
                { ContentFile.Gear, Gear },
                { ContentFile.Maps, Maps },
                { ContentFile.Troops, Troops },
                { ContentFile.Rules, Rules },
            };
            return ContentJson.Read(file => new GameKit.Core.ContentSource(
                files.TryGetValue(file, out var text) ? text : null,
                DataFiles.ResourcePathOf(file) + ".json"));
        }

        public static FieldContent ReadField(Content content)
        {
            var files = new Dictionary<FieldFile, string>
            {
                { FieldFile.Field, FieldText },
                { FieldFile.Scripts, ScriptsText },
            };
            return FieldContentJson.Read(content, file => new GameKit.Core.ContentSource(
                files.TryGetValue(file, out var text) ? text : null,
                DataFiles.ResourcePathOf(file) + ".json"));
        }
    }
}
