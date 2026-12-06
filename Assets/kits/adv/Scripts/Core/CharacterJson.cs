using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    public static class CharacterJson
    {
        public const string CharactersItem = "characters";

        public const string IdItem = CaseJsonLists.IdItem;
        public const string NameKeyItem = "nameKey";
        public const string ExpressionIdsItem = "expressionIds";

        private const string _kind = "adv characters JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { CharactersItem };

        public static IReadOnlyList<string> CharacterItemNames { get; } = new[] { IdItem, NameKeyItem, ExpressionIdsItem };

        public static IReadOnlyList<CharacterSpec> Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
                CaseJsonLists.ReadUnique(fields, CharactersItem, CharacterItemNames, ReadCharacter, c => c.Id, "character"));
        }

        private static CharacterSpec ReadCharacter(ServerDataJson.Fields fields)
        {
            var id = SpecJsonReader.RequireText(fields, IdItem);
            var nameKey = SpecJsonReader.RequireText(fields, NameKeyItem);
            var expressionIds = SpecJsonReader.ReadStrings(fields, ExpressionIdsItem);
            return new CharacterSpec(id, nameKey, expressionIds);
        }
    }
}
