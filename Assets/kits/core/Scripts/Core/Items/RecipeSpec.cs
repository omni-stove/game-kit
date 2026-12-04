using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class RecipeSpec
    {
        // 材料もできる物もゲームの持ち物 (inventory.json) の Id で決まり、キットの既定の持ち物は空なので、レシピも空を既定にする。
        public static IReadOnlyList<Recipe> DefaultRecipes { get; } = Array.Empty<Recipe>();

        public static RecipeSpec Default { get; } = new RecipeSpec();

        public RecipeSpec(IReadOnlyList<Recipe> recipes = null)
        {
            Recipes = recipes == null ? DefaultRecipes : SpecLists.UniqueById(recipes, r => r.Id, nameof(recipes));
        }

        public IReadOnlyList<Recipe> Recipes { get; }

        public Recipe Find(string id)
        {
            return SpecLists.FindById(Recipes, r => r.Id, id);
        }
    }

    public sealed class Recipe
    {
        public const int DefaultOutputCount = 1;
        public const float DefaultSeconds = 0f;

        public Recipe(
            string id,
            IReadOnlyList<ItemCount> materials,
            string outputItemId,
            int outputCount = DefaultOutputCount,
            float seconds = DefaultSeconds,
            string stationId = null,
            string nameKey = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            Materials = Listed(materials);
            OutputItemId = SpecGuard.LowercaseUuid(outputItemId, nameof(outputItemId));
            OutputCount = SpecGuard.AtLeast(outputCount, 1, nameof(outputCount));
            Seconds = SpecGuard.NonNegativeFinite(seconds, nameof(seconds));
            StationId = SpecGuard.ReferenceId(stationId);
            NameKey = SpecGuard.NameKey(nameKey);
            Output = new[] { new ItemCount(OutputItemId, OutputCount) };
        }

        public string Id { get; }

        public string NameKey { get; }

        public IReadOnlyList<ItemCount> Materials { get; }

        public string OutputItemId { get; }

        public int OutputCount { get; }

        // Inventory.TryExchange に渡す形で持ち、作るたびに一覧を作り直さない
        public IReadOnlyList<ItemCount> Output { get; }

        public float Seconds { get; }

        public string StationId { get; }

        public bool NeedsStation => StationId.Length > 0;

        public bool IsTimed => Seconds > 0f;

        public bool CanCraftAt(string stationId)
        {
            return !NeedsStation || string.Equals(StationId, SpecGuard.ReferenceId(stationId), StringComparison.Ordinal);
        }

        private static ItemCount[] Listed(IReadOnlyList<ItemCount> materials)
        {
            if (materials == null)
            {
                throw new ArgumentNullException(nameof(materials));
            }

            // 材料の無いレシピは物を無から作れてしまい、書き忘れと見分けられない。
            if (materials.Count == 0)
            {
                throw new ArgumentException("materials must have at least one entry", nameof(materials));
            }

            var copy = new ItemCount[materials.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                var material = materials[i];
                if (material.ItemId == null)
                {
                    throw new ArgumentException("materials must not contain an empty entry", nameof(materials));
                }

                var itemId = SpecGuard.LowercaseUuid(material.ItemId, nameof(materials));
                for (var j = 0; j < i; j++)
                {
                    // 同じ材料を 2 行に分けると、足りるかの判定と表示で数が食い違う。
                    if (string.Equals(copy[j].ItemId, itemId, StringComparison.Ordinal))
                    {
                        throw new ArgumentException("materials list the item " + itemId + " twice", nameof(materials));
                    }
                }

                copy[i] = new ItemCount(itemId, material.Count);
            }

            return copy;
        }
    }
}
