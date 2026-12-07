using System.IO;
using System.Linq;
using GameKit.Core;
using NUnit.Framework;

namespace Rpg.Core.Tests
{
    // キットの Resources/Rpg の JSON が読めて、新しく始めたゲームを保存して読み戻せるかを確かめる。ゲームはこの JSON を書き換える元にするため。
    public sealed class ShippedDataTests
    {
        [Test]
        public void TheShippedFilesReadIntoContent()
        {
            var content = ContentJson.Read(Source);

            Assert.That(content.Members, Is.Not.Empty);
            Assert.That(content.Troops, Is.Not.Empty);
            Assert.That(content.FindMap(content.Rules.Start.MapId), Is.Not.Null);
        }

        [Test]
        public void TheShippedStatsMatchTheDefaults()
        {
            var stats = StatSheetJson.Parse(File.ReadAllText(PathOf(ContentFile.Stats)), "stats.json");
            var expected = DefaultStats.Spec;

            Assert.That(stats.Stats, Has.Count.EqualTo(expected.Stats.Count));
            for (var i = 0; i < expected.Stats.Count; i++)
            {
                Assert.That(stats.Stats[i].Id, Is.EqualTo(expected.Stats[i].Id));
                Assert.That(stats.Stats[i].BaseValue, Is.EqualTo(expected.Stats[i].BaseValue), expected.Stats[i].Id);
                Assert.That(stats.Stats[i].Min, Is.EqualTo(expected.Stats[i].Min), expected.Stats[i].Id);
                Assert.That(stats.Stats[i].Max, Is.EqualTo(expected.Stats[i].Max), expected.Stats[i].Id);
            }
        }

        [Test]
        public void TheShippedRulesMatchTheDefaultLimits()
        {
            var rules = RulesJson.Parse(File.ReadAllText(PathOf(ContentFile.Rules)), "rules.json");

            Assert.That(rules.HpStatId, Is.EqualTo(RulesSpec.DefaultHpStatId));
            Assert.That(rules.MpStatId, Is.EqualTo(RulesSpec.DefaultMpStatId));
            Assert.That(rules.MaxPartySize, Is.EqualTo(RulesSpec.DefaultMaxPartySize));
            Assert.That(rules.MaxMoney, Is.EqualTo(RulesSpec.DefaultMaxMoney));
        }

        [Test]
        public void TheShippedContentBuildsABattleSpecWithFireAndHeal()
        {
            var spec = ContentJson.Read(Source).BattleSpec;

            Assert.That(spec.FindSkill("fire"), Is.Not.Null);
            Assert.That(spec.FindSkill("fire").Effect.ElementId, Is.EqualTo("fire"));
            Assert.That(spec.FindSkill("heal"), Is.Not.Null);
            Assert.That(spec.FindSkill("heal").Effect.Kind, Is.EqualTo(BattleEffectKind.Heal));
            Assert.That(spec.Items, Is.Not.Empty);
            Assert.That(spec.FindStatus("poison").StaysAfterBattle, Is.True);
            Assert.That(spec.EscapeChance, Is.EqualTo(0.5f));
        }

        [Test]
        public void TheShippedMageBurnsASlimeWithFire()
        {
            var content = ContentJson.Read(Source);
            var game = new Game(content);
            var battle = new Battle(game, content.FindTroop("slimes"), content.BattleSpec, 1);

            Assert.That(battle.Choose("hero", BattleChoice.Guard()), Is.EqualTo(BattleChoiceResult.Accepted));
            Assert.That(battle.Choose("mage", BattleChoice.Skill("fire", "slime#1")), Is.EqualTo(BattleChoiceResult.Accepted));
            battle.RunRound();

            var hit = battle.Events.FirstOrDefault(e => e.Kind == BattleEventKind.Damaged && e.ActorId == "mage");
            Assert.That(hit, Is.Not.Null);
            Assert.That(hit.TargetId, Is.EqualTo("slime#1"));
            Assert.That(hit.Id, Is.EqualTo("fire"));
            Assert.That(hit.Amount, Is.GreaterThan(0));
        }

        [Test]
        public void ANewShippedGameSavesAndReadsBack()
        {
            var content = ContentJson.Read(Source);
            var game = new Game(content);
            var saved = GameSaveJson.Write(game);

            var loaded = new Game(content);
            GameSaveJson.Read(loaded, saved, "slot.json");

            Assert.That(GameSaveJson.Write(loaded), Is.EqualTo(saved));
        }

        [Test]
        public void TheShippedFieldWritesTheDefaultMoveDeadZone()
        {
            var field = FieldJson.Parse(File.ReadAllText(PathOf(FieldFiles.NameOf(FieldFile.Field))), "field.json");

            Assert.That(field.MoveDeadZone, Is.EqualTo(FieldSpec.DefaultMoveDeadZone));
        }

        private static ContentSource Source(ContentFile file)
        {
            return new ContentSource(File.ReadAllText(PathOf(file)), TestContent.SourceNameOf(file));
        }

        private static string PathOf(ContentFile file)
        {
            return PathOf(ContentFiles.NameOf(file));
        }

        // Unity はプロジェクトのルートで、dotnet は bin の下で走らせるので、両方から上へ探す。
        private static string PathOf(string fileName)
        {
            var name = fileName + ".json";
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "rpg", "Resources", ContentFiles.Folder, name);
                    if (File.Exists(path))
                    {
                        return path;
                    }
                }
            }

            Assert.Ignore("Assets/kits/rpg exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
