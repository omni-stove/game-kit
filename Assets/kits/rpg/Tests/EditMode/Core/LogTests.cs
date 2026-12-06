using NUnit.Framework;

namespace Rpg.Core.Tests
{
    public sealed class LogTests
    {
        [Test]
        public void TheBattleLinesNameTheTroopTheOutcomeAndTheLevel()
        {
            Assert.That(Log.BattleStarted("slimes", 2, 7), Is.EqualTo("[Rpg] battle with 'slimes' started (2 enemies, seed 7)"));
            Assert.That(Log.BattleEnded("slimes", BattleOutcome.Won, 3), Is.EqualTo("[Rpg] battle with 'slimes' ended: Won after 3 rounds"));
            Assert.That(Log.LeveledUp("hero", 2), Is.EqualTo("[Rpg] 'hero' reached level 2"));
            Assert.That(Log.BattleRefused("slimes", ModeSwitchResult.NotAllowed), Is.EqualTo("[Rpg] the battle with 'slimes' could not start (NotAllowed)"));
            Assert.That(Log.ChoiceRefused("hero", BattleCommand.Skill, BattleChoiceResult.NotEnoughMp), Is.EqualTo("[Rpg] 'hero' could not choose Skill (NotEnoughMp)"));
        }

        [Test]
        public void TheMenuLinesNameWhereAndWhat()
        {
            Assert.That(Log.MenuOpened(string.Empty, string.Empty), Is.EqualTo("[Rpg] menu opened"));
            Assert.That(Log.MenuOpened("village-shop", string.Empty), Is.EqualTo("[Rpg] menu opened at the shop 'village-shop'"));
            Assert.That(Log.MenuOpened(string.Empty, "village-inn"), Is.EqualTo("[Rpg] menu opened at the inn 'village-inn'"));
            Assert.That(Log.MenuClosed(), Is.EqualTo("[Rpg] menu closed"));
            Assert.That(Log.Equipped("hero", "body", null, EquipResult.Done), Is.EqualTo("[Rpg] 'hero' slot 'body' <- '(none)': Done"));
            Assert.That(Log.ItemUsed("potion", null, ItemUseResult.NoEffect), Is.EqualTo("[Rpg] used 'potion' on '(all)': NoEffect"));
            Assert.That(Log.Bought("potion", TradeResult.Done, 40), Is.EqualTo("[Rpg] bought 'potion': Done (money 40)"));
            Assert.That(Log.Sold("potion", TradeResult.NotOwned, 40), Is.EqualTo("[Rpg] sold 'potion': NotOwned (money 40)"));
            Assert.That(Log.Stayed("village-inn", InnResult.NotEnoughMoney, 5), Is.EqualTo("[Rpg] stayed at 'village-inn': NotEnoughMoney (money 5)"));
        }

        [Test]
        public void TheLoadingLinesNameWhatCouldNotBeRead()
        {
            Assert.That(Log.ContentRejected("bad"), Does.StartWith(Log.Tag).And.Contain("bad"));
            Assert.That(Log.InputMissing("Rpg/screen-input"), Does.Contain("Resources/Rpg/screen-input.json"));
            Assert.That(Log.InputRejected("input", "no map"), Does.Contain("'input'").And.Contain("no map"));
            Assert.That(Log.TroopMissing("ghosts"), Does.Contain("'ghosts'"));
        }

        [Test]
        public void EveryLineStartsWithTheRpgTag()
        {
            var lines = new[]
            {
                Log.ContentRejected("broken"),
                Log.InputMissing("Rpg/input"),
                Log.InputRejected("input", "broken"),
                Log.NoFieldMap(string.Empty),
                Log.NoFieldMap("cave"),
                Log.MapEntered("village", 3, 4),
                Log.Encounter("meadow", 2, 1, "slimes", 5),
                Log.NoBattleMode("slimes"),
                Log.ModeChanged(ModeKind.Field, ModeKind.Battle),
                Log.EventStarted("village", "elder-talk"),
                Log.EventEnded("elder-talk"),
                Log.ChoiceNotShown("elder-talk", 2),
                Log.ChestOpened("village", "chest", 5),
                Log.ChestNoRoom("village", "chest"),
            };

            foreach (var line in lines)
            {
                Assert.That(line, Does.StartWith("[Rpg] "));
            }
        }

        [Test]
        public void MapMovesAndEncountersNameTheMapTheCellAndTheTroop()
        {
            Assert.That(Log.MapEntered("village", 3, 4), Is.EqualTo("[Rpg] entered map 'village' at (3, 4)"));
            Assert.That(
                Log.Encounter("meadow", 2, 1, "slimes", 5),
                Is.EqualTo("[Rpg] encounter with troop 'slimes' on map 'meadow' at (2, 1) after 5 steps"));
            Assert.That(Log.ModeChanged(ModeKind.Battle, ModeKind.Field), Is.EqualTo("[Rpg] mode Battle -> Field"));
        }

        [Test]
        public void AMissingMapSaysWhetherTheStartOrTheFieldLacksIt()
        {
            Assert.That(Log.NoFieldMap(string.Empty), Does.Contain("start.mapId"));
            Assert.That(Log.NoFieldMap("cave"), Does.Contain("'cave'"));
        }
    }
}
