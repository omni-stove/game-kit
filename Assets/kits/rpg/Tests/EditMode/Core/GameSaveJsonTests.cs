using System;
using NUnit.Framework;

namespace Rpg.Core.Tests
{
    public sealed class GameSaveJsonTests
    {
        [Test]
        public void WritingAndReadingBackGivesTheSameState()
        {
            var content = TestContent.Read();
            var game = Played(content);
            var saved = GameSaveJson.Write(game);

            var loaded = new Game(content);
            GameSaveJson.Read(loaded, saved, "slot1.json");

            Assert.That(GameSaveJson.Write(loaded), Is.EqualTo(saved));
            Assert.That(loaded.Money, Is.EqualTo(game.Money));
            Assert.That(loaded.MapId, Is.EqualTo("meadow"));
            Assert.That(loaded.X, Is.EqualTo(5));
            Assert.That(loaded.Y, Is.EqualTo(6));
            Assert.That(loaded.Party.Members, Has.Count.EqualTo(2));
            var hero = loaded.Party.Members[0];
            Assert.That(hero.Id, Is.EqualTo("hero"));
            Assert.That(hero.Level, Is.EqualTo(2));
            Assert.That(hero.Experience, Is.EqualTo(15));
            Assert.That(hero.Hp, Is.EqualTo(9));
            Assert.That(hero.Gear.ItemIn("body"), Is.EqualTo(TestContent.Armor));
            Assert.That(hero.MaxHp, Is.EqualTo(35), "20, 5 for level 2 and 10 from the armor");
            Assert.That(loaded.Party.Members[1].Mp, Is.EqualTo(3));
            Assert.That(loaded.Inventory.CountOf(TestContent.Potion), Is.EqualTo(11));
            Assert.That(loaded.Inventory.CountOf(TestContent.Sword), Is.EqualTo(1));
            Assert.That(loaded.Flags.Get("met-the-king"), Is.EqualTo(1));
            Assert.That(loaded.Flags.Get("chapter"), Is.EqualTo(3));
        }

        [Test]
        public void ReadingBackKeepsTheStacksAsTheyWere()
        {
            var content = TestContent.Read();
            var game = new Game(content);
            game.Inventory.Add(TestContent.Potion, 12);
            game.Inventory.Add(TestContent.Sword, 1);
            game.Inventory.Add(TestContent.Potion, 6);
            game.Inventory.TryTake(game.Inventory.Stacks[0].Handle, 4, out _);
            var saved = GameSaveJson.Write(game);

            var loaded = new Game(content);
            GameSaveJson.Read(loaded, saved, "slot1.json");

            Assert.That(loaded.Inventory.Stacks, Has.Count.EqualTo(game.Inventory.Stacks.Count));
            for (var i = 0; i < game.Inventory.Stacks.Count; i++)
            {
                Assert.That(loaded.Inventory.Stacks[i].ItemId, Is.EqualTo(game.Inventory.Stacks[i].ItemId), "stack " + i);
                Assert.That(loaded.Inventory.Stacks[i].Count, Is.EqualTo(game.Inventory.Stacks[i].Count), "stack " + i);
            }
        }

        [Test]
        public void ReadingReturnsToTheFieldAndForgetsTheBattle()
        {
            var content = TestContent.Read();
            var saved = GameSaveJson.Write(new Game(content));
            var game = new Game(content);
            game.StartBattle("slimes");

            GameSaveJson.Read(game, saved, "slot1.json");

            Assert.That(game.Modes.Current, Is.EqualTo(ModeKind.Field));
            Assert.That(game.Encounter, Is.Null);
        }

        [Test]
        public void TheFieldIsEnteredWithTheStateReadBack()
        {
            var content = TestContent.Read();
            var saved = GameSaveJson.Write(new Game(content));
            var game = new Game(content);
            game.MoveTo("meadow", 5, 6);
            game.StartBattle("slimes");
            var field = new MapRecordingMode(ModeKind.Field);
            var battle = new MapRecordingMode(ModeKind.Battle);
            game.Modes.Register(field);
            game.Modes.Register(battle);

            GameSaveJson.Read(game, saved, "slot1.json");

            Assert.That(battle.LeftOn, Is.EqualTo("meadow"));
            Assert.That(field.EnteredOn, Is.EqualTo("village"));
        }

        [Test]
        public void BrokenSavesAreRejectedWithTheSourceName()
        {
            var game = new Game(TestContent.Read());

            var e = Assert.Throws<FormatException>(() => GameSaveJson.Read(game, "{ \"version\": 1, ", "slot1.json"));

            Assert.That(e.Message, Does.Contain("slot1.json"));
        }

        [Test]
        public void AnotherVersionIsRejectedBeforeItsItems()
        {
            var game = new Game(TestContent.Read());

            var e = Assert.Throws<FormatException>(() => GameSaveJson.Read(game, "{ \"version\": 3, \"gold\": 5 }", "slot1.json"));

            Assert.That(e.Message, Is.EqualTo("rpg save JSON 'slot1.json' item 'version' is invalid: version 3 is newer than the current version 2"));
            var old = Assert.Throws<FormatException>(() => GameSaveJson.Read(game, "{ \"version\": 0, \"gold\": 5 }", "slot1.json"));
            Assert.That(old.Message, Is.EqualTo("rpg save JSON 'slot1.json' item 'version' is invalid: version 0 is older than the oldest readable version 1"));
        }

        [Test]
        public void ASaveOfTheCurrentVersionIsWrittenBackToTheSameText()
        {
            var content = TestContent.Read();
            var saved = GameSaveJson.Write(Played(content));
            var loaded = new Game(content);

            GameSaveJson.Read(loaded, saved, "slot1.json");

            Assert.That(saved, Does.Contain("\"version\": 2"));
            Assert.That(GameSaveJson.Write(loaded), Is.EqualTo(saved));
        }

        [Test]
        public void BrokenFlagPairsOfVersionOneAreRefusedAsAFailedUpgradeAndTheStateIsKept()
        {
            var content = TestContent.Read();
            var before = GameSaveJson.Write(Played(content))
                .Replace("\"version\": 2", "\"version\": 1")
                .Replace("\"flags\": {\"chapter\":3,\"met-the-king\":1}", "\"flags\": [{\"key\": \"chapter\", \"value\": \"3\"}]");
            var game = new Game(content);
            game.AddMoney(7);

            var e = Assert.Throws<FormatException>(() => GameSaveJson.Read(game, before, "slot1.json"));

            Assert.That(e.Message, Does.StartWith("rpg save JSON 'slot1.json' is invalid: upgrading from version 1 to 2 failed: invalid flags at [0].value"));
            Assert.That(e.Message, Does.Contain("chapter"));
            Assert.That(game.Money, Is.EqualTo(57));
        }

        [Test]
        public void TheFlagsAreWrittenInTheShapeOfStoryFlagsJson()
        {
            var content = TestContent.Read();
            var game = Played(content);

            var saved = GameSaveJson.Write(game);

            Assert.That(saved, Does.Contain("\"version\": 2"));
            Assert.That(saved, Does.Contain("\"flags\": {\"chapter\":3,\"met-the-king\":1}"));
        }

        [Test]
        public void ASaveOfVersionOneWithFlagPairsIsStillRead()
        {
            var content = TestContent.Read();
            var game = Played(content);
            var current = GameSaveJson.Write(game);
            var before = current
                .Replace("\"version\": 2", "\"version\": 1")
                .Replace(
                    "\"flags\": {\"chapter\":3,\"met-the-king\":1}",
                    "\"flags\": [\n    {\n      \"key\": \"chapter\",\n      \"value\": 3\n    },\n    {\n      \"key\": \"met-the-king\",\n      \"value\": 1\n    }\n  ]");
            Assert.That(before, Does.Contain("\"key\": \"chapter\""), "the old save is built from the new one");

            var loaded = new Game(content);
            GameSaveJson.Read(loaded, before, "slot1.json");

            Assert.That(loaded.Flags.Get("chapter"), Is.EqualTo(3));
            Assert.That(loaded.Flags.Get("met-the-king"), Is.EqualTo(1));
            Assert.That(loaded.Money, Is.EqualTo(170));
            Assert.That(loaded.MapId, Is.EqualTo("meadow"));
            Assert.That(loaded.Party.Members[0].Experience, Is.EqualTo(15));
            Assert.That(loaded.Party.Members[0].Hp, Is.EqualTo(9));
            Assert.That(loaded.Party.Members[1].Mp, Is.EqualTo(3));
            Assert.That(loaded.Inventory.CountOf(TestContent.Potion), Is.EqualTo(11));
            Assert.That(GameSaveJson.Write(loaded), Is.EqualTo(current), "saving again writes the new shape");
        }

        [Test]
        public void BrokenFlagsAreRejectedAtTheFlags()
        {
            var content = TestContent.Read();
            var saved = GameSaveJson.Write(Played(content)).Replace("\"chapter\":3", "\"chapter\":\"3\"");

            var e = Assert.Throws<FormatException>(() => GameSaveJson.Read(new Game(content), saved, "slot1.json"));

            Assert.That(e.Message, Does.Contain("flags").And.Contain("chapter"));
        }

        [Test]
        public void AnUnknownMemberIsRejectedAndTheStateIsKept()
        {
            var content = TestContent.Read();
            var game = new Game(content);
            game.AddMoney(7);
            var saved = GameSaveJson.Write(new Game(content)).Replace("\"hero\"", "\"thief\"");

            var e = Assert.Throws<FormatException>(() => GameSaveJson.Read(game, saved, "slot1.json"));

            Assert.That(e.Message, Does.Contain("party[0].memberId").And.Contain("thief"));
            Assert.That(game.Money, Is.EqualTo(57));
            Assert.That(game.Party.Members[0].Id, Is.EqualTo("hero"));
        }

        [Test]
        public void AnUnknownItemIsRejected()
        {
            var content = TestContent.Read();
            var saved = GameSaveJson.Write(new Game(content)).Replace(TestContent.Potion, "44444444-4444-4444-8444-444444444444");

            var e = Assert.Throws<FormatException>(() => GameSaveJson.Read(new Game(content), saved, "slot1.json"));

            Assert.That(e.Message, Does.Contain("inventory[0].itemId"));
        }

        [Test]
        public void GearThatNoLongerFitsIsRejected()
        {
            var content = TestContent.Read();
            var saved = GameSaveJson.Write(new Game(content)).Replace("\"weapon\"", "\"body\"");

            var e = Assert.Throws<FormatException>(() => GameSaveJson.Read(new Game(content), saved, "slot1.json"));

            Assert.That(e.Message, Does.Contain("party[0].equipment[0]"));
        }

        [Test]
        public void NegativeMoneyIsRejected()
        {
            var content = TestContent.Read();
            var saved = GameSaveJson.Write(new Game(content)).Replace("\"money\": 50", "\"money\": -1");

            var e = Assert.Throws<FormatException>(() => GameSaveJson.Read(new Game(content), saved, "slot1.json"));

            Assert.That(e.Message, Does.Contain("money"));
        }

        [Test]
        public void HpAboveTheMaxIsClampedToIt()
        {
            var content = TestContent.Read();
            var saved = GameSaveJson.Write(new Game(content)).Replace("\"hp\": 20", "\"hp\": 500");
            var game = new Game(content);

            GameSaveJson.Read(game, saved, "slot1.json");

            Assert.That(game.Party.Members[0].Hp, Is.EqualTo(20));
        }

        private static Game Played(Content content)
        {
            var game = new Game(content);
            game.Party.TryAdd("mage");
            var hero = game.Party.Find("hero");
            hero.AddExperience(15);
            hero.Gear.TryEquip(TestContent.Armor, "body", out _);
            hero.SetHp(9);
            game.Party.Find("mage").SetMp(3);
            game.Inventory.Add(TestContent.Potion, 9);
            game.Inventory.Add(TestContent.Sword, 1);
            game.AddMoney(120);
            game.Flags.Set("met-the-king", 1);
            game.Flags.Set("chapter", 3);
            game.MoveTo("meadow", 5, 6);
            return game;
        }

        private sealed class MapRecordingMode : GameKit.Core.IMode<ModeKind, Game>
        {
            public MapRecordingMode(ModeKind kind)
            {
                Kind = kind;
            }

            public ModeKind Kind { get; }

            public string EnteredOn { get; private set; }

            public string LeftOn { get; private set; }

            public void Enter(Game game)
            {
                EnteredOn = game.MapId;
            }

            public void Leave(Game game)
            {
                LeftOn = game.MapId;
            }

            public void Tick(Game game, float deltaSeconds)
            {
            }
        }
    }
}
