using System.IO;
using NUnit.Framework;

namespace Rpg.Core.Tests
{
    // キットの Resources/Rpg のフィールドの JSON が内容と合い、新しく始めたゲームがその場から歩けるかを確かめる。
    public sealed class ShippedFieldDataTests
    {
        [Test]
        public void TheShippedFieldReadsAgainstTheShippedContent()
        {
            var content = ContentJson.Read(ContentSource);
            var field = FieldContentJson.Read(content, FieldSource);

            Assert.That(field.Field.Maps, Has.Count.EqualTo(content.Maps.Count));
            foreach (var map in content.Maps)
            {
                Assert.That(field.Field.FindMap(map.Id), Is.Not.Null, map.Id);
            }
        }

        [Test]
        public void ANewShippedGameStartsOnAFreeCell()
        {
            var content = ContentJson.Read(ContentSource);
            var game = new Game(content);
            var field = new Field(game, FieldContentJson.Read(content, FieldSource), 0);
            game.Modes.Register(field);

            Assert.That(field.Map, Is.Not.Null);
            Assert.That(field.Map.TileAt(game.X, game.Y).Passable, Is.True);
            Assert.That(field.Map.ChestAt(game.X, game.Y), Is.Null);
            Assert.That(field.Move(FieldDirection.Up), Is.EqualTo(FieldActionResult.Moved));
        }

        private static Source ContentSource(ContentFile file)
        {
            return new Source(File.ReadAllText(PathOf(ContentFiles.NameOf(file))), ContentFiles.ResourcePathOf(file) + ".json");
        }

        private static Source FieldSource(FieldFile file)
        {
            return new Source(File.ReadAllText(PathOf(FieldFiles.NameOf(file))), FieldFiles.ResourcePathOf(file) + ".json");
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
