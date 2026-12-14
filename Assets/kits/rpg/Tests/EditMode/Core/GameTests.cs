using System;
using NUnit.Framework;

namespace Rpg.Core.Tests
{
    public sealed class GameTests
    {
        [Test]
        public void ANewGameStartsFromTheRules()
        {
            var game = new Game(TestContent.Read());

            Assert.That(game.MapId, Is.EqualTo("village"));
            Assert.That(game.X, Is.EqualTo(2));
            Assert.That(game.Y, Is.EqualTo(3));
            Assert.That(game.Money, Is.EqualTo(50));
            Assert.That(game.Party.Members, Has.Count.EqualTo(1));
            Assert.That(game.Party.Members[0].Id, Is.EqualTo("hero"));
            Assert.That(game.Inventory.CountOf(TestContent.Potion), Is.EqualTo(2));
            Assert.That(game.Flags.Count, Is.EqualTo(0));
        }

        [Test]
        public void AJoiningMemberStartsAtTheSpecLevelWithFullPoints()
        {
            var game = new Game(TestContent.Read());

            Assert.That(game.Party.TryAdd("mage"), Is.EqualTo(PartyChange.Done));
            var mage = game.Party.Find("mage");

            Assert.That(mage.Level, Is.EqualTo(2));
            Assert.That(mage.Experience, Is.EqualTo(10));
            Assert.That(mage.MaxHp, Is.EqualTo(17), "12 at level 1 and 5 for reaching level 2");
            Assert.That(mage.Hp, Is.EqualTo(17));
            Assert.That(mage.Mp, Is.EqualTo(10));
        }

        [Test]
        public void AMemberWithNoBaseHpJoinsWithOneHpInsteadOfDown()
        {
            const string mageAtTwelve = "\"level\": 2,\n      \"stats\": [{ \"statId\": \"maxHp\", \"value\": 12 }";
            const string hpFromOne = "{ \"id\": \"maxHp\", \"baseValue\": 1, \"min\": 1 }";
            var members = TestContent.Members.Replace("\r\n", "\n");
            Assert.That(members, Does.Contain(mageAtTwelve), "the test members still give the mage 12 HP at level 2");
            Assert.That(TestContent.Stats, Does.Contain(hpFromOne), "the test stats still keep the max HP at 1 or more");
            var files = TestContent.Files();
            files[ContentFile.Stats] = TestContent.Stats.Replace(hpFromOne, "{ \"id\": \"maxHp\", \"baseValue\": 1, \"min\": 0 }");
            files[ContentFile.Members] = members.Replace(mageAtTwelve, "\"level\": 1,\n      \"stats\": [{ \"statId\": \"maxHp\", \"value\": 0 }");
            var game = new Game(TestContent.Read(files));

            Assert.That(game.Party.TryAdd("mage"), Is.EqualTo(PartyChange.Done));
            var mage = game.Party.Find("mage");

            Assert.That(mage.MaxHp, Is.EqualTo(1));
            Assert.That(mage.Hp, Is.EqualTo(1));
            Assert.That(mage.IsDown, Is.False);
        }

        [Test]
        public void AJoiningMemberWearsTheSpecEquipment()
        {
            var game = new Game(TestContent.Read());
            var hero = game.Party.Find("hero");

            Assert.That(hero.Gear.ItemIn("weapon"), Is.EqualTo(TestContent.Sword));
            Assert.That(hero.Stats.Value("attack"), Is.EqualTo(8f), "5 and 3 from the sword");
        }

        [Test]
        public void ThePartyRefusesUnknownRepeatedAndExtraMembers()
        {
            var content = TestContent.With(ContentFile.Rules, "{ \"maxPartySize\": 2, \"start\": { \"members\": [\"hero\"] } }");
            var game = new Game(content);

            Assert.That(game.Party.TryAdd("thief"), Is.EqualTo(PartyChange.UnknownMember));
            Assert.That(game.Party.TryAdd("hero"), Is.EqualTo(PartyChange.AlreadyIn));
            Assert.That(game.Party.TryAdd("mage"), Is.EqualTo(PartyChange.Done));
            Assert.That(game.Party.IsFull, Is.True);
            Assert.That(game.Party.Remove("thief"), Is.EqualTo(PartyChange.NotIn));
            Assert.That(game.Party.Remove("hero"), Is.EqualTo(PartyChange.Done));
            Assert.That(game.Party.Members, Has.Count.EqualTo(1));
        }

        [Test]
        public void LevellingUpGrowsTheStatsButDoesNotHeal()
        {
            var game = new Game(TestContent.Read());
            var hero = game.Party.Find("hero");
            hero.SetHp(5);

            var gained = hero.AddExperience(30);

            Assert.That(gained, Is.EqualTo(2));
            Assert.That(hero.Level, Is.EqualTo(3));
            Assert.That(hero.MaxHp, Is.EqualTo(30));
            Assert.That(hero.Hp, Is.EqualTo(5));
        }

        [Test]
        public void TakingOffGearThatRaisedTheMaxClampsTheHp()
        {
            var game = new Game(TestContent.Read());
            var hero = game.Party.Find("hero");
            hero.Gear.TryEquip(TestContent.Armor, "body", out _);
            hero.SetHp(hero.MaxHp);
            Assert.That(hero.Hp, Is.EqualTo(30));

            hero.Gear.TryUnequip("body", out _);

            Assert.That(hero.MaxHp, Is.EqualTo(20));
            Assert.That(hero.Hp, Is.EqualTo(20));
        }

        [Test]
        public void HpAndMpStayWithinZeroAndTheMax()
        {
            var game = new Game(TestContent.Read());
            var hero = game.Party.Find("hero");

            hero.SetHp(-3);
            hero.SetMp(99);

            Assert.That(hero.Hp, Is.EqualTo(0));
            Assert.That(hero.IsDown, Is.True);
            Assert.That(hero.Mp, Is.EqualTo(6));
        }

        [Test]
        public void MoneyStopsAtTheMaxAndCannotGoBelowZero()
        {
            var game = new Game(TestContent.Read());

            Assert.That(game.AddMoney(2000), Is.EqualTo(950));
            Assert.That(game.Money, Is.EqualTo(1000));
            Assert.That(game.TrySpendMoney(1001), Is.False);
            Assert.That(game.TrySpendMoney(400), Is.True);
            Assert.That(game.Money, Is.EqualTo(600));
            Assert.Throws<ArgumentOutOfRangeException>(() => game.AddMoney(-1));
        }

        [Test]
        public void MovingNeedsAKnownMap()
        {
            var game = new Game(TestContent.Read());

            Assert.That(game.MoveTo("castle", 0, 0), Is.False);
            Assert.That(game.MapId, Is.EqualTo("village"));
            Assert.That(game.MoveTo("meadow", 7, 8), Is.True);
            Assert.That(game.Map.Id, Is.EqualTo("meadow"));
            Assert.That(game.X, Is.EqualTo(7));
            Assert.That(game.Y, Is.EqualTo(8));
        }
    }
}
