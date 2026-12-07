using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    public static class PlaceJson
    {
        public const string PlacesItem = "places";

        public const string IdItem = SpecJsonReader.IdItem;
        public const string NameKeyItem = "nameKey";
        public const string DescriptionKeyItem = "descriptionKey";

        private const string _kind = "adv places JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { PlacesItem };

        public static IReadOnlyList<string> PlaceItemNames { get; } = new[] { IdItem, NameKeyItem, DescriptionKeyItem };

        public static IReadOnlyList<PlaceSpec> Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
                SpecJsonReader.ReadUniqueList(fields, PlacesItem, PlaceItemNames, ReadPlace, p => p.Id, "place", MissingList.Required));
        }

        private static PlaceSpec ReadPlace(ServerDataJson.Fields fields)
        {
            var id = SpecJsonReader.RequireText(fields, IdItem);
            var nameKey = SpecJsonReader.RequireText(fields, NameKeyItem);
            var descriptionKey = fields.ReadString(DescriptionKeyItem, null);
            return new PlaceSpec(id, nameKey, descriptionKey);
        }
    }
}
