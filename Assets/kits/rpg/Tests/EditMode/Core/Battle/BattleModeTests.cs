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
        public void StartingABattleWithEveryMemberDownIsRefusedAndStaysInTheField()
        {
            var game = BattleTestContent.NewGame();
            var mode = new BattleMode(BattleTestContent.Spec(), 7);
            game.Modes.Register(mode);
            foreach (var member in game.Party.Members)
            {
                member.SetHp(0);
            }

            Assert.That(game.StartBattle("slimes"), Is.EqualTo(ModeSwitchResult.NotAllowed));
            Assert.That(game.Modes.Current, Is.EqualTo(ModeKind.Field));
            Assert.That(mode.Current, Is.Null);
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

            var first = Seeds();
            var second = Seeds();

            Assert.That(first, Is.EqualTo(second));
        }
    }
}
