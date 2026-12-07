using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Rpg.Core.Tests
{
    public sealed class FieldTests
    {
        private static readonly string[] _theChest = { "chest" };
        private static readonly string[] _theElderTalk = { "elder-talk" };

        [Test]
        public void AFieldStartsWhereTheGameStarts()
        {
            var field = FieldTestContent.NewField(out var game);

            Assert.That(field.Map.Id, Is.EqualTo("village"));
            Assert.That(field.X, Is.EqualTo(2));
            Assert.That(field.Y, Is.EqualTo(3));
            Assert.That(field.Facing, Is.EqualTo(FieldDirection.Down));
            Assert.That(game.Modes.Find(ModeKind.Field), Is.SameAs(field));
            Assert.That(field.Npcs, Has.Count.EqualTo(2));
        }

        [Test]
        public void AWallStopsTheStepButTurnsTheFacing()
        {
            var field = FieldTestContent.NewField(out var game);

            Assert.That(field.Move(FieldDirection.Left), Is.EqualTo(FieldActionResult.Moved));
            Assert.That(field.X, Is.EqualTo(1));

            Assert.That(field.Move(FieldDirection.Up), Is.EqualTo(FieldActionResult.Moved));
            Assert.That(field.Move(FieldDirection.Left), Is.EqualTo(FieldActionResult.Blocked));

            Assert.That(game.X, Is.EqualTo(1));
            Assert.That(game.Y, Is.EqualTo(2));
            Assert.That(field.Facing, Is.EqualTo(FieldDirection.Left));
        }

        [Test]
        public void NpcsChestsAndSolidThingsBlockTheWay()
        {
            var field = FieldTestContent.NewField(out var game);

            field.Move(FieldDirection.Left);
            field.Move(FieldDirection.Up);
            Assert.That(field.Move(FieldDirection.Up), Is.EqualTo(FieldActionResult.Blocked), "the chest at (1, 1)");
            Assert.That(game.Y, Is.EqualTo(2));

            field.Move(FieldDirection.Right);
            field.Move(FieldDirection.Right);
            Assert.That(field.Move(FieldDirection.Up), Is.EqualTo(FieldActionResult.Blocked), "the sign at (3, 1)");

            field.Move(FieldDirection.Right);
            Assert.That(field.Move(FieldDirection.Up), Is.EqualTo(FieldActionResult.Blocked), "the elder at (4, 1)");
            Assert.That(game.X, Is.EqualTo(4));
            Assert.That(game.Y, Is.EqualTo(2));
        }

        [Test]
        public void SteppingOnAnExitMovesToTheEntranceOfAnotherMap()
        {
            var field = FieldTestContent.NewField(out var game);
            for (var i = 0; i < 4; i++)
            {
                Assert.That(field.Move(FieldDirection.Right), Is.EqualTo(FieldActionResult.Moved));
            }

            Assert.That(field.Move(FieldDirection.Right), Is.EqualTo(FieldActionResult.Transferred));

            Assert.That(game.MapId, Is.EqualTo("meadow"));
            Assert.That(field.Map.Id, Is.EqualTo("meadow"));
            Assert.That(game.X, Is.EqualTo(1));
            Assert.That(game.Y, Is.EqualTo(1));
            Assert.That(field.Facing, Is.EqualTo(FieldDirection.Right));
            Assert.That(field.Npcs, Is.Empty);

            Assert.That(field.Move(FieldDirection.Left), Is.EqualTo(FieldActionResult.Transferred));

            Assert.That(game.MapId, Is.EqualTo("village"));
            Assert.That(game.X, Is.EqualTo(6));
            Assert.That(game.Y, Is.EqualTo(3));
            Assert.That(field.Facing, Is.EqualTo(FieldDirection.Left));
            Assert.That(field.Npcs, Has.Count.EqualTo(2));
        }

        [Test]
        public void WarpingNeedsAKnownMapAndEntrance()
        {
            var field = FieldTestContent.NewField(out var game);

            Assert.That(field.Warp("castle", "west"), Is.False);
            Assert.That(field.Warp("meadow", "north"), Is.False);
            Assert.That(game.MapId, Is.EqualTo("village"));

            Assert.That(field.Warp("meadow", "west"), Is.True);
            Assert.That(game.MapId, Is.EqualTo("meadow"));
        }

        [Test]
        public void AChestOpensOnlyOnce()
        {
            var field = FieldTestContent.NewField(out var game);
            var opened = new List<string>();
            field.ChestOpened += chest => opened.Add(chest.Id);
            field.Move(FieldDirection.Left);
            field.Move(FieldDirection.Up);
            field.Move(FieldDirection.Up);

            Assert.That(field.Check(), Is.EqualTo(FieldActionResult.ChestOpened));
            Assert.That(game.Inventory.CountOf(TestContent.Potion), Is.EqualTo(3));
            Assert.That(game.Money, Is.EqualTo(55));
            Assert.That(field.IsOpened(field.Map.FindChest("chest")), Is.True);

            Assert.That(field.Check(), Is.EqualTo(FieldActionResult.ChestAlreadyOpened));
            Assert.That(game.Inventory.CountOf(TestContent.Potion), Is.EqualTo(3));
            Assert.That(game.Money, Is.EqualTo(55));
            Assert.That(opened, Is.EqualTo(_theChest));
        }

        [Test]
        public void AChestWhoseMoneyWouldGoAboveTheMaxStaysClosed()
        {
            var field = FieldTestContent.NewField(out var game);
            var opened = new List<string>();
            field.ChestOpened += chest => opened.Add(chest.Id);
            game.AddMoney(948);
            field.Move(FieldDirection.Left);
            field.Move(FieldDirection.Up);
            field.Move(FieldDirection.Up);

            Assert.That(field.Check(), Is.EqualTo(FieldActionResult.WalletFull));
            Assert.That(game.Money, Is.EqualTo(998));
            Assert.That(game.Inventory.CountOf(TestContent.Potion), Is.EqualTo(2), "the items stay in the chest too");
            Assert.That(field.IsOpened(field.Map.FindChest("chest")), Is.False);
            Assert.That(opened, Is.Empty);

            game.TrySpendMoney(3);

            Assert.That(field.Check(), Is.EqualTo(FieldActionResult.ChestOpened));
            Assert.That(game.Money, Is.EqualTo(1000));
        }

        [Test]
        public void AnOpenedChestStaysOpenAfterSavingAndLoading()
        {
            var field = FieldTestContent.NewField(out var game);
            field.Move(FieldDirection.Left);
            field.Move(FieldDirection.Up);
            field.Move(FieldDirection.Up);
            field.Check();
            var saved = GameSaveJson.Write(game);

            var loaded = new Game(game.Content);
            GameSaveJson.Read(loaded, saved, "slot.json");
            var loadedField = new Field(loaded, field.Content, 0);
            loaded.Modes.Register(loadedField);

            Assert.That(loaded.Flags.IsSet(FieldChestSpec.DefaultFlag("village", "chest")), Is.True);
            Assert.That(loadedField.Check(), Is.EqualTo(FieldActionResult.ChestAlreadyOpened));
            Assert.That(loaded.Inventory.CountOf(TestContent.Potion), Is.EqualTo(3));
        }

        [Test]
        public void TheMapPositionAndFacingRideOnTheGameSave()
        {
            var field = FieldTestContent.NewField(out var game);
            field.Warp("meadow", "west");
            field.Move(FieldDirection.Up);
            var saved = GameSaveJson.Write(game);

            var loaded = new Game(game.Content);
            GameSaveJson.Read(loaded, saved, "slot.json");
            var loadedField = new Field(loaded, field.Content, 0);

            Assert.That(loadedField.Map.Id, Is.EqualTo("meadow"));
            Assert.That(loadedField.X, Is.EqualTo(1));
            Assert.That(loadedField.Y, Is.EqualTo(1));
            Assert.That(loadedField.Facing, Is.EqualTo(FieldDirection.Up));
        }

        [Test]
        public void LoadingAnotherMapResetsTheNpcs()
        {
            var field = FieldTestContent.NewField(out var game);
            var saved = GameSaveJson.Write(game);
            field.Warp("meadow", "west");
            Assert.That(field.Npcs, Is.Empty);

            GameSaveJson.Read(game, saved, "slot.json");

            Assert.That(field.Map.Id, Is.EqualTo("village"));
            Assert.That(field.FindNpc("guard").X, Is.EqualTo(5));
        }

        [Test]
        public void TalkingToAnNpcTurnsItAndRunsItsScript()
        {
            var field = FieldTestContent.NewField(out var game);
            var started = new List<string>();
            var ended = 0;
            field.EventStarted += runner => started.Add(runner.Script.Id);
            field.EventEnded += () => ended++;
            field.Move(FieldDirection.Right);
            field.Move(FieldDirection.Right);
            field.Move(FieldDirection.Right);
            field.Move(FieldDirection.Up);
            field.Move(FieldDirection.Up);
            Assert.That(field.Move(FieldDirection.Left), Is.EqualTo(FieldActionResult.Blocked));

            Assert.That(field.Check(), Is.EqualTo(FieldActionResult.EventStarted));

            Assert.That(started, Is.EqualTo(_theElderTalk));
            Assert.That(field.FindNpc("elder").Facing, Is.EqualTo(FieldDirection.Right));
            Assert.That(field.RunningEvent.Line.LineKey, Is.EqualTo("elder.hello"));
            Assert.That(field.Move(FieldDirection.Down), Is.EqualTo(FieldActionResult.Busy));
            Assert.That(field.Check(), Is.EqualTo(FieldActionResult.Busy));

            field.RunningEvent.Advance();
            Assert.That(field.RunningEvent.Line.LineKey, Is.EqualTo("elder.bye"));
            field.RunningEvent.Advance();

            Assert.That(field.RunningEvent, Is.Null);
            Assert.That(ended, Is.EqualTo(1));
            Assert.That(field.Move(FieldDirection.Down), Is.EqualTo(FieldActionResult.Moved));
            Assert.That(game.Y, Is.EqualTo(2));
        }

        [Test]
        public void CheckingAThingRunsItsScript()
        {
            var field = FieldTestContent.NewField(out _);
            field.Move(FieldDirection.Up);
            field.Move(FieldDirection.Right);
            field.Move(FieldDirection.Up);

            Assert.That(field.Check(), Is.EqualTo(FieldActionResult.EventStarted));
            Assert.That(field.RunningEvent.Script.Id, Is.EqualTo("sign"));
        }

        [Test]
        public void CheckingAnEmptyCellFindsNothing()
        {
            var field = FieldTestContent.NewField(out _);

            Assert.That(field.Check(), Is.EqualTo(FieldActionResult.NothingFound));
            Assert.That(field.RunningEvent, Is.Null);
        }

        [Test]
        public void SteppingOnAStepThingRunsItsScript()
        {
            var field = FieldTestContent.NewField(out var game);

            Assert.That(field.Move(FieldDirection.Down), Is.EqualTo(FieldActionResult.EventStarted));

            Assert.That(game.Y, Is.EqualTo(4), "the trap does not block");
            Assert.That(field.RunningEvent.Script.Id, Is.EqualTo("trap"));
        }

        [Test]
        public void AnNpcWithARouteWalksItAndAStandingNpcStays()
        {
            var field = FieldTestContent.NewField(out var game);
            var guard = field.FindNpc("guard");
            var elder = field.FindNpc("elder");

            game.Tick(0.5f);
            Assert.That(guard.X, Is.EqualTo(5));

            game.Tick(0.5f);
            Assert.That(guard.X, Is.EqualTo(6));
            Assert.That(guard.Facing, Is.EqualTo(FieldDirection.Right));

            game.Tick(1f);
            Assert.That(guard.X, Is.EqualTo(5));
            Assert.That(guard.Facing, Is.EqualTo(FieldDirection.Left));

            Assert.That(elder.X, Is.EqualTo(4));
            Assert.That(elder.Y, Is.EqualTo(1));
        }

        [Test]
        public void ABlockedNpcWaitsAndTriesTheSameStepAgain()
        {
            var field = FieldTestContent.NewField(out var game);
            var guard = field.FindNpc("guard");
            for (var i = 0; i < 4; i++)
            {
                field.Move(FieldDirection.Right);
            }

            Assert.That(field.Move(FieldDirection.Down), Is.EqualTo(FieldActionResult.Moved));
            Assert.That(game.X, Is.EqualTo(6));
            Assert.That(game.Y, Is.EqualTo(4));

            game.Tick(1f);
            Assert.That(guard.X, Is.EqualTo(5), "the player stands at (6, 4)");
            Assert.That(guard.RouteIndex, Is.EqualTo(0));

            field.Move(FieldDirection.Up);
            game.Tick(1f);
            Assert.That(guard.X, Is.EqualTo(6));
            Assert.That(guard.RouteIndex, Is.EqualTo(1));
        }

        [Test]
        public void NpcsStandStillDuringAnEvent()
        {
            var field = FieldTestContent.NewField(out var game);
            field.Move(FieldDirection.Down);
            Assert.That(field.RunningEvent, Is.Not.Null);

            game.Tick(1f);

            Assert.That(field.FindNpc("guard").X, Is.EqualTo(5));
        }

        [Test]
        public void TheGivenSeedEncountersAtTheSameStepsEveryTime()
        {
            var field = FieldTestContent.NewField(out var game, 0);
            field.Warp("meadow", "west");

            // 1 歩目は safeSteps の内なので引かない。2 歩目は 0.3 の確率に 0.0029 を引いて出会う。
            Assert.That(field.Move(FieldDirection.Right), Is.EqualTo(FieldActionResult.Moved));
            Assert.That(field.Move(FieldDirection.Right), Is.EqualTo(FieldActionResult.Encounter));
            Assert.That(game.Modes.Current, Is.EqualTo(ModeKind.Battle));
            Assert.That(game.Encounter.Id, Is.EqualTo("slimes"));
            Assert.That(field.StepsSinceEncounter, Is.EqualTo(0));
            Assert.That(field.Move(FieldDirection.Right), Is.EqualTo(FieldActionResult.NotInField));

            game.EndBattle();

            // 0.3 に 0.8842、0.6 に 0.9731 で外れ、0.9 に 0.1262 を引いて 4 歩目で出会う。
            Assert.That(field.Move(FieldDirection.Right), Is.EqualTo(FieldActionResult.Moved));
            Assert.That(field.Move(FieldDirection.Right), Is.EqualTo(FieldActionResult.Moved));
            Assert.That(field.Move(FieldDirection.Right), Is.EqualTo(FieldActionResult.Moved));
            Assert.That(field.Move(FieldDirection.Right), Is.EqualTo(FieldActionResult.Encounter));
            Assert.That(game.X, Is.EqualTo(7));
        }

        [Test]
        public void TheSameSeedAndWalkGiveTheSameEncounters()
        {
            var first = WalkInTheMeadow(12345);
            var second = WalkInTheMeadow(12345);

            Assert.That(first, Is.Not.Empty);
            Assert.That(second, Is.EqualTo(first));
        }

        [Test]
        public void TilesWithoutARegionNeverEncounter()
        {
            var field = FieldTestContent.NewField(out var game);
            for (var i = 0; i < 20; i++)
            {
                field.Move(i % 2 == 0 ? FieldDirection.Up : FieldDirection.Down);
            }

            Assert.That(game.Modes.Current, Is.EqualTo(ModeKind.Field));
            Assert.That(field.StepsSinceEncounter, Is.EqualTo(0));
        }

        [Test]
        public void TheChanceRisesWithTheStepsUpToTheMax()
        {
            var region = new FieldRegionSpec("plains", new[] { new FieldTroopWeight("slimes") }, 2, 0.1f, 0.25f);

            Assert.That(region.ChanceAt(1), Is.EqualTo(0f));
            Assert.That(region.ChanceAt(2), Is.EqualTo(0f));
            Assert.That(region.ChanceAt(3), Is.EqualTo(0.1f).Within(1e-6f));
            Assert.That(region.ChanceAt(4), Is.EqualTo(0.2f).Within(1e-6f));
            Assert.That(region.ChanceAt(5), Is.EqualTo(0.25f));
            Assert.That(region.ChanceAt(int.MaxValue), Is.EqualTo(0.25f));
            Assert.That(new FieldRegionSpec("town").ChanceAt(100), Is.EqualTo(0f));
        }

        [Test]
        public void TheFieldRefusesAnotherGamesContent()
        {
            var game = new Game(TestContent.Read());
            var other = FieldTestContent.Read(TestContent.Read());

            Assert.Throws<ArgumentException>(() => _ = new Field(game, other, 0));
        }

        [Test]
        public void AGameWithoutAFieldMapCannotWalk()
        {
            var content = TestContent.Read();
            var game = new Game(content);
            var field = new Field(game, FieldContent.Empty(content), 0);

            Assert.That(field.Map, Is.Null);
            Assert.That(field.Move(FieldDirection.Up), Is.EqualTo(FieldActionResult.NoMap));
            Assert.That(field.Check(), Is.EqualTo(FieldActionResult.NoMap));
        }

        private static List<int> WalkInTheMeadow(int seed)
        {
            var field = FieldTestContent.NewField(out var game, seed);
            field.Warp("meadow", "west");
            var encounters = new List<int>();
            var direction = FieldDirection.Right;
            for (var step = 0; step < 60; step++)
            {
                if (game.X == 8)
                {
                    direction = FieldDirection.Left;
                }
                else if (game.X == 2)
                {
                    direction = FieldDirection.Right;
                }

                if (field.Move(direction) == FieldActionResult.Encounter)
                {
                    encounters.Add(step);
                    game.EndBattle();
                }
            }

            return encounters;
        }
    }
}
