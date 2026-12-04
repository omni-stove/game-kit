using System;
using System.Linq;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Vector2 = System.Numerics.Vector2;
using Vector3 = System.Numerics.Vector3;

namespace GameKit.Samples.Minimal.Tests
{
    public sealed class MinimalGearTests
    {
        public const string BootsId = "3f6b2a10-8c4d-4e5f-9a6b-7c8d9e0f1a2b";
        public const string SpringShoesId = "4a7c3b21-9d5e-4f60-8b7c-8d9e0f1a2b3c";
        public const string FeetId = "minimal.feet";
        public const string RecipeId = "minimal.recipe.springShoes";

        private const float _dt = 1f / 60f;

        private static readonly MinimalInput _attack = new MinimalInput(Vector2.Zero, false, true);

        private StringTable _en;
        private StringTable _ja;

        [SetUp]
        public void SetUp()
        {
            _en = MinimalTestData.Table(GameLanguage.English);
            _ja = MinimalTestData.Table(GameLanguage.Japanese);
        }

        public static MinimalContent SampleContent()
        {
            return new MinimalContent(
                MinimalData.ReadItems(MinimalTestData.Text(MinimalResources.ItemsPath), MinimalResources.ItemsPath),
                MinimalData.ReadEquipment(MinimalTestData.Text(MinimalResources.EquipmentPath), MinimalResources.EquipmentPath),
                MinimalData.ReadRecipes(MinimalTestData.Text(MinimalResources.RecipesPath), MinimalResources.RecipesPath));
        }

        public static MinimalSpec SampleSpec()
        {
            return MinimalBootstrap.ReadSpec(MinimalTestData.Text(MinimalResources.TuningPath), MinimalResources.TuningPath);
        }

        public static FactionTable SampleFactions()
        {
            return MinimalData.ReadFactions(MinimalTestData.Text(MinimalResources.FactionsPath), MinimalResources.FactionsPath);
        }

        [Test]
        public void TheSampleContentFitsTheSampleTuning()
        {
            var content = SampleContent();

            Assert.That(MinimalData.CheckContent(SampleSpec(), SampleFactions(), content), Is.SameAs(content));
            Assert.That(content.Items.Items.Select(i => i.Id), Is.EqualTo(new[] { BootsId, SpringShoesId }));
            Assert.That(content.Items.Starting.Select(s => s.ItemId), Is.EqualTo(new[] { BootsId }));
            Assert.That(content.Equipment.Slots.Select(s => s.Id), Is.EqualTo(new[] { FeetId }));
            Assert.That(content.Recipes.Recipes.Select(r => r.Id), Is.EqualTo(new[] { RecipeId }));
            Assert.That(content.Recipes.Find(RecipeId).Materials.Single().ItemId, Is.EqualTo(SampleSpec().TrophyItemId), "the shards from the targets are the material");
            Assert.That(content.Recipes.Find(RecipeId).Materials.Single().Count, Is.EqualTo(2));
        }

        [Test]
        public void EveryNameKeyOfTheSampleContentHasTextInEveryLanguage()
        {
            var content = SampleContent();
            var keys = content.Items.Items.Select(i => i.NameKey)
                .Concat(content.Equipment.Slots.Select(s => s.NameKey))
                .Concat(content.Recipes.Recipes.Select(r => r.NameKey))
                .ToArray();

            Assert.That(keys, Has.None.Empty);
            foreach (var key in keys)
            {
                Assert.That(_en.Contains(key), Is.True, "en: " + key);
                Assert.That(_ja.Contains(key), Is.True, "ja: " + key);
            }
        }

        [Test]
        public void ContentThatDoesNotFitIsDroppedAndSaysWhy()
        {
            var equipment = new EquipmentSpec(
                slots: new[] { new EquipmentSlotSpec(FeetId, null) },
                items: new[] { new EquipmentItemSpec(BootsId, new[] { FeetId }) });
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("do not fit"));

            var checkedContent = MinimalData.CheckContent(
                MinimalSpec.Default,
                MinimalFactions.Default,
                new MinimalContent(MinimalItems.Empty, equipment, RecipeSpec.Default));

            Assert.That(checkedContent, Is.SameAs(MinimalContent.Empty), "the boots are not an item the player can carry");
        }

        [Test]
        public void ARecipeForAnItemNobodyCanCarryIsDropped()
        {
            var recipes = new RecipeSpec(new[]
            {
                new Recipe("minimal.recipe.ghost", new[] { new ItemCount(MinimalSpec.DefaultTrophyItemId, 1) }, SpringShoesId),
            });
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("minimal.recipe.ghost"));

            var checkedContent = MinimalData.CheckContent(
                MinimalSpec.Default,
                MinimalFactions.Default,
                new MinimalContent(MinimalItems.Empty, EquipmentSpec.Default, recipes));

            Assert.That(checkedContent, Is.SameAs(MinimalContent.Empty));
        }

        [Test]
        public void TheRoundStartsWithTheStartingItemsAndNothingWorn()
        {
            var game = Started();

            Assert.That(game.Inventory.Catalog.Items.Select(i => i.Id), Is.EqualTo(new[] { MinimalSpec.DefaultTrophyItemId, BootsId, SpringShoesId }));
            Assert.That(game.Inventory.CountOf(BootsId), Is.EqualTo(1));
            Assert.That(game.Inventory.CountOf(SpringShoesId), Is.Zero);
            Assert.That(game.Equipment.ItemIn(FeetId), Is.Null);
            Assert.That(game.MoveSpeed, Is.EqualTo(5f));
            Assert.That(game.JumpSpeed, Is.EqualTo(6f));
        }

        [Test]
        public void TheEquipKeyWearsTheBootsAndTheSpeedGoesUp()
        {
            var game = Started();

            Assert.That(game.CycleEquipment(out var slotId), Is.EqualTo(EquipmentResult.Done));

            Assert.That(slotId, Is.EqualTo(FeetId));
            Assert.That(game.Equipment.ItemIn(FeetId), Is.EqualTo(BootsId));
            Assert.That(game.Inventory.CountOf(BootsId), Is.Zero, "the boots leave the inventory while worn");
            Assert.That(game.MoveSpeed, Is.EqualTo(7f), "5 + the boots' flat 2");
            Assert.That(game.JumpSpeed, Is.EqualTo(6f));
            Assert.That(MinimalLog.Equipment(slotId, EquipmentResult.Done, game.Equipment), Is.EqualTo(
                "[Equipment] minimal.feet: Done, now " + BootsId + "; minimal.moveSpeed=7, minimal.jumpSpeed=6"));

            Assert.That(game.CycleEquipment(out _), Is.EqualTo(EquipmentResult.Done), "nothing else is carried, so the next press takes them off");

            Assert.That(game.Equipment.ItemIn(FeetId), Is.Null);
            Assert.That(game.Inventory.CountOf(BootsId), Is.EqualTo(1));
            Assert.That(game.MoveSpeed, Is.EqualTo(5f));
        }

        [Test]
        public void WithNothingToWearTheEquipKeySaysSo()
        {
            var game = Started();
            game.Inventory.Remove(BootsId, 1);

            Assert.That(game.CycleEquipment(out _), Is.EqualTo(EquipmentResult.NotCarried));
            Assert.That(new MinimalGame(MinimalSpec.Default).CycleEquipment(out var slotId), Is.EqualTo(EquipmentResult.UnknownSlot));
            Assert.That(slotId, Is.Null, "without equipment data there is no slot");
        }

        [Test]
        public void CraftingTheSpringShoesUsesTwoShardsAndTheyRaiseTheJump()
        {
            var game = Started();

            Assert.That(game.CraftFirstReady(out var recipe), Is.EqualTo(CraftResult.MissingMaterials));
            Assert.That(recipe.Id, Is.EqualTo(RecipeId));

            game.Inventory.Add(MinimalSpec.DefaultTrophyItemId, 3);
            var finishedResult = CraftResult.Idle;
            game.CraftFinished += (_, c) => finishedResult = c;
            Assert.That(game.CraftFirstReady(out recipe), Is.EqualTo(CraftResult.Started), "the shoes take 2 seconds");
            Run(game, MinimalInput.None, 2f);

            Assert.That(finishedResult, Is.EqualTo(CraftResult.Crafted));
            Assert.That(game.Inventory.CountOf(MinimalSpec.DefaultTrophyItemId), Is.EqualTo(1));
            Assert.That(game.Inventory.CountOf(SpringShoesId), Is.EqualTo(1));
            Assert.That(MinimalLog.Craft(recipe.Id, CraftResult.Crafted, game.Inventory), Is.EqualTo(
                "[Craft] minimal.recipe.springShoes: Crafted; carrying " + MinimalSpec.DefaultTrophyItemId + " x1, " + BootsId + " x1, " + SpringShoesId + " x1"));

            Assert.That(game.CycleEquipment(out _), Is.EqualTo(EquipmentResult.Done));
            Assert.That(game.Equipment.ItemIn(FeetId), Is.EqualTo(BootsId), "the items are tried in the order of the equipment data");
            Assert.That(game.CycleEquipment(out _), Is.EqualTo(EquipmentResult.Done));
            Assert.That(game.Equipment.ItemIn(FeetId), Is.EqualTo(SpringShoesId));
            Assert.That(game.Inventory.CountOf(BootsId), Is.EqualTo(1), "the boots come back when the shoes go on");
            Assert.That(game.MoveSpeed, Is.EqualTo(5f));
            Assert.That(game.JumpSpeed, Is.EqualTo(9f), "6 × (1 + 0.5)");
        }

        [Test]
        public void ATimedRecipeFinishesWhileTheRoundRuns()
        {
            var content = new MinimalContent(
                SampleContent().Items,
                SampleContent().Equipment,
                new RecipeSpec(new[]
                {
                    new Recipe(RecipeId, new[] { new ItemCount(MinimalSpec.DefaultTrophyItemId, 1) }, SpringShoesId, seconds: 0.5f),
                }));
            var game = new MinimalGame(MinimalSpec.Default, null, content);
            game.Start();
            game.Inventory.Add(MinimalSpec.DefaultTrophyItemId, 1);
            Recipe finished = null;
            var result = CraftResult.Idle;
            game.CraftFinished += (r, c) =>
            {
                finished = r;
                result = c;
            };

            Assert.That(game.CraftFirstReady(out _), Is.EqualTo(CraftResult.Started));
            Assert.That(game.CraftFirstReady(out _), Is.EqualTo(CraftResult.Busy));
            Run(game, MinimalInput.None, 0.25f);
            Assert.That(finished, Is.Null);

            Run(game, MinimalInput.None, 0.3f);

            Assert.That(finished.Id, Is.EqualTo(RecipeId));
            Assert.That(result, Is.EqualTo(CraftResult.Crafted));
            Assert.That(game.Inventory.CountOf(SpringShoesId), Is.EqualTo(1));
        }

        [Test]
        public void BrokenTargetsAreCountedEvenAfterTheirShardsAreUsed()
        {
            var spec = new MinimalSpec(
                targetPositions: new[] { new Vector3(0f, 0f, 0f), new Vector3(8f, 0f, 8f) },
                targetsToWin: 2,
                playerSpawn: new Vector3(0f, 0.05f, -2f),
                attackCooldownSeconds: 0f);
            var game = new MinimalGame(spec, null, SampleContent());
            game.Start();
            Run(game, MinimalInput.None, 0.5f);

            game.Step(_attack, _dt);
            game.Step(_attack, _dt);
            game.Inventory.Remove(spec.TrophyItemId, 1);

            Assert.That(game.BrokenCount, Is.EqualTo(1));
            Assert.That(game.TrophyCount, Is.Zero);
            Assert.That(game.CollectedTrophies, Is.EqualTo(1));
        }

        [Test]
        public void TeleportMovesThePlayerOnlyDuringTheRound()
        {
            var game = new MinimalGame(MinimalSpec.Default);
            var west = new Vector3(-8f, 0.05f, 7f);

            Assert.That(game.Teleport(west, 90f), Is.False, "not before the round starts");
            Assert.That(game.PlayerPosition, Is.EqualTo(MinimalSpec.Default.PlayerSpawn));

            game.Start();
            Assert.That(game.Teleport(west, 90f), Is.True);

            Assert.That(game.PlayerPosition, Is.EqualTo(west));
            Assert.That(game.Facing.X, Is.EqualTo(1f).Within(1e-5f), "90 degrees faces +X");
            Assert.That(game.Facing.Z, Is.EqualTo(0f).Within(1e-5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => game.Teleport(new Vector3(float.NaN, 0f, 0f), 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => game.Teleport(west, float.PositiveInfinity));
        }

        [Test]
        public void TheHudShowsTheStatsTheGearAndTheRecipe()
        {
            var game = Started();

            Assert.That(MinimalHud.StatsLine(_en, game), Is.EqualTo("Speed 5.0 · Jump 6.0"));
            Assert.That(MinimalHud.EquipmentLine(_en, game, "E"), Is.EqualTo("Feet: nothing (E to change)"));
            Assert.That(MinimalHud.CarryingLine(_en, game), Is.EqualTo("Carrying Running boots × 1"));
            Assert.That(MinimalHud.RecipeLines(_en, game, "F"), Is.EqualTo("Craft Spring shoes from Target shard 0/2 (F)"));
            Assert.That(MinimalHud.RecipeLines(_ja, game, "F"), Is.EqualTo("ばねの靴 を作る: 的のかけら 0/2 (F)"));

            game.CycleEquipment(out _);

            Assert.That(MinimalHud.StatsLine(_en, game), Is.EqualTo("Speed 7.0 · Jump 6.0"));
            Assert.That(MinimalHud.StatsLine(_ja, game), Is.EqualTo("速さ 7.0 ・ ジャンプ 6.0"));
            Assert.That(MinimalHud.EquipmentLine(_en, game, "E"), Is.EqualTo("Feet: Running boots (E to change)"));
            Assert.That(MinimalHud.EquipmentLine(_ja, game, "E"), Is.EqualTo("足: 走りの靴 (E で替える)"));
            Assert.That(MinimalHud.CarryingLine(_en, game), Is.EqualTo("Carrying nothing"));
        }

        [Test]
        public void WithoutContentTheHudLeavesTheGearLinesOut()
        {
            var game = new MinimalGame(MinimalSpec.Default);

            Assert.That(MinimalHud.EquipmentLine(_en, game, "E"), Is.Empty);
            Assert.That(MinimalHud.CarryingLine(_en, game), Is.Empty);
            Assert.That(MinimalHud.RecipeLines(_en, game, "F"), Is.Empty);
        }

        [Test]
        public void EachResultHasANoticeInEveryLanguage()
        {
            Assert.That(MinimalTextKeys.EquipNoticeKey(EquipmentResult.Done, true), Is.EqualTo(MinimalTextKeys.NoticeEquipped));
            Assert.That(MinimalTextKeys.EquipNoticeKey(EquipmentResult.Done, false), Is.EqualTo(MinimalTextKeys.NoticeUnequipped));
            Assert.That(MinimalTextKeys.EquipNoticeKey(EquipmentResult.InventoryFull, false), Is.EqualTo(MinimalTextKeys.NoticeEquipFull));
            Assert.That(MinimalTextKeys.EquipNoticeKey(EquipmentResult.NotCarried, false), Is.EqualTo(MinimalTextKeys.NoticeEquipNone));
            Assert.That(MinimalTextKeys.CraftNoticeKey(CraftResult.Crafted), Is.EqualTo(MinimalTextKeys.NoticeCrafted));
            Assert.That(MinimalTextKeys.CraftNoticeKey(CraftResult.MissingMaterials), Is.EqualTo(MinimalTextKeys.NoticeCraftMissing));
            Assert.That(MinimalTextKeys.CraftNoticeKey(CraftResult.UnknownRecipe), Is.EqualTo(MinimalTextKeys.NoticeCraftNone));

            Assert.That(MinimalHud.NoticeLine(_en, MinimalTextKeys.NoticeEquipped, "minimal.item.boots"), Is.EqualTo("Wearing Running boots"));
            Assert.That(MinimalHud.NoticeLine(_ja, MinimalTextKeys.NoticeCrafted, "minimal.item.springShoes"), Is.EqualTo("ばねの靴 を作った"));
            Assert.That(MinimalHud.NoticeLine(_en, MinimalTextKeys.NoticeCraftNone, null), Is.EqualTo("Nothing to craft"));
            Assert.That(MinimalHud.NoticeLine(_en, MinimalTextKeys.NoticeCrafted, string.Empty), Is.EqualTo("Crafted "), "an item without a name key leaves the name out");
        }

        private static MinimalGame Started()
        {
            var game = new MinimalGame(SampleSpec(), SampleFactions(), SampleContent());
            game.Start();
            return game;
        }

        private static void Run(MinimalGame game, MinimalInput input, float seconds)
        {
            var steps = (int)Math.Round(seconds / _dt);
            for (var i = 0; i < steps; i++)
            {
                game.Step(input, _dt);
            }
        }
    }
}
