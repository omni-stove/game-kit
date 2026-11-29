using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // 規則をコードで組まずに言語の一覧の JSON から読むのは、ゲームが data に書く形のまま確かめるため。
    // culture を書かないのは、プラットフォームの地域データで区切りの文字や日付の並びが揺れないようにするため。
    internal static class LanguageRulesFixture
    {
        public const string Json =
            "{'languages':["
            + "{'code':'en','name':'English',"
            + "'plural':{'one':'i = 1 and v = 0 @integer 1'},"
            + "'format':{'decimalSeparator':'.','groupSeparator':',','shortDate':'M/d/yyyy','longDate':'MMMM d, yyyy','shortTime':'h:mm tt','longTime':'h:mm:ss tt'}},"
            + "{'code':'ja','name':'日本語',"
            + "'format':{'decimalSeparator':'.','groupSeparator':',','shortDate':'yyyy/MM/dd','longDate':'yyyy年M月d日','shortTime':'H:mm','longTime':'H:mm:ss'}},"
            + "{'code':'ru','name':'Русский',"
            + "'plural':{"
            + "'one':'v = 0 and i % 10 = 1 and i % 100 != 11',"
            + "'few':'v = 0 and i % 10 = 2..4 and i % 100 != 12..14',"
            + "'many':'v = 0 and i % 10 = 0 or v = 0 and i % 10 = 5..9 or v = 0 and i % 100 = 11..14',"
            + "'other':''},"
            + "'format':{'decimalSeparator':',','groupSeparator':'\\u00a0','shortDate':'dd.MM.yyyy','shortTime':'H:mm','longTime':'H:mm:ss'}}"
            + "]}";

        public static readonly GameLanguage Russian = new GameLanguage("ru");

        public static GameLanguageList List()
        {
            var warnings = new List<string>();
            var files = new[] { new KeyValuePair<string, string>("rules", Json.Replace('\'', '"')) };
            Assert.That(GameLanguageList.TryRead(files, warnings.Add, out var list, out var error), Is.True, error);
            Assert.That(warnings, Is.Empty);
            return list;
        }

        public static LanguageRules Rules(string code)
        {
            return List().RulesOf(new GameLanguage(code));
        }
    }
}
