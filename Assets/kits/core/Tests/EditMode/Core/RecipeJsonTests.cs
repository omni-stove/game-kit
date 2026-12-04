using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class RecipeJsonTests
    {
        private const string _source = "recipes.json";
        private const string _wood = "0b6f3e1a-2c4d-4e5f-8a9b-1c2d3e4f5a6b";
        private const string _stone = "7d8e9f0a-1b2c-4d3e-9f4a-5b6c7d8e9f0a";
        private const string _axe = "c1d2e3f4-a5b6-4c7d-8e9f-0a1b2c3d4e5f";

        private static readonly string[] _expectedItemNames = { "recipes" };
        private static readonly string[] _expectedRecipeItemNames = { "id", "materials", "outputItemId", "outputCount", "seconds", "stationId", "nameKey" };
        private static readonly string[] _expectedMaterialItemNames = { "itemId", "count" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = RecipeJson.Parse(
                "{\"recipes\": [{\"id\": \"axe\", \"materials\": ["
                + "{\"itemId\": \"" + _wood + "\", \"count\": 3},"
                + " {\"itemId\": \"" + _stone + "\"}],"
                + " \"outputItemId\": \"" + _axe + "\", \"outputCount\": 2, \"seconds\": 1.5,"
                + " \"stationId\": \"workbench\", \"nameKey\": \"recipe.axe\"}]}",
                _source);

            Assert.That(spec.Recipes.Count, Is.EqualTo(1));
            var recipe = spec.Find("axe");
            Assert.That(recipe, Is.SameAs(spec.Recipes[0]));
            Assert.That(recipe.Materials.Count, Is.EqualTo(2));
            Assert.That(recipe.Materials[0].ItemId, Is.EqualTo(_wood));
            Assert.That(recipe.Materials[0].Count, Is.EqualTo(3));
            Assert.That(recipe.Materials[1].ItemId, Is.EqualTo(_stone));
            Assert.That(recipe.Materials[1].Count, Is.EqualTo(1));
            Assert.That(recipe.OutputItemId, Is.EqualTo(_axe));
            Assert.That(recipe.OutputCount, Is.EqualTo(2));
            Assert.That(recipe.Output.Count, Is.EqualTo(1));
            Assert.That(recipe.Output[0].ItemId, Is.EqualTo(_axe));
            Assert.That(recipe.Output[0].Count, Is.EqualTo(2));
            Assert.That(recipe.Seconds, Is.EqualTo(1.5f));
            Assert.That(recipe.IsTimed, Is.True);
            Assert.That(recipe.StationId, Is.EqualTo("workbench"));
            Assert.That(recipe.NeedsStation, Is.True);
            Assert.That(recipe.NameKey, Is.EqualTo("recipe.axe"));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var spec = RecipeJson.Parse("{}", _source);
            var bare = RecipeJson.Parse(
                "{\"recipes\": [{\"id\": \"axe\", \"materials\": [{\"itemId\": \"" + _wood + "\"}], \"outputItemId\": \"" + _axe + "\"}]}",
                _source);

            Assert.That(spec.Recipes, Is.Empty);
            Assert.That(RecipeSpec.Default.Recipes, Is.Empty);
            var recipe = bare.Recipes[0];
            Assert.That(recipe.Materials[0].Count, Is.EqualTo(1));
            Assert.That(recipe.OutputCount, Is.EqualTo(1));
            Assert.That(recipe.Seconds, Is.EqualTo(0f));
            Assert.That(recipe.IsTimed, Is.False);
            Assert.That(recipe.StationId, Is.EqualTo(string.Empty));
            Assert.That(recipe.NeedsStation, Is.False);
            Assert.That(recipe.NameKey, Is.EqualTo(string.Empty));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(RecipeJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(RecipeJson.RecipeItemNames, Is.EqualTo(_expectedRecipeItemNames));
            Assert.That(RecipeJson.MaterialItemNames, Is.EqualTo(_expectedMaterialItemNames));
            Assert.That(RecipeJson.ResourcePath, Is.EqualTo("Tuning/recipes"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var noMaterials = Reject("{\"recipes\": [{\"id\": \"r\", \"outputItemId\": \"" + _axe + "\"}]}");
            var emptyMaterials = Reject("{\"recipes\": [{\"id\": \"r\", \"materials\": [], \"outputItemId\": \"" + _axe + "\"}]}");
            var noOutput = Reject("{\"recipes\": [{\"id\": \"r\", \"materials\": [" + Wood() + "]}]}");
            var materialId = Reject(OneRecipe("{\"itemId\": \"wood\"}"));
            var materialCount = Reject(OneRecipe("{\"itemId\": \"" + _wood + "\", \"count\": 0}"));
            var twice = Reject(OneRecipe(Wood() + ", " + Wood()));
            var outputId = Reject("{\"recipes\": [{\"id\": \"r\", \"materials\": [" + Wood() + "], \"outputItemId\": \"axe\"}]}");
            var outputCount = Reject(OneRecipe(Wood(), ", \"outputCount\": 0"));
            var seconds = Reject(OneRecipe(Wood(), ", \"seconds\": -1"));
            var sameId = Reject("{\"recipes\": [" + RecipeBody("a") + ", " + RecipeBody("a") + "]}");

            Assert.That(noMaterials.Item, Is.EqualTo("recipes[0].materials"));
            Assert.That(emptyMaterials.Item, Is.EqualTo("recipes[0].materials"));
            Assert.That(noOutput.Item, Is.EqualTo("recipes[0].outputItemId"));
            Assert.That(materialId.Item, Is.EqualTo("recipes[0].materials[0].itemId"));
            Assert.That(materialId.Message, Does.Contain("UUID"));
            Assert.That(materialCount.Item, Is.EqualTo("recipes[0].materials[0].count"));
            Assert.That(twice.Item, Is.EqualTo("recipes[0].materials"));
            Assert.That(outputId.Item, Is.EqualTo("recipes[0].outputItemId"));
            Assert.That(outputCount.Item, Is.EqualTo("recipes[0].outputCount"));
            Assert.That(seconds.Item, Is.EqualTo("recipes[0].seconds"));
            Assert.That(sameId.Item, Is.EqualTo("recipes"));
        }

        private static string Wood()
        {
            return "{\"itemId\": \"" + _wood + "\"}";
        }

        private static string OneRecipe(string materials, string extra = "")
        {
            return "{\"recipes\": [{\"id\": \"r\", \"materials\": [" + materials + "], \"outputItemId\": \"" + _axe + "\"" + extra + "}]}";
        }

        private static string RecipeBody(string id)
        {
            return "{\"id\": \"" + id + "\", \"materials\": [" + Wood() + "], \"outputItemId\": \"" + _axe + "\"}";
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => RecipeJson.Parse(json, _source));
        }
    }
}
