using System.Collections.Generic;
using NUnit.Framework;
using static Tactics.Core.Tests.TacticsTestContent;

namespace Tactics.Core.Tests
{
    public sealed class TacticsPathingTests
    {
        // 真ん中のマスを森 (コスト 2) が 4 方から囲む。
        private static readonly string[] _forestRing =
        {
            ".....",
            "..f..",
            ".f.f.",
            "..f..",
            ".....",
        };

        private static readonly string[] _open =
        {
            ".....",
            ".....",
            ".....",
            ".....",
            ".....",
        };

        // 壁に挟まれた 1 本道。
        private static readonly string[] _corridor =
        {
            "#####",
            ".....",
            "#####",
        };

        private static readonly string[] _small =
        {
            "...",
            "...",
            "...",
        };

        [Test]
        public void AForestRingCutsTheRangeOfAMoveThreeUnit()
        {
            var game = Start(Build(_forestRing, null, Player(FighterId, 2, 2), Enemy(FighterId, 4, 4)));

            var range = game.Reachable(game.Units[0]);

            // 出発の 1 マス + 森の 4 マス (コスト 2) + 森の先の平地 8 マス (コスト 3)。
            Assert.That(range.Count, Is.EqualTo(13));
            Assert.That(range.Steps[new TacticsCell(2, 2)].Cost, Is.EqualTo(0));
            Assert.That(range.Steps[new TacticsCell(2, 1)].Cost, Is.EqualTo(2));
            Assert.That(range.Steps[new TacticsCell(1, 1)].Cost, Is.EqualTo(3));
            Assert.That(range.Steps[new TacticsCell(2, 0)].Cost, Is.EqualTo(3));
            Assert.That(range.CanStop(new TacticsCell(0, 1)), Is.False, "4 to reach: 2 for the forest and 1 for each plain");
            Assert.That(range.CanStop(new TacticsCell(2, 4)), Is.True);
        }

        [Test]
        public void WithoutTheForestTheSameUnitReachesEveryCellWithinThreeSteps()
        {
            var game = Start(Build(_open, null, Player(FighterId, 2, 2), Enemy(FighterId, 4, 4)));

            // 5x5 の 25 マスから、4 歩かかる 4 隅を除く。
            Assert.That(game.Reachable(game.Units[0]).Count, Is.EqualTo(21));
        }

        [Test]
        public void AnEnemyBlocksTheWayBehindIt()
        {
            var game = Start(Build(_corridor, null, Player(FighterId, 0, 1), Enemy(FighterId, 2, 1)));

            var range = game.Reachable(game.Units[0]);

            Assert.That(range.Stops, Is.EqualTo(new[] { new TacticsCell(0, 1), new TacticsCell(1, 1) }));
            Assert.That(range.Steps.ContainsKey(new TacticsCell(2, 1)), Is.False, "the enemy's cell cannot be entered");
            Assert.That(range.Steps.ContainsKey(new TacticsCell(3, 1)), Is.False, "the cell behind the enemy cannot be reached");
            Assert.That(range.PathTo(new TacticsCell(3, 1)), Is.Null);
        }

        [Test]
        public void AFriendCanBePassedButNotStoppedOn()
        {
            var game = Start(Build(_corridor, null, Player(FighterId, 0, 1), Player(FighterId, 2, 1), Enemy(FighterId, 4, 1)));

            var range = game.Reachable(game.Units[0]);

            Assert.That(range.Stops, Is.EqualTo(new[] { new TacticsCell(0, 1), new TacticsCell(1, 1), new TacticsCell(3, 1) }));
            Assert.That(range.Steps[new TacticsCell(2, 1)].Cost, Is.EqualTo(2), "the friend's cell is passed through");
            Assert.That(range.CanStop(new TacticsCell(2, 1)), Is.False);
            Assert.That(
                range.PathTo(new TacticsCell(3, 1)),
                Is.EqualTo(new[] { new TacticsCell(0, 1), new TacticsCell(1, 1), new TacticsCell(2, 1), new TacticsCell(3, 1) }));
        }

        [Test]
        public void WallsAreNotEntered()
        {
            var game = Start(Build(_corridor, null, Player(FighterId, 0, 1), Enemy(FighterId, 4, 1)));

            var range = game.Reachable(game.Units[0]);

            Assert.That(range.Steps.ContainsKey(new TacticsCell(0, 0)), Is.False);
            Assert.That(range.Steps.ContainsKey(new TacticsCell(0, 2)), Is.False);
            Assert.That(range.Count, Is.EqualTo(4), "(0,1) to (3,1) along the corridor");
        }

        [Test]
        public void TheCheapestPathCrossesTheForestWhenGoingAroundCostsMore()
        {
            var rows = new[]
            {
                "...",
                ".f.",
                "...",
            };
            var game = Start(Build(rows, null, Player(FighterId, 1, 0), Enemy(FighterId, 0, 2)));

            var range = game.Reachable(game.Units[0]);

            // 森を抜けると 2 + 1 = 3、脇を回ると 1 + 1 + 1 + 1 = 4。
            Assert.That(range.Steps[new TacticsCell(1, 1)].Cost, Is.EqualTo(2));
            Assert.That(range.Steps[new TacticsCell(1, 2)].Cost, Is.EqualTo(3));
            Assert.That(
                range.PathTo(new TacticsCell(1, 2)),
                Is.EqualTo(new[] { new TacticsCell(1, 0), new TacticsCell(1, 1), new TacticsCell(1, 2) }));
        }

        [Test]
        public void TiesArePickedInTheSameOrderEveryTime()
        {
            var game = Start(Build(_small, null, Player(FighterId, 0, 0), Enemy(FighterId, 2, 2)));

            var range = game.Reachable(game.Units[0]);

            // (1,0) と (0,1) のどちらを通っても 2。行の上のマスを先に取り出すので (1,0) を通る。
            Assert.That(
                range.PathTo(new TacticsCell(1, 1)),
                Is.EqualTo(new[] { new TacticsCell(0, 0), new TacticsCell(1, 0), new TacticsCell(1, 1) }));
            Assert.That(range.PathTo(new TacticsCell(0, 0)), Is.EqualTo(new[] { new TacticsCell(0, 0) }));
        }

        [Test]
        public void TheRangeCanBeSearchedWithoutAGame()
        {
            var content = Build(_corridor, null, Player(FighterId, 0, 1), Enemy(FighterId, 4, 1));
            var board = new TacticsBoard(content.Map, content.Terrain);
            var occupied = new Dictionary<TacticsCell, TacticsTeam> { { new TacticsCell(1, 1), TacticsTeam.Enemy } };

            var range = TacticsPathing.Reachable(board, new TacticsCell(0, 1), 3, TacticsTeam.Player, occupied);

            Assert.That(range.Stops, Is.EqualTo(new[] { new TacticsCell(0, 1) }));
        }
    }
}
