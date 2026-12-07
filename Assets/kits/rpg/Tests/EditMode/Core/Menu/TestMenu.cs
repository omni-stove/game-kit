namespace Rpg.Core.Tests
{
    // メニューのテストで使う内容。TestContent の道具と装備に値段と品を足し、menu.json を添える。
    internal static class TestMenu
    {
        public const string Robe = "44444444-4444-4444-8444-444444444444";
        public const string Antidote = "55555555-5555-4555-8555-555555555555";
        public const string Tonic = "66666666-6666-4666-8666-666666666666";
        public const string Charm = "77777777-7777-4777-8777-777777777777";

        public const string Poison = "poison";

        public static readonly string Gear = @"{
  ""slots"": [
    { ""id"": ""weapon"", ""itemKinds"": [""sword""] },
    { ""id"": ""body"", ""itemKinds"": [""armor""] }
  ],
  ""items"": [
    { ""id"": """ + TestContent.Sword + @""", ""kind"": ""sword"", ""price"": 30, ""modifiers"": [{ ""statId"": ""attack"", ""kind"": ""Flat"", ""value"": 3 }] },
    { ""id"": """ + TestContent.Armor + @""", ""kind"": ""armor"", ""price"": 40, ""modifiers"": [{ ""statId"": ""maxHp"", ""kind"": ""Flat"", ""value"": 10 }] },
    { ""id"": """ + Robe + @""", ""kind"": ""armor"", ""price"": 25, ""modifiers"": [{ ""statId"": ""maxHp"", ""kind"": ""Flat"", ""value"": 4 }] }
  ]
}";

        public static readonly string Items = @"{
  ""items"": [
    { ""id"": """ + TestContent.Potion + @""", ""price"": 10, ""maxStack"": 9 },
    { ""id"": """ + Antidote + @""", ""price"": 8 },
    { ""id"": """ + Tonic + @""", ""price"": 20 },
    { ""id"": """ + Charm + @""" }
  ]
}";

        public static readonly string Menu = @"{
  ""wearers"": [{ ""itemId"": """ + Robe + @""", ""memberIds"": [""mage""] }],
  ""items"": [
    { ""itemId"": """ + TestContent.Potion + @""", ""hp"": 10 },
    { ""itemId"": """ + Antidote + @""", ""cures"": [""" + Poison + @"""] },
    { ""itemId"": """ + Tonic + @""", ""target"": ""All"", ""hp"": 5, ""mp"": 5 }
  ],
  ""shops"": [
    { ""id"": ""village-shop"", ""stock"": [""" + TestContent.Potion + @""", """ + TestContent.Sword + @""", """ + TestContent.Armor + @"""], ""sellRate"": 0.5 }
  ],
  ""inns"": [{ ""id"": ""village-inn"", ""price"": 30 }]
}";

        public static string SourceName => ContentFiles.Folder + "/" + MenuJson.FileName + ".json";

        public static Content ReadContent()
        {
            var files = TestContent.Files();
            files[ContentFile.Gear] = Gear;
            files[ContentFile.Items] = Items;
            return TestContent.Read(files);
        }

        public static MenuSpec ReadSpec(Content content, string text)
        {
            return MenuJson.Read(content, new GameKit.Core.ContentSource(text, SourceName));
        }

        public static MenuMode Start()
        {
            var game = new Game(ReadContent());
            var menu = new MenuMode(game, ReadSpec(game.Content, Menu));
            game.Modes.Register(menu);
            return menu;
        }

        public static MenuMode StartOpen()
        {
            var menu = Start();
            menu.Open();
            return menu;
        }
    }
}
