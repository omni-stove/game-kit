using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core.Tests
{
    // テストで使う小さな内容。ファイルごとの JSON を差し替えて、壊れた場合を作れるようにする。
    internal static class TestContent
    {
        public const string Potion = "11111111-1111-4111-8111-111111111111";
        public const string Sword = "22222222-2222-4222-8222-222222222222";
        public const string Armor = "33333333-3333-4333-8333-333333333333";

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
      ""stats"": [{ ""statId"": ""maxHp"", ""value"": 20 }, { ""statId"": ""maxMp"", ""value"": 6 }, { ""statId"": ""attack"", ""value"": 5 }],
      ""skillIds"": [""slash""],
      ""equipment"": [{ ""slotId"": ""weapon"", ""itemId"": """ + Sword + @""" }]
    },
    {
      ""id"": ""mage"",
      ""level"": 2,
      ""stats"": [{ ""statId"": ""maxHp"", ""value"": 12 }, { ""statId"": ""maxMp"", ""value"": 10 }],
      ""skillIds"": [""fire""]
    }
  ]
}";

        public static readonly string Enemies = @"{
  ""enemies"": [
    { ""id"": ""slime"", ""stats"": [{ ""statId"": ""maxHp"", ""value"": 8 }], ""experience"": 3, ""money"": 2 }
  ]
}";

        public static readonly string Skills = @"{
  ""skills"": [
    { ""id"": ""slash"" },
    { ""id"": ""fire"", ""mpCost"": 4 }
  ]
}";

        public static readonly string Items = @"{
  ""items"": [{ ""id"": """ + Potion + @""", ""nameKey"": ""item.potion"", ""price"": 10, ""maxStack"": 9 }]
}";

        public static readonly string Gear = @"{
  ""slots"": [
    { ""id"": ""weapon"", ""itemKinds"": [""sword""] },
    { ""id"": ""body"", ""itemKinds"": [""armor""] }
  ],
  ""items"": [
    { ""id"": """ + Sword + @""", ""kind"": ""sword"", ""modifiers"": [{ ""statId"": ""attack"", ""kind"": ""Flat"", ""value"": 3 }] },
    { ""id"": """ + Armor + @""", ""kind"": ""armor"", ""modifiers"": [{ ""statId"": ""maxHp"", ""kind"": ""Flat"", ""value"": 10 }] }
  ]
}";

        public static readonly string Maps = @"{
  ""maps"": [
    { ""id"": ""village"" },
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

        public static Dictionary<ContentFile, string> Files()
        {
            return new Dictionary<ContentFile, string>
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
        }

        public static Content Read(Dictionary<ContentFile, string> files)
        {
            return ContentJson.Read(file => new ContentSource(
                files.TryGetValue(file, out var text) ? text : null,
                SourceNameOf(file)));
        }

        // Resources/Rpg に置いたときの名前で読ませ、誤りの文に出る名前を確かめられるようにする。
        public static string SourceNameOf(ContentFile file)
        {
            return ContentFiles.Folder + "/" + ContentFiles.NameOf(file) + ".json";
        }

        public static Content Read()
        {
            return Read(Files());
        }

        public static Content With(ContentFile file, string text)
        {
            var files = Files();
            files[file] = text;
            return Read(files);
        }
    }
}
