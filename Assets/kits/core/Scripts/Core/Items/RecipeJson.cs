using System.Collections.Generic;

namespace GameKit.Core
{
    public static class RecipeJson
    {
        public const string ResourcePath = "Tuning/recipes";

        public const string RecipesItem = "recipes";

        public const string IdItem = "id";
        public const string MaterialsItem = "materials";
        public const string OutputItemIdItem = "outputItemId";
        public const string OutputCountItem = "outputCount";
        public const string SecondsItem = "seconds";
        public const string StationIdItem = "stationId";
        public const string NameKeyItem = "nameKey";

        public const string ItemIdItem = "itemId";
        public const string CountItem = "count";

        public const int DefaultMaterialCount = 1;

        private const string _kind = "recipe JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { RecipesItem };

        public static IReadOnlyList<string> RecipeItemNames { get; } =
            new[] { IdItem, MaterialsItem, OutputItemIdItem, OutputCountItem, SecondsItem, StationIdItem, NameKeyItem };

        public static IReadOnlyList<string> MaterialItemNames { get; } = new[] { ItemIdItem, CountItem };

        public static RecipeSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var recipes = SpecJsonReader.ReadList(fields, RecipesItem, RecipeItemNames, ReadRecipe);
                return SpecJsonReader.Build(fields, ItemNames, () => new RecipeSpec(recipes));
            });
        }

        private static Recipe ReadRecipe(ServerDataJson.Fields recipe)
        {
            var id = SpecJsonReader.RequireText(recipe, IdItem);
            recipe.Require(MaterialsItem);
            var materials = SpecJsonReader.ReadList(recipe, MaterialsItem, MaterialItemNames, ReadMaterial);
            var outputItemId = SpecJsonReader.RequireText(recipe, OutputItemIdItem);
            var outputCount = recipe.ReadInt(OutputCountItem, Recipe.DefaultOutputCount);
            var seconds = recipe.ReadFloat(SecondsItem, Recipe.DefaultSeconds);
            var stationId = recipe.ReadString(StationIdItem, null);
            var nameKey = recipe.ReadString(NameKeyItem, null);
            return new Recipe(id, materials, outputItemId, outputCount, seconds, stationId, nameKey);
        }

        private static ItemCount ReadMaterial(ServerDataJson.Fields material)
        {
            var itemId = SpecGuard.LowercaseUuid(SpecJsonReader.RequireText(material, ItemIdItem), ItemIdItem);
            var count = material.ReadInt(CountItem, DefaultMaterialCount);
            return new ItemCount(itemId, count);
        }
    }
}
