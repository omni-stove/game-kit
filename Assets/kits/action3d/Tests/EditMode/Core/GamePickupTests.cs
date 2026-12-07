using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    public sealed class GamePickupTests
    {
        private static readonly PickupSpec _first = TestWorld.Star("a.1", -5f, 5f);
        private static readonly PickupSpec _second = TestWorld.Star("a.2", 5f, 5f);
        private static readonly string[] _takenFirst = { "a/a.1/True" };
        private static readonly bool[] _firstThenNot = { true, false };
        private static readonly string[] _bothCoins = { "a.coin.1", "a.coin.2" };

        private static readonly PickupSpec[] _coins =
        {
            new PickupSpec("a.coin.1", new Vector3(-10f, 1f, -10f)),
            new PickupSpec("a.coin.2", new Vector3(-6f, 1f, -10f)),
            new PickupSpec("a.coin.3", new Vector3(-2f, 1f, -10f)),
        };

        private static Content TwoStars(Spec spec = null)
        {
            return TestWorld.With(
                spec,
                TestWorld.Hub(new DoorSpec("door.a", "a", 0, TestWorld.DoorArea(0))),
                TestWorld.Level("a", new[] { _first, _second }, _coins));
        }

        private static void TakeCoin(Game game, PickupSpec coin)
        {
            TestWorld.PlaceAndStep(game, new Vector3(coin.At.X, 0f, coin.At.Z));
        }

        [Test]
        public void TakingAStarRemembersItsIdAndGoesBackToTheHub()
        {
            var lines = new List<string>();
            var game = new Game(TwoStars(), log: lines.Add);
            var taken = new List<string>();
            game.StarTaken += (stage, star, first) => taken.Add(stage.Id + "/" + star.Id + "/" + first);
            var entered = new List<string>();
            game.StageEntered += (stage, door) => entered.Add(stage.Id);

            TestWorld.FetchStar(game, 0, _first);

            Assert.That(taken, Is.EqualTo(_takenFirst));
            Assert.That(game.IsStarTaken("a.1"), Is.True);
            Assert.That(game.IsStarTaken("a.2"), Is.False);
            Assert.That(game.StarCount, Is.EqualTo(1));
            Assert.That(game.Current.Id, Is.EqualTo(TestWorld.HubId));
            Assert.That(game.Player.Feet, Is.EqualTo(Vector3.Zero));
            Assert.That(entered, Is.EqualTo(new[] { "a", TestWorld.HubId }));
            Assert.That(game.Outcome, Is.EqualTo(Outcome.None));
            Assert.That(lines, Does.Contain("[Action3D] took star 'a.1' in stage 'a' (1 of 2)"));
        }

        [Test]
        public void TakingAStarAgainDoesNotCountItTwice()
        {
            var lines = new List<string>();
            var game = new Game(TwoStars(), log: lines.Add);
            var firsts = new List<bool>();
            game.StarTaken += (stage, star, first) => firsts.Add(first);

            TestWorld.FetchStar(game, 0, _first);
            TestWorld.FetchStar(game, 0, _first);

            Assert.That(firsts, Is.EqualTo(_firstThenNot));
            Assert.That(game.StarCount, Is.EqualTo(1));
            Assert.That(game.Current.Id, Is.EqualTo(TestWorld.HubId));
            Assert.That(lines, Does.Contain("[Action3D] took star 'a.1' again in stage 'a' (1 of 2)"));
        }

        [Test]
        public void TakingEveryStarWins()
        {
            var lines = new List<string>();
            var game = new Game(TwoStars(), log: lines.Add);
            var ended = new List<Outcome>();
            game.Ended += ended.Add;

            TestWorld.FetchStar(game, 0, _first);
            Assert.That(game.Outcome, Is.EqualTo(Outcome.None));
            TestWorld.FetchStar(game, 0, _second);

            Assert.That(game.Outcome, Is.EqualTo(Outcome.Won));
            Assert.That(ended, Is.EqualTo(new[] { Outcome.Won }));
            Assert.That(lines[lines.Count - 1], Does.StartWith("[Action3D] Won in "));

            // 勝った後は進めても何も変わらない。
            var feet = game.Player.Feet;
            TestWorld.Frames(game, PlayerRunTests.Move(1f, 0f), 30);
            Assert.That(game.Player.Feet, Is.EqualTo(feet));
        }

        [Test]
        public void CoinsHealOneAtTheConfiguredCount()
        {
            var game = new Game(TwoStars(new Spec(maxHealth: 3, coinsPerHeal: 2)));
            TestWorld.PlaceAndStep(game, TestWorld.InsideDoor(0));
            game.Health.TakeDamage(2);
            var coins = new List<string>();
            game.CoinTaken += (stage, coin) => coins.Add(coin.Id);

            TakeCoin(game, _coins[0]);
            Assert.That(game.Coins, Is.EqualTo(1));
            Assert.That(game.Health.Current, Is.EqualTo(1));

            TakeCoin(game, _coins[1]);
            Assert.That(game.Coins, Is.EqualTo(2));
            Assert.That(game.Health.Current, Is.EqualTo(2));

            // 取ったコインの上にまた立っても数えない。
            TakeCoin(game, _coins[1]);
            Assert.That(game.Coins, Is.EqualTo(2));
            Assert.That(coins, Is.EqualTo(_bothCoins));
            Assert.That(game.IsCoinTaken("a.coin.2"), Is.True);
            Assert.That(game.IsCoinTaken("a.coin.3"), Is.False);
        }

        [Test]
        public void TheBestCoinsOfAStageAreKeptWhenItsStarIsTaken()
        {
            var game = new Game(TwoStars());

            TestWorld.PlaceAndStep(game, TestWorld.InsideDoor(0));
            TakeCoin(game, _coins[0]);
            TakeCoin(game, _coins[1]);
            TestWorld.PlaceAndStep(game, new Vector3(_first.At.X, 0f, _first.At.Z));
            Assert.That(game.BestCoins("a"), Is.EqualTo(2));

            // 少ないコインで取っても最高数は減らない。ステージに入り直すとコインは数え直す。
            TestWorld.PlaceAndStep(game, TestWorld.InsideDoor(0));
            Assert.That(game.Coins, Is.EqualTo(0));
            Assert.That(game.IsCoinTaken("a.coin.1"), Is.False);
            TakeCoin(game, _coins[2]);
            TestWorld.PlaceAndStep(game, new Vector3(_first.At.X, 0f, _first.At.Z));
            Assert.That(game.BestCoins("a"), Is.EqualTo(2));
            Assert.That(game.BestCoins(TestWorld.HubId), Is.EqualTo(0));
        }

        [Test]
        public void AWorldWithoutStarsIsRefused()
        {
            Assert.That(
                () => new WorldSpec(TestWorld.HubId, new[] { TestWorld.Hub() }),
                Throws.ArgumentException.With.Message.Contains("at least one star"));
        }

        [Test]
        public void AStartOnAStarIsRefused()
        {
            var world = new WorldSpec(TestWorld.HubId, new[]
            {
                TestWorld.Hub(new DoorSpec("door.a", "a", 0, TestWorld.DoorArea(0))),
                TestWorld.Level("a", new[] { _first, TestWorld.Star("a.start", 0f, 0f) }),
            });

            Assert.That(
                () => new Content(Spec.Default, TestWorld.Enemies(), world),
                Throws.ArgumentException.With.Message.Contains("stage 'a' starts the player on star 'a.start'"));
        }

        [Test]
        public void AStarJustOutOfReachOfTheStartIsAllowed()
        {
            // 体の半径 0.4 と取る箱の半径 0.5 を足した 0.9 より遠ければ重ならない。
            var near = TestWorld.Star("a.near", 0f, 1f);
            var world = new WorldSpec(TestWorld.HubId, new[]
            {
                TestWorld.Hub(new DoorSpec("door.a", "a", 0, TestWorld.DoorArea(0))),
                TestWorld.Level("a", new[] { near }),
            });

            var game = new Game(new Content(Spec.Default, TestWorld.Enemies(), world));
            TestWorld.PlaceAndStep(game, TestWorld.InsideDoor(0));

            Assert.That(game.Current.Id, Is.EqualTo("a"));
            Assert.That(game.IsStarTaken("a.near"), Is.False);
        }

        [Test]
        public void TheSameStarIdInTwoStagesIsRefused()
        {
            Assert.That(
                () => new WorldSpec(TestWorld.HubId, new[]
                {
                    TestWorld.Hub(),
                    TestWorld.Level("a", new[] { TestWorld.Star("s", 0f, 5f) }),
                    TestWorld.Level("b", new[] { TestWorld.Star("s", 0f, 5f) }),
                }),
                Throws.ArgumentException.With.Message.Contains("star id 's' is used in stage 'a' and stage 'b'"));
        }
    }
}
