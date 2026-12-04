using System;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CraftingTests
    {
        private const string _wood = "0b6f3e1a-2c4d-4e5f-8a9b-1c2d3e4f5a6b";
        private const string _stone = "7d8e9f0a-1b2c-4d3e-9f4a-5b6c7d8e9f0a";
        private const string _plank = "3a4b5c6d-7e8f-4a0b-9c1d-2e3f4a5b6c7d";
        private const string _axe = "c1d2e3f4-a5b6-4c7d-8e9f-0a1b2c3d4e5f";
        private const string _sword = "9e8d7c6b-5a4f-4e3d-8c2b-1a0f9e8d7c6b";
        private const string _unlisted = "11111111-2222-4333-8444-555555555555";

        private const string _workbench = "workbench";

        private static readonly string[] _handRecipes = { "plank" };
        private static readonly string[] _workbenchRecipes = { "plank", "axe", "blade" };
        private static readonly string[] _craftableAtWorkbench = { "plank", "axe" };

        [Test]
        public void EnoughMaterialsCraftAndChangeTheCounts()
        {
            var inventory = NewInventory();
            inventory.Add(_wood, 5);
            var crafting = new Crafting(Recipes(), inventory);

            var result = crafting.Start("plank", null);

            Assert.That(result, Is.EqualTo(CraftResult.Crafted));
            Assert.That(inventory.CountOf(_wood), Is.EqualTo(3));
            Assert.That(inventory.CountOf(_plank), Is.EqualTo(4));
            Assert.That(crafting.IsCrafting, Is.False);
        }

        [Test]
        public void AStationRecipeCraftsAtItsStation()
        {
            var inventory = NewInventory();
            inventory.Add(_wood, 3);
            inventory.Add(_stone, 1);
            var crafting = new Crafting(Recipes(), inventory);

            var result = crafting.Start("axe", " workbench ");

            Assert.That(result, Is.EqualTo(CraftResult.Crafted));
            Assert.That(inventory.CountOf(_wood), Is.EqualTo(1));
            Assert.That(inventory.CountOf(_stone), Is.EqualTo(0));
            Assert.That(inventory.CountOf(_axe), Is.EqualTo(1));
        }

        [Test]
        public void TooFewMaterialsAreRefusedWithoutChangingTheCounts()
        {
            var inventory = NewInventory();
            inventory.Add(_wood, 1);
            var crafting = new Crafting(Recipes(), inventory);

            var result = crafting.Start("plank", null);

            Assert.That(result, Is.EqualTo(CraftResult.MissingMaterials));
            Assert.That(crafting.Check("plank", null), Is.EqualTo(CraftResult.MissingMaterials));
            Assert.That(crafting.MissingOf(crafting.Recipes.Find("plank"), _wood), Is.EqualTo(1));
            Assert.That(crafting.MissingOf(crafting.Recipes.Find("plank"), _stone), Is.EqualTo(0));
            Assert.That(inventory.CountOf(_wood), Is.EqualTo(1));
            Assert.That(inventory.CountOf(_plank), Is.EqualTo(0));
        }

        [Test]
        public void AnOutputThatDoesNotFitIsRefusedWithoutChangingTheCounts()
        {
            // 山は 2 つまで。木を 2 本使っても木の山が残り、石の山もあるので、板の山を置く所が無い
            var inventory = NewInventory(new InventoryRule(maxStacks: 2));
            inventory.Add(_wood, 4);
            inventory.Add(_stone, 1);
            var crafting = new Crafting(Recipes(), inventory);
            var changes = 0;
            inventory.Changed += () => changes++;

            var result = crafting.Start("plank", null);

            Assert.That(result, Is.EqualTo(CraftResult.NoRoom));
            Assert.That(inventory.CountOf(_wood), Is.EqualTo(4));
            Assert.That(inventory.CountOf(_stone), Is.EqualTo(1));
            Assert.That(inventory.CountOf(_plank), Is.EqualTo(0));
            Assert.That(inventory.Stacks.Count, Is.EqualTo(2));
            Assert.That(changes, Is.EqualTo(0));
        }

        [Test]
        public void UsedUpMaterialsMakeRoomForTheOutput()
        {
            var inventory = NewInventory(new InventoryRule(maxStacks: 2));
            inventory.Add(_wood, 2);
            inventory.Add(_stone, 1);
            var crafting = new Crafting(Recipes(), inventory);

            var result = crafting.Start("plank", null);

            Assert.That(result, Is.EqualTo(CraftResult.Crafted));
            Assert.That(inventory.CountOf(_wood), Is.EqualTo(0));
            Assert.That(inventory.CountOf(_stone), Is.EqualTo(1));
            Assert.That(inventory.CountOf(_plank), Is.EqualTo(4));
            Assert.That(inventory.Stacks.Count, Is.EqualTo(2));
        }

        [Test]
        public void AnOutputOverTheWeightLimitIsRefused()
        {
            // 木 2 本 (重さ 2) を使って板 4 枚 (重さ 4) を足すと、上限 5 に対して 3 + 4 = 7 になる
            var inventory = NewInventory(new InventoryRule(maxWeight: 5f));
            inventory.Add(_wood, 5);
            var crafting = new Crafting(Recipes(), inventory);

            Assert.That(crafting.Start("plank", null), Is.EqualTo(CraftResult.NoRoom));
            Assert.That(inventory.CountOf(_wood), Is.EqualTo(5));
        }

        [Test]
        public void TheWrongStationIsRefused()
        {
            var inventory = NewInventory();
            inventory.Add(_wood, 3);
            inventory.Add(_stone, 1);
            var crafting = new Crafting(Recipes(), inventory);

            Assert.That(crafting.Start("axe", null), Is.EqualTo(CraftResult.WrongStation));
            Assert.That(crafting.Start("axe", "forge"), Is.EqualTo(CraftResult.WrongStation));
            Assert.That(inventory.CountOf(_wood), Is.EqualTo(3));
            Assert.That(inventory.CountOf(_stone), Is.EqualTo(1));
            Assert.That(inventory.CountOf(_axe), Is.EqualTo(0));
        }

        [Test]
        public void AHandRecipeCraftsAtAnyStation()
        {
            var inventory = NewInventory();
            inventory.Add(_wood, 2);
            var crafting = new Crafting(Recipes(), inventory);

            Assert.That(crafting.Start("plank", _workbench), Is.EqualTo(CraftResult.Crafted));
            Assert.That(inventory.CountOf(_plank), Is.EqualTo(4));
        }

        [Test]
        public void TheStationIsCheckedBeforeTheMaterials()
        {
            var crafting = new Crafting(Recipes(), NewInventory());

            Assert.That(crafting.Check("axe", null), Is.EqualTo(CraftResult.WrongStation));
            Assert.That(crafting.Check("axe", _workbench), Is.EqualTo(CraftResult.MissingMaterials));
        }

        [Test]
        public void AnUnknownRecipeOrItemIsRefused()
        {
            var unlisted = new RecipeSpec(new[]
            {
                new Recipe("ghost", new[] { new ItemCount(_wood, 1) }, _unlisted),
                new Recipe("held", new[] { new ItemCount(_wood, 1) }, _sword),
                new Recipe("lost", new[] { new ItemCount(_unlisted, 1) }, _plank),
                new Recipe("heldMaterial", new[] { new ItemCount(_sword, 1) }, _plank),
            });
            var inventory = NewInventory();
            inventory.Add(_wood, 5);
            var crafting = new Crafting(unlisted, inventory);
            Assert.That(crafting.Start("heldMaterial", null), Is.EqualTo(CraftResult.UnknownItem));
            Assert.That(inventory.TryExchange(new[] { new ItemCount(_sword, 1) }, new[] { new ItemCount(_plank, 1) }), Is.False);

            Assert.That(crafting.Start("nothing", null), Is.EqualTo(CraftResult.UnknownRecipe));
            Assert.That(crafting.Check("nothing", null), Is.EqualTo(CraftResult.UnknownRecipe));
            Assert.That(crafting.Start("ghost", null), Is.EqualTo(CraftResult.UnknownItem));
            Assert.That(crafting.Start("held", null), Is.EqualTo(CraftResult.UnknownItem));
            Assert.That(crafting.Start("lost", null), Is.EqualTo(CraftResult.UnknownItem));
            Assert.That(inventory.CountOf(_wood), Is.EqualTo(5));
        }

        [Test]
        public void ATimedRecipeCraftsWhenItsTimeHasPassed()
        {
            var inventory = NewInventory();
            inventory.Add(_stone, 3);
            var crafting = new Crafting(Recipes(), inventory);

            Assert.That(crafting.Start("blade", _workbench), Is.EqualTo(CraftResult.Started));
            Assert.That(crafting.IsCrafting, Is.True);
            Assert.That(crafting.Current.Id, Is.EqualTo("blade"));
            Assert.That(crafting.CurrentStationId, Is.EqualTo(_workbench));
            Assert.That(inventory.CountOf(_stone), Is.EqualTo(3), "materials stay until the time has passed");

            Assert.That(crafting.Advance(1f), Is.EqualTo(CraftResult.InProgress));
            Assert.That(crafting.Elapsed, Is.EqualTo(1f));
            Assert.That(crafting.Progress, Is.EqualTo(0.25f));
            Assert.That(crafting.Remaining, Is.EqualTo(3f));
            Assert.That(crafting.Start("plank", null), Is.EqualTo(CraftResult.Busy));

            Assert.That(crafting.Advance(3.5f), Is.EqualTo(CraftResult.Crafted));
            Assert.That(inventory.CountOf(_stone), Is.EqualTo(1));
            Assert.That(inventory.CountOf(_axe), Is.EqualTo(1));
            Assert.That(crafting.IsCrafting, Is.False);
            Assert.That(crafting.Current, Is.Null);
            Assert.That(crafting.Progress, Is.EqualTo(0f));
            Assert.That(crafting.Advance(1f), Is.EqualTo(CraftResult.Idle));
        }

        [Test]
        public void ATimedRecipeStopsWithTheReasonWhenTheMaterialsAreGoneAtTheEnd()
        {
            var inventory = NewInventory();
            inventory.Add(_stone, 2);
            var crafting = new Crafting(Recipes(), inventory);
            crafting.Start("blade", _workbench);

            inventory.Remove(_stone, 1);

            Assert.That(crafting.Advance(4f), Is.EqualTo(CraftResult.MissingMaterials));
            Assert.That(crafting.IsCrafting, Is.False);
            Assert.That(inventory.CountOf(_stone), Is.EqualTo(1));
            Assert.That(inventory.CountOf(_axe), Is.EqualTo(0));
        }

        [Test]
        public void CancelStopsATimedRecipeWithoutUsingMaterials()
        {
            var inventory = NewInventory();
            inventory.Add(_stone, 2);
            var crafting = new Crafting(Recipes(), inventory);
            crafting.Start("blade", _workbench);
            crafting.Advance(2f);

            Assert.That(crafting.Cancel(), Is.True);
            Assert.That(crafting.Cancel(), Is.False);
            Assert.That(crafting.IsCrafting, Is.False);
            Assert.That(crafting.Elapsed, Is.EqualTo(0f));
            Assert.That(crafting.Advance(4f), Is.EqualTo(CraftResult.Idle));
            Assert.That(inventory.CountOf(_stone), Is.EqualTo(2));
            Assert.That(inventory.CountOf(_axe), Is.EqualTo(0));
        }

        [Test]
        public void AdvanceRefusesABadTime()
        {
            var crafting = new Crafting(Recipes(), NewInventory());

            Assert.Throws<ArgumentOutOfRangeException>(() => crafting.Advance(-1f));
            Assert.That(() => crafting.Advance(float.PositiveInfinity), Throws.InstanceOf<ArgumentException>());
        }

        [Test]
        public void TheListsShowTheRecipesForAStation()
        {
            var inventory = NewInventory();
            inventory.Add(_wood, 2);
            inventory.Add(_stone, 1);
            var crafting = new Crafting(Recipes(), inventory);

            Assert.That(crafting.RecipesAt(null).Select(r => r.Id), Is.EqualTo(_handRecipes));
            Assert.That(crafting.RecipesAt(_workbench).Select(r => r.Id), Is.EqualTo(_workbenchRecipes));
            Assert.That(crafting.Craftable(null).Select(r => r.Id), Is.EqualTo(_handRecipes));
            Assert.That(crafting.Craftable(_workbench).Select(r => r.Id), Is.EqualTo(_craftableAtWorkbench));
            Assert.That(crafting.Craftable(_workbench)[1].NameKey, Is.EqualTo("recipe.axe"));
        }

        [Test]
        public void ACraftChangesTheInventoryOnce()
        {
            var inventory = NewInventory();
            inventory.Add(_wood, 2);
            var crafting = new Crafting(Recipes(), inventory);
            var changes = 0;
            inventory.Changed += () => changes++;

            crafting.Start("plank", null);

            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void ARecipeRefusesBadMaterials()
        {
            Assert.Throws<ArgumentNullException>(() => new Recipe("r", null, _plank));
            Assert.Throws<ArgumentException>(() => new Recipe("r", Array.Empty<ItemCount>(), _plank));
            Assert.Throws<ArgumentException>(() => new Recipe("r", new[] { new ItemCount(_wood, 1), new ItemCount(_wood, 2) }, _plank));
            Assert.Throws<ArgumentException>(() => new Recipe("r", new[] { new ItemCount("wood", 1) }, _plank));
            Assert.Throws<ArgumentException>(() => new Recipe("r", new[] { default(ItemCount) }, _plank));
            Assert.Throws<ArgumentException>(() => new Recipe(" ", new[] { new ItemCount(_wood, 1) }, _plank));
        }

        [Test]
        public void ExchangeTakesAndGivesTogetherOrNotAtAll()
        {
            var inventory = NewInventory();
            inventory.Add(_wood, 3);
            var take = new[] { new ItemCount(_wood, 2) };

            Assert.That(inventory.CanExchange(take, new[] { new ItemCount(_plank, 1) }), Is.True);
            Assert.That(inventory.CountOf(_wood), Is.EqualTo(3), "CanExchange only looks");
            Assert.That(inventory.TryExchange(new[] { new ItemCount(_wood, 4) }, new[] { new ItemCount(_plank, 1) }), Is.False);
            Assert.That(inventory.TryExchange(take, new[] { new ItemCount(_sword, 1) }), Is.False);
            Assert.That(inventory.CountOf(_wood), Is.EqualTo(3));
            Assert.That(inventory.TryExchange(take, new[] { new ItemCount(_plank, 1) }), Is.True);
            Assert.That(inventory.CountOf(_wood), Is.EqualTo(1));
            Assert.That(inventory.CountOf(_plank), Is.EqualTo(1));
            Assert.Throws<ArgumentNullException>(() => inventory.TryExchange(null, take));
            Assert.Throws<ArgumentNullException>(() => inventory.CanExchange(take, null));
        }

        private static RecipeSpec Recipes()
        {
            return new RecipeSpec(new[]
            {
                new Recipe("plank", new[] { new ItemCount(_wood, 2) }, _plank, outputCount: 4, nameKey: "recipe.plank"),
                new Recipe("axe", new[] { new ItemCount(_wood, 2), new ItemCount(_stone, 1) }, _axe, stationId: _workbench, nameKey: "recipe.axe"),
                new Recipe("blade", new[] { new ItemCount(_stone, 2) }, _axe, seconds: 4f, stationId: _workbench, nameKey: "recipe.blade"),
            });
        }

        private static Inventory NewInventory(InventoryRule rule = null)
        {
            var items = new[]
            {
                new ItemSpec(_wood, "item.wood", maxStack: 10, weight: 1f),
                new ItemSpec(_stone, "item.stone", maxStack: 10, weight: 1f),
                new ItemSpec(_plank, "item.plank", maxStack: 10, weight: 1f),
                new ItemSpec(_axe, "item.axe"),
                new ItemSpec(_sword, "item.sword", parts: new IItemPart[] { new HeldPart("sword") }),
            };
            return new Inventory(new ItemCatalog(items, rule ?? InventoryRule.Default));
        }

        private sealed class HeldPart : IHeldItemPart
        {
            public HeldPart(string heldId)
            {
                HeldId = heldId;
            }

            public string HeldId { get; }

            public void Check(ItemSpec item)
            {
            }

            public void CheckIn(ItemSpec item, ItemCatalog catalog)
            {
            }
        }
    }
}
