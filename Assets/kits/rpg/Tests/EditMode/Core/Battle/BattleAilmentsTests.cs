using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;

namespace Rpg.Core.Tests
{
    // 戦闘でかかった状態異常が Game.Ailments を通ってメニュー・次の戦闘・保存へ届くかを確かめる。
    public sealed class BattleAilmentsTests
    {
        private const string _hero = "hero";
        private const string _poison = "poison";
        private const string _daze = "daze";

        private static readonly string _skills = @"{
  ""skills"": [
    { ""id"": ""fireball"" },
    { ""id"": ""venom"", ""battle"": { ""kind"": ""Afflict"", ""statusId"": """ + _poison + @""" } },
    { ""id"": ""lullaby"", ""battle"": { ""kind"": ""Afflict"", ""statusId"": """ + _daze + @""" } }
  ]
}";

        // 蛇は毒、羊は戦闘の中だけのめまいを必ず使い、勇者 (素早さ 10) の後に動く。
        private static readonly string _enemies = @"{
  ""enemies"": [
    {
      ""id"": ""snake"",
      ""stats"": [{ ""statId"": ""maxHp"", ""value"": 50 }, { ""statId"": ""speed"", ""value"": 1 }],
      ""skillIds"": [""venom""],
      ""actions"": [{ ""command"": ""Skill"", ""skillId"": ""venom"" }]
    },
    {
      ""id"": ""sheep"",
      ""stats"": [{ ""statId"": ""maxHp"", ""value"": 50 }, { ""statId"": ""speed"", ""value"": 1 }],
      ""skillIds"": [""lullaby""],
      ""actions"": [{ ""command"": ""Skill"", ""skillId"": ""lullaby"" }]
    }
  ]
}";

        private static readonly string _troops = @"{
  ""troops"": [{ ""id"": ""snake"", ""enemyIds"": [""snake""] }, { ""id"": ""sheep"", ""enemyIds"": [""sheep""] }]
}";

        private static readonly string _items = @"{
  ""items"": [
    { ""id"": """ + BattleTestContent.Potion + @""" },
    { ""id"": """ + TestMenu.Antidote + @""", ""battle"": { ""target"": ""OneAlly"", ""kind"": ""Cure"", ""statusId"": """ + _poison + @""" } }
  ]
}";

        // 逃げると必ず逃げられるようにし、かかった状態異常を持ったまま戦闘を終えられるようにする。
        private static readonly string _rules = @"{
  ""maxMoney"": 1000,
  ""start"": { ""members"": [""hero""] },
  ""battle"": {
    ""escapeChance"": 1,
    ""statuses"": [
      { ""id"": """ + _poison + @""", ""turns"": 3, ""damagePerTurn"": 2, ""staysAfterBattle"": true },
      { ""id"": """ + _daze + @""", ""turns"": 3 }
    ]
  }
}";

        private static readonly string _menu = @"{
  ""items"": [{ ""itemId"": """ + TestMenu.Antidote + @""", ""cures"": [""" + _poison + @"""] }]
}";

        [Test]
        public void AMemberPoisonedInBattleIsCuredByTheAntidoteInTheMenu()
        {
            var game = new Game(Read());
            EscapeAfterBeingHit(game, "snake");

            Assert.That(game.Ailments.Has(_hero, _poison), Is.True);

            var menu = new MenuMode(game, MenuJson.Read(game.Content, new ContentSource(_menu, TestMenu.SourceName)));
            game.Modes.Register(menu);
            menu.Open();
            game.Inventory.Add(TestMenu.Antidote, 1);

            Assert.That(menu.UseItem(TestMenu.Antidote, _hero), Is.EqualTo(ItemUseResult.Done));
            Assert.That(game.Ailments.Has(_hero, _poison), Is.False);
        }

        [Test]
        public void AStatusThatDoesNotStayAfterBattleIsGoneOnceTheBattleEnds()
        {
            var game = new Game(Read());
            EscapeAfterBeingHit(game, "sheep");

            Assert.That(game.Ailments.HasAny(_hero), Is.False);
        }

        [Test]
        public void ThePoisonComesBackInTheNextBattleWithTheTurnsItHadLeft()
        {
            var game = new Game(Read());
            var first = EscapeAfterBeingHit(game, "snake");
            Assert.That(first.Find(_hero).HasStatus(_poison), Is.False, "the battle drops its statuses once it is over");

            var second = BattleTestContent.Start(game, "sheep", game.Content.BattleSpec);

            Assert.That(second.Find(_hero).HasStatus(_poison), Is.True);
            Assert.That(game.Ailments.RemainingTurns(_hero, _poison), Is.EqualTo(3));
        }

        [Test]
        public void APoisonCuredInBattleIsGoneFromTheAilmentsAfterTheBattle()
        {
            var game = new Game(Read());
            game.Ailments.Of(_hero).Afflict(game.Content.BattleSpec.FindStatus(_poison).Effect, null, null);
            game.Inventory.Add(TestMenu.Antidote, 1);
            var battle = BattleTestContent.Start(game, "sheep", game.Content.BattleSpec);
            Assert.That(battle.Find(_hero).HasStatus(_poison), Is.True);

            Assert.That(battle.Choose(_hero, BattleChoice.Item(TestMenu.Antidote, _hero)), Is.EqualTo(BattleChoiceResult.Accepted));
            battle.RunRound();
            Assert.That(battle.Find(_hero).HasStatus(_poison), Is.False);
            Assert.That(game.Ailments.Has(_hero, _poison), Is.True, "the ailments change only when the battle ends");

            battle.Choose(_hero, BattleChoice.Escape());
            battle.RunRound();

            Assert.That(battle.Outcome, Is.EqualTo(BattleOutcome.Escaped));
            Assert.That(game.Ailments.Has(_hero, _poison), Is.False);
        }

        [Test]
        public void SavingAndReadingBackKeepsThePoisonAndItsTurns()
        {
            var content = Read();
            var game = new Game(content);
            game.Ailments.Of(_hero).Afflict(content.BattleSpec.FindStatus(_poison).EffectFor(2), null, null);
            var saved = GameSaveJson.Write(game);

            var loaded = new Game(content);
            GameSaveJson.Read(loaded, saved, "slot1.json");

            Assert.That(loaded.Ailments.Has(_hero, _poison), Is.True);
            Assert.That(loaded.Ailments.RemainingTurns(_hero, _poison), Is.EqualTo(2));
            Assert.That(GameSaveJson.Write(loaded), Is.EqualTo(saved));
        }

        [Test]
        public void TheTurnsLeftAreZeroWithoutThePoisonAndCountAPartTurnAsWhole()
        {
            var game = new Game(Read());

            Assert.That(game.Ailments.RemainingTurns(_hero, _poison), Is.EqualTo(0));
            Assert.That(game.Ailments.RemainingTurns(null, _poison), Is.EqualTo(0));
            Assert.That(((PartyAilments)null).RemainingTurns(_hero, _poison), Is.EqualTo(0));

            game.Ailments.Of(_hero).Afflict(new StatusEffectSpec(_poison, 1.5f, 1f, 2), null, null);

            Assert.That(game.Ailments.RemainingSeconds(_hero, _poison), Is.EqualTo(1.5f));
            Assert.That(game.Ailments.RemainingTurns(_hero, _poison), Is.EqualTo(2));
        }

        [Test]
        public void AMemberTakenOutOfThePartyComesBackWithoutThePoison()
        {
            var content = Read();
            var game = new Game(content);
            game.Ailments.Of(_hero).Afflict(content.BattleSpec.FindStatus(_poison).Effect, null, null);
            var cured = new List<string>();
            game.Ailments.Cured += cured.Add;

            Assert.That(game.Party.Remove(_hero), Is.EqualTo(PartyChange.Done));
            Assert.That(game.Ailments.HasAny(_hero), Is.False);
            Assert.That(game.Party.TryAdd(_hero), Is.EqualTo(PartyChange.Done));

            Assert.That(game.Ailments.Has(_hero, _poison), Is.False);
            Assert.That(cured, Is.Empty, "leaving the party is not a cure");
            var saved = GameSaveJson.Write(game);
            var loaded = new Game(content);
            GameSaveJson.Read(loaded, saved, "slot1.json");
            Assert.That(loaded.Ailments.HasAny(_hero), Is.False);
            Assert.That(GameSaveJson.Write(loaded), Is.EqualTo(saved));
        }

        [Test]
        public void ReadingASaveClearsTheAilmentsItDoesNotHold()
        {
            var content = Read();
            var saved = GameSaveJson.Write(new Game(content));
            var game = new Game(content);
            game.Ailments.Of(_hero).Afflict(content.BattleSpec.FindStatus(_poison).Effect, null, null);

            GameSaveJson.Read(game, saved, "slot1.json");

            Assert.That(game.Ailments.HasAny(_hero), Is.False);
        }

        [Test]
        public void ASaveWithAnUnknownStatusIsRejectedWithItsPlace()
        {
            var content = Read();
            var game = new Game(content);
            game.Ailments.Of(_hero).Afflict(content.BattleSpec.FindStatus(_poison).Effect, null, null);
            var saved = GameSaveJson.Write(game).Replace("\"" + _poison + "\"", "\"curse\"");

            var e = Assert.Throws<FormatException>(() => GameSaveJson.Read(new Game(content), saved, "slot1.json"));
            Assert.That(e.Message, Does.Contain("party[0].ailments[0].statusId"));
        }

        [Test]
        public void ASaveWithoutAilmentsStillReads()
        {
            var content = Read();
            var saved = Regex.Replace(GameSaveJson.Write(new Game(content)), ",\\s*\"ailments\"\\s*:\\s*\\[\\s*\\]", string.Empty);
            Assert.That(saved, Does.Not.Contain("ailments"));

            var loaded = new Game(content);
            GameSaveJson.Read(loaded, saved, "slot1.json");

            Assert.That(loaded.Ailments.HasAny(_hero), Is.False);
        }

        private static Content Read()
        {
            return TestContent.Read(new Dictionary<ContentFile, string>
            {
                { ContentFile.Stats, BattleTestContent.Stats },
                { ContentFile.LevelCurve, BattleTestContent.LevelCurve },
                { ContentFile.Members, BattleTestContent.Members },
                { ContentFile.Enemies, _enemies },
                { ContentFile.Skills, _skills },
                { ContentFile.Items, _items },
                { ContentFile.Troops, _troops },
                { ContentFile.Rules, _rules },
            });
        }

        // 1 ラウンド目に守って敵の技を受け、2 ラウンド目に先に動いて逃げる。逃げるまで状態異常のターンは進まない。
        private static Battle EscapeAfterBeingHit(Game game, string troopId)
        {
            var battle = BattleTestContent.Start(game, troopId, game.Content.BattleSpec);
            Assert.That(battle.Choose(_hero, BattleChoice.Guard()), Is.EqualTo(BattleChoiceResult.Accepted));
            battle.RunRound();
            Assert.That(battle.Find(_hero).StatusIds, Is.Not.Empty, "the enemy hit the hero with its status");

            Assert.That(battle.Choose(_hero, BattleChoice.Escape()), Is.EqualTo(BattleChoiceResult.Accepted));
            battle.RunRound();
            Assert.That(battle.Outcome, Is.EqualTo(BattleOutcome.Escaped));
            return battle;
        }
    }
}
