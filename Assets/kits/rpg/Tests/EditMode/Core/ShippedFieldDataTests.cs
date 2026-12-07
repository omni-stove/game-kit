using System.Collections.Generic;
using System.IO;
using GameKit.Core;
using NUnit.Framework;

namespace Rpg.Core.Tests
{
    // キットの Resources/Rpg のフィールドの JSON が内容と合い、新しく始めたゲームがその場から歩けるかを確かめる。
    public sealed class ShippedFieldDataTests
    {
        [Test]
        public void TheShippedFieldReadsAgainstTheShippedContent()
        {
            var content = ContentJson.Read(ContentFileSource);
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
            var content = ContentJson.Read(ContentFileSource);
            var game = new Game(content);
            var field = new Field(game, FieldContentJson.Read(content, FieldSource), 0);
            game.Modes.Register(field);

            Assert.That(field.Map, Is.Not.Null);
            Assert.That(field.Map.TileAt(game.X, game.Y).Passable, Is.True);
            Assert.That(field.Map.ChestAt(game.X, game.Y), Is.Null);
            Assert.That(field.Move(FieldDirection.Up), Is.EqualTo(FieldActionResult.Moved));
        }

        [Test]
        public void TheShopsAndInnsTheShippedEventsOpenAreInTheShippedMenu()
        {
            var content = ContentJson.Read(ContentFileSource);
            var field = FieldContentJson.Read(content, FieldSource);
            var menu = MenuJson.Read(content, new ContentSource(File.ReadAllText(PathOf(MenuJson.FileName)), MenuJson.ResourcePath + ".json"));

            Assert.DoesNotThrow(() => FieldContentJson.CheckFacilities(field, menu, FieldFiles.ResourcePathOf(FieldFile.Scripts) + ".json"));
        }

        // 町で店と宿に話しかけ、洞くつを抜けてボスの前に立てるかを、出口をたどって確かめる。歩き回る NPC は道をふさがないものとする。
        [Test]
        public void TheShopTheInnAndTheBossCanBeReachedFromTheStart()
        {
            var content = ContentJson.Read(ContentFileSource);
            var field = FieldContentJson.Read(content, FieldSource);
            var reached = Reachable(field.Field, content.Rules.Start.MapId, content.Rules.Start.X, content.Rules.Start.Y);

            var talkedTo = new List<string>();
            var cleared = false;
            foreach (var map in field.Field.Maps)
            {
                foreach (var npc in map.Npcs)
                {
                    if (npc.ScriptId.Length == 0 || !HasNeighbor(reached, map.Id, npc.X, npc.Y))
                    {
                        continue;
                    }

                    talkedTo.Add(npc.ScriptId);
                    foreach (var command in field.Scripts.Find(npc.ScriptId).Commands)
                    {
                        cleared |= command.Type == FieldCommands.ClearId;
                    }
                }
            }

            Assert.That(talkedTo, Does.Contain("rpg.village.shop"));
            Assert.That(talkedTo, Does.Contain("rpg.village.inn"));
            Assert.That(cleared, Is.True, "an npc whose event clears the adventure can be reached");
        }

        private static HashSet<string> Reachable(FieldSpec field, string mapId, int x, int y)
        {
            var reached = new HashSet<string>();
            var open = new Queue<(string Map, int X, int Y)>();
            open.Enqueue((mapId, x, y));
            while (open.Count > 0)
            {
                var (id, cx, cy) = open.Dequeue();
                if (!reached.Add(Key(id, cx, cy)))
                {
                    continue;
                }

                var map = field.FindMap(id);
                var exit = map.ExitAt(cx, cy);
                if (exit != null)
                {
                    var to = field.FindMap(exit.ToMapId);
                    var entrance = to.FindEntrance(exit.ToEntranceId);
                    open.Enqueue((to.Id, entrance.X, entrance.Y));
                    continue;
                }

                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    if (IsFree(map, cx + dx, cy + dy))
                    {
                        open.Enqueue((id, cx + dx, cy + dy));
                    }
                }
            }

            return reached;
        }

        private static bool IsFree(FieldMapSpec map, int x, int y)
        {
            var tile = map.TileAt(x, y);
            if (tile == null || !tile.Passable || map.ChestAt(x, y) != null || (map.ThingAt(x, y) != null && map.ThingAt(x, y).Solid))
            {
                return false;
            }

            foreach (var npc in map.Npcs)
            {
                if (npc.Route.Count == 0 && npc.X == x && npc.Y == y)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool HasNeighbor(HashSet<string> reached, string mapId, int x, int y)
        {
            return reached.Contains(Key(mapId, x + 1, y)) || reached.Contains(Key(mapId, x - 1, y))
                || reached.Contains(Key(mapId, x, y + 1)) || reached.Contains(Key(mapId, x, y - 1));
        }

        private static string Key(string mapId, int x, int y)
        {
            return mapId + ":" + x + "," + y;
        }

        private static ContentSource ContentFileSource(ContentFile file)
        {
            return new ContentSource(File.ReadAllText(PathOf(ContentFiles.NameOf(file))), ContentFiles.ResourcePathOf(file) + ".json");
        }

        private static ContentSource FieldSource(FieldFile file)
        {
            return new ContentSource(File.ReadAllText(PathOf(FieldFiles.NameOf(file))), FieldFiles.ResourcePathOf(file) + ".json");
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
