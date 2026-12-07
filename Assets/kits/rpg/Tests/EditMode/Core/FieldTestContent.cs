using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core.Tests
{
    // テストで使う小さなフィールド。TestContent の village と meadow に地形を付ける。
    //
    // village (8x6)            meadow (10x3)
    //   ########                 ##########
    //   #C.SE.T#                 =,,,,,,,,#   , は出会いのある草地 (plains)
    //   #......#                 ##########
    //   #.@...e=   @ は開始位置 (2, 3)、e は入口 east、= は出口
    //   #.t..G.#   C は宝箱、S は看板、E は長老、T は立て札、t は罠、G は見張り
    //   ########
    internal static class FieldTestContent
    {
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
        { ""symbol"": ""#"", ""passable"": false },
        { ""symbol"": ""."" },
        { ""symbol"": ""="" }
      ],
      ""npcs"": [
        { ""id"": ""elder"", ""x"": 4, ""y"": 1, ""scriptId"": ""elder-talk"" },
        { ""id"": ""guard"", ""x"": 5, ""y"": 4, ""route"": [""Right"", ""Left""], ""stepSeconds"": 1 }
      ],
      ""things"": [
        { ""id"": ""sign"", ""x"": 3, ""y"": 1, ""scriptId"": ""sign"", ""solid"": true },
        { ""id"": ""post"", ""x"": 6, ""y"": 1, ""scriptId"": ""sign"", ""solid"": true },
        { ""id"": ""trap"", ""x"": 2, ""y"": 4, ""scriptId"": ""trap"", ""trigger"": ""Step"" }
      ],
      ""chests"": [
        { ""id"": ""chest"", ""x"": 1, ""y"": 1, ""items"": [{ ""itemId"": """ + TestContent.Potion + @""", ""count"": 1 }], ""money"": 5 }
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
        { ""symbol"": ""#"", ""passable"": false },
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
        { ""type"": ""line"", ""lineKey"": ""elder.hello"" },
        { ""type"": ""line"", ""lineKey"": ""elder.bye"" }
      ]
    },
    { ""id"": ""sign"", ""commands"": [{ ""type"": ""line"", ""lineKey"": ""sign.read"" }] },
    { ""id"": ""trap"", ""commands"": [{ ""type"": ""line"", ""lineKey"": ""trap.sprung"" }] }
  ]
}";

        public static Dictionary<FieldFile, string> Files()
        {
            return new Dictionary<FieldFile, string>
            {
                { FieldFile.Field, FieldText },
                { FieldFile.Scripts, ScriptsText },
            };
        }

        public static FieldContent Read(Content content, Dictionary<FieldFile, string> files)
        {
            return FieldContentJson.Read(content, file => new ContentSource(
                files.TryGetValue(file, out var text) ? text : null,
                SourceNameOf(file)));
        }

        public static string SourceNameOf(FieldFile file)
        {
            return ContentFiles.Folder + "/" + FieldFiles.NameOf(file) + ".json";
        }

        public static FieldContent Read(Content content)
        {
            return Read(content, Files());
        }

        public static FieldContent With(Content content, FieldFile file, string text)
        {
            var files = Files();
            files[file] = text;
            return Read(content, files);
        }

        // 種を 0 にすると、BehaviorRandom の [0, 1) の値は 0.0029, 0.8842, 0.9731, 0.1262 の順に出る。
        public static Field NewField(out Game game, int seed = 0)
        {
            var content = TestContent.Read();
            game = new Game(content);
            var field = new Field(game, Read(content), seed);
            game.Modes.Register(field);
            return field;
        }
    }
}
