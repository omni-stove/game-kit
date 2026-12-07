using System.IO;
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
        public void ANewShippedGameSavesAndReadsBack()
        {
            var content = ContentJson.Read(Source);
            var game = new Game(content);
            var saved = GameSaveJson.Write(game);

            var loaded = new Game(content);
            GameSaveJson.Read(loaded, saved, "slot.json");

            Assert.That(GameSaveJson.Write(loaded), Is.EqualTo(saved));
        }

        private static ContentSource Source(ContentFile file)
        {
            return new ContentSource(File.ReadAllText(PathOf(file)), ContentFiles.ResourcePathOf(file) + ".json");
        }

        // Unity はプロジェクトのルートで、dotnet は bin の下で走らせるので、両方から上へ探す。
        private static string PathOf(ContentFile file)
        {
            var name = ContentFiles.NameOf(file) + ".json";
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
