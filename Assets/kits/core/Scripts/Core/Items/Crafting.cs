using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class Crafting
    {
        public Crafting(RecipeSpec recipes, Inventory inventory)
        {
            Recipes = recipes ?? throw new ArgumentNullException(nameof(recipes));
            Inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        }

        public RecipeSpec Recipes { get; }

        public Inventory Inventory { get; }

        public Recipe Current { get; private set; }

        public string CurrentStationId { get; private set; } = string.Empty;

        public float Elapsed { get; private set; }

        public bool IsCrafting => Current != null;

        public float Progress => Current == null ? 0f : Math.Min(1f, Elapsed / Current.Seconds);

        public float Remaining => Current == null ? 0f : Math.Max(0f, Current.Seconds - Elapsed);

        public CraftResult Check(string recipeId, string stationId)
        {
            var recipe = Recipes.Find(recipeId);
            return recipe == null ? CraftResult.UnknownRecipe : Check(recipe, stationId);
        }

        // 理由の順は、作業台を変えれば済むか・材料を集めれば済むか・所持品を空ければ済むかの順にそろえる
        public CraftResult Check(Recipe recipe, string stationId)
        {
            if (recipe == null)
            {
                throw new ArgumentNullException(nameof(recipe));
            }

            if (!recipe.CanCraftAt(stationId))
            {
                return CraftResult.WrongStation;
            }

            if (!Inventory.Catalog.TryFind(recipe.OutputItemId, out var output) || output.IsHeld)
            {
                return CraftResult.UnknownItem;
            }

            foreach (var material in recipe.Materials)
            {
                // 手に持つ物の山は持ち主が持つ物から作り直されるので、材料にすると使っても減らない
                if (!Inventory.Catalog.TryFind(material.ItemId, out var materialItem) || materialItem.IsHeld)
                {
                    return CraftResult.UnknownItem;
                }
            }

            if (!HasMaterials(recipe))
            {
                return CraftResult.MissingMaterials;
            }

            return Inventory.CanExchange(recipe.Materials, recipe.Output) ? CraftResult.Ready : CraftResult.NoRoom;
        }

        public int MissingOf(Recipe recipe, string itemId)
        {
            if (recipe == null)
            {
                throw new ArgumentNullException(nameof(recipe));
            }

            foreach (var material in recipe.Materials)
            {
                if (string.Equals(material.ItemId, itemId, StringComparison.Ordinal))
                {
                    return Math.Max(0, material.Count - Inventory.CountOf(itemId));
                }
            }

            return 0;
        }

        public IReadOnlyList<Recipe> RecipesAt(string stationId)
        {
            var list = new List<Recipe>();
            foreach (var recipe in Recipes.Recipes)
            {
                if (recipe.CanCraftAt(stationId))
                {
                    list.Add(recipe);
                }
            }

            return list;
        }

        public IReadOnlyList<Recipe> Craftable(string stationId)
        {
            var list = new List<Recipe>();
            foreach (var recipe in Recipes.Recipes)
            {
                if (Check(recipe, stationId) == CraftResult.Ready)
                {
                    list.Add(recipe);
                }
            }

            return list;
        }

        // 材料を始めに減らさず出来上がりで減らすのは、Cancel で材料を戻す手間と、戻す先が埋まっていて戻せない場合を作らないため
        public CraftResult Start(string recipeId, string stationId)
        {
            if (Current != null)
            {
                return CraftResult.Busy;
            }

            var recipe = Recipes.Find(recipeId);
            if (recipe == null)
            {
                return CraftResult.UnknownRecipe;
            }

            var check = Check(recipe, stationId);
            if (check != CraftResult.Ready)
            {
                return check;
            }

            if (!recipe.IsTimed)
            {
                return Make(recipe);
            }

            Current = recipe;
            CurrentStationId = SpecGuard.ReferenceId(stationId);
            Elapsed = 0f;
            return CraftResult.Started;
        }

        // 待つ間に材料を使ったり所持品が埋まったりするので、出来上がりのときに確かめ直し、作れなければその理由を返して作るのをやめる
        public CraftResult Advance(float seconds)
        {
            SpecGuard.NonNegativeFinite(seconds, nameof(seconds));
            if (Current == null)
            {
                return CraftResult.Idle;
            }

            Elapsed = Math.Min(Current.Seconds, Elapsed + seconds);
            if (Elapsed < Current.Seconds)
            {
                return CraftResult.InProgress;
            }

            var recipe = Current;
            var stationId = CurrentStationId;
            Stop();
            var check = Check(recipe, stationId);
            return check == CraftResult.Ready ? Make(recipe) : check;
        }

        public bool Cancel()
        {
            if (Current == null)
            {
                return false;
            }

            Stop();
            return true;
        }

        // 呼ぶ前に Check で Ready を確かめ、TryExchange は CanExchange と同じ判定なので、断られるのは入りきらないときだけ
        private CraftResult Make(Recipe recipe)
        {
            return Inventory.TryExchange(recipe.Materials, recipe.Output) ? CraftResult.Crafted : CraftResult.NoRoom;
        }

        private bool HasMaterials(Recipe recipe)
        {
            foreach (var material in recipe.Materials)
            {
                if (Inventory.CountOf(material.ItemId) < material.Count)
                {
                    return false;
                }
            }

            return true;
        }

        private void Stop()
        {
            Current = null;
            CurrentStationId = string.Empty;
            Elapsed = 0f;
        }
    }
}
