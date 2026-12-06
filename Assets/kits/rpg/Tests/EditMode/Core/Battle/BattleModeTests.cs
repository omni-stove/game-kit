using NUnit.Framework;

namespace Rpg.Core.Tests
{
    public sealed class BattleModeTests
    {
        [Test]
        public void StartingABattleBuildsOneForTheEncounterAndEndingItDropsIt()
        {
            var game = BattleTestContent.NewGame();
            var mode = new BattleMode(BattleTestContent.Spec(), 7);
            Battle started = null;
            Battle finished = null;
            mode.Started += b => started = b;
            mode.Finished += b => finished = b;
            game.Modes.Register(mode);

            Assert.That(game.StartBattle("slimes"), Is.EqualTo(ModeSwitchResult.Switched));
            Assert.That(mode.Current, Is.Not.Null);
            Assert.That(mode.Current.Troop.Id, Is.EqualTo("slimes"));
            Assert.That(started, Is.SameAs(mode.Current));
            var battle = mode.Current;

            Assert.That(game.EndBattle(), Is.EqualTo(ModeSwitchResult.Switched));
            Assert.That(mode.Current, Is.Null);
            Assert.That(finished, Is.SameAs(battle));
        }

        [Test]
        public void TheSameSeedGivesEveryBattleTheSameSeedsInTurn()
        {
            int[] Seeds()
            {
                var game = BattleTestContent.NewGame();
                var mode = new BattleMode(BattleTestContent.Spec(), 7);
                game.Modes.Register(mode);
                var seeds = new int[3];
                for (var i = 0; i < seeds.Length; i++)
                {
                    game.StartBattle("slimes");
                    seeds[i] = mode.Current.Seed;
                    game.EndBattle();
                }

                return seeds;
            }

            Assert.That(Seeds(), Is.EqualTo(Seeds()));
        }
    }
}
