using NUnit.Framework;

namespace Rpg.Core.Tests
{
    public sealed class LogTests
    {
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
