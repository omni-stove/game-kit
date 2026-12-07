using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    public sealed class GameSaveTests
    {
        private static readonly PickupSpec _first = TestWorld.Star("a.1", -5f, 5f);
        private static readonly PickupSpec _second = TestWorld.Star("a.2", 5f, 5f);
        private static readonly PickupSpec _coin = new PickupSpec("a.coin", new Vector3(-10f, 1f, -10f));

        private static readonly string[] _remainingStars = { "a.1" };

        private static Content World()
        {
            return TestWorld.With(
                null,
                TestWorld.Hub(new DoorSpec("door.a", "a", 0, TestWorld.DoorArea(0))),
                TestWorld.Level("a", new[] { _first, _second }, new[] { _coin }));
        }

        private static void TakeCoinThenStar(Game game, PickupSpec star)
        {
            TestWorld.PlaceAndStep(game, TestWorld.InsideDoor(0));
            TestWorld.PlaceAndStep(game, new Vector3(_coin.At.X, 0f, _coin.At.Z));
            TestWorld.PlaceAndStep(game, new Vector3(star.At.X, 0f, star.At.Z));
        }

        [Test]
        public void SavingAndReadingBackKeepsTheTakenStarsAndTheBestCoins()
        {
            var storage = new MemoryStorage();
            var lines = new List<string>();
            var game = new Game(World(), storage, log: lines.Add);
            var saves = new List<Progress>();
            game.Saved += saves.Add;

            TakeCoinThenStar(game, _first);

            Assert.That(saves, Has.Count.EqualTo(1));
            Assert.That(storage.Slots, Does.ContainKey(Game.DefaultSaveSlot));
            Assert.That(lines, Does.Contain("[Action3D] saved with 1 stars"));

            var again = new Game(World(), storage);

            Assert.That(again.IsStarTaken("a.1"), Is.True);
            Assert.That(again.IsStarTaken("a.2"), Is.False);
            Assert.That(again.StarCount, Is.EqualTo(1));
            Assert.That(again.BestCoins("a"), Is.EqualTo(1));
            Assert.That(again.LastSave, Is.Not.Null);
            Assert.That(again.Current.Id, Is.EqualTo(TestWorld.HubId));
        }

        [Test]
        public void TheSaveIsWrittenInAFixedOrder()
        {
            var storage = new MemoryStorage();
            var game = new Game(World(), storage);

            TakeCoinThenStar(game, _second);
            TestWorld.FetchStar(game, 0, _first);

            Assert.That(
                storage.Slots[Game.DefaultSaveSlot],
                Is.EqualTo("{\n  \"version\": 1,\n  \"stars\": [\"a.1\", \"a.2\"],\n  \"bestCoins\": [\n    {\n      \"stage\": \"a\",\n      \"coins\": 1\n    }\n  ]\n}\n"));
        }

        [Test]
        public void WithoutStorageTheSaveIsKeptInTheGame()
        {
            var game = new Game(World());

            TakeCoinThenStar(game, _first);
            game.Restart();

            Assert.That(game.IsStarTaken("a.1"), Is.True);
            Assert.That(game.BestCoins("a"), Is.EqualTo(1));
        }

        [Test]
        public void ASaveNamingStarsThatAreGoneKeepsTheRemainingStarsAndCoins()
        {
            var storage = new MemoryStorage();
            storage.Slots[Game.DefaultSaveSlot] = "{ \"version\": 1, \"stars\": [\"gone.star\", \"a.1\"], "
                + "\"bestCoins\": [{ \"stage\": \"gone\", \"coins\": 5 }, { \"stage\": \"a\", \"coins\": 3 }] }";
            var lines = new List<string>();

            var game = new Game(World(), storage, log: lines.Add);

            Assert.That(game.StarCount, Is.EqualTo(1));
            Assert.That(game.IsStarTaken("a.1"), Is.True);
            Assert.That(game.BestCoins("a"), Is.EqualTo(3));
            Assert.That(game.BestCoins("gone"), Is.EqualTo(0));
            Assert.That(game.LastSave.Stars, Is.EqualTo(_remainingStars));
            Assert.That(lines[0], Is.EqualTo("[Action3D] action3d save JSON 'action3d' item 'stars[0]' names the star 'gone.star', which is not in the stages; reading the rest of the save without it"));
            Assert.That(lines[1], Does.Contain("'bestCoins[0].stage'").And.Contain("'gone'"));

            // 次に取った星で、残った星と新しい星だけのセーブに書き直す。
            TestWorld.FetchStar(game, 0, _second);
            Assert.That(storage.Slots[Game.DefaultSaveSlot], Does.Contain("\"stars\": [\"a.1\", \"a.2\"]").And.Not.Contain("gone"));
        }

        [Test]
        public void ABrokenSaveIsReportedAndStartsWithNoStars()
        {
            var storage = new MemoryStorage();
            storage.Slots[Game.DefaultSaveSlot] = "{ \"version\": 1, \"stars\": [\"a.1\", \"a.1\"], \"bestCoins\": [] }";
            var lines = new List<string>();

            var game = new Game(World(), storage, log: lines.Add);

            Assert.That(game.StarCount, Is.EqualTo(0));
            Assert.That(game.LastSave, Is.Null);
            Assert.That(lines[0], Does.StartWith("[Action3D] ").And.Contain("stars[1]").And.EndWith("; starting with no stars"));
        }

        [TestCase("{ \"version\": ")]
        [TestCase("{ \"version\": 2, \"stars\": [], \"bestCoins\": [] }")]
        public void ABrokenSaveIsNotWrittenOverWhenAStarIsTaken(string broken)
        {
            var storage = new MemoryStorage();
            storage.Slots[Game.DefaultSaveSlot] = broken;
            var lines = new List<string>();
            var game = new Game(World(), storage, log: lines.Add);
            var saves = new List<Progress>();
            game.Saved += saves.Add;

            TakeCoinThenStar(game, _first);

            Assert.That(storage.Slots[Game.DefaultSaveSlot], Is.EqualTo(broken));
            Assert.That(game.IsStarTaken("a.1"), Is.True);
            Assert.That(game.Current.Id, Is.EqualTo(TestWorld.HubId));
            Assert.That(saves, Is.Empty);
            Assert.That(game.LastSave, Is.Null);
            Assert.That(lines, Does.Contain("[Action3D] the save 'action3d' could not be read, so it is left as it is; playing on with 1 stars, but they are not kept"));
        }

        [Test]
        public void AnEmptySlotIsWrittenWhenAStarIsTaken()
        {
            var storage = new MemoryStorage();
            var game = new Game(World(), storage);

            Assert.That(storage.Slots, Is.Empty);
            TakeCoinThenStar(game, _first);

            Assert.That(storage.Slots, Does.ContainKey(Game.DefaultSaveSlot));
        }

        [Test]
        public void ASaveThatCannotBeReadIsReportedAndStartsWithNoStars()
        {
            var storage = new MemoryStorage { FailReads = true };
            var lines = new List<string>();

            var game = new Game(World(), storage, log: lines.Add);

            Assert.That(game.StarCount, Is.EqualTo(0));
            Assert.That(lines[0], Is.EqualTo("[Action3D] the save 'action3d' could not be read: the disk is unreadable; starting with no stars"));
        }

        [Test]
        public void ASaveThatCannotBeReadIsNotWrittenOverEvenAfterTheStorageRecovers()
        {
            var storage = new MemoryStorage { FailReads = true };
            storage.Slots[Game.DefaultSaveSlot] = "kept";
            var game = new Game(World(), storage);
            storage.FailReads = false;

            TakeCoinThenStar(game, _first);
            game.Restart();
            TestWorld.FetchStar(game, 0, _second);

            Assert.That(storage.Slots[Game.DefaultSaveSlot], Is.EqualTo("kept"));
            Assert.That(game.StarCount, Is.EqualTo(2));
        }

        [Test]
        public void ASaveThatCannotBeWrittenIsLoggedAndPlayGoesOn()
        {
            var storage = new MemoryStorage { FailWrites = true };
            var lines = new List<string>();
            var game = new Game(World(), storage, log: lines.Add);

            TakeCoinThenStar(game, _first);

            Assert.That(game.IsStarTaken("a.1"), Is.True);
            Assert.That(game.LastSave, Is.Null);
            Assert.That(game.Current.Id, Is.EqualTo(TestWorld.HubId));
            Assert.That(lines, Does.Contain("[Action3D] could not write the save (the disk is full); playing on, but the stars taken since the last save are not kept"));
        }

        [Test]
        public void StarsThatCouldNotBeWrittenAreKeptThroughARestart()
        {
            var storage = new MemoryStorage { FailWrites = true };
            var game = new Game(World(), storage);

            TakeCoinThenStar(game, _first);
            game.Restart();

            Assert.That(game.IsStarTaken("a.1"), Is.True);
            Assert.That(game.BestCoins("a"), Is.EqualTo(1));
            Assert.That(game.Lives, Is.EqualTo(Spec.Default.Lives));

            // 置き場が直れば、次に取った星で書けなかった星も書く。
            storage.FailWrites = false;
            TestWorld.FetchStar(game, 0, _second);
            Assert.That(storage.Slots[Game.DefaultSaveSlot], Does.Contain("\"stars\": [\"a.1\", \"a.2\"]"));
        }
    }
}
