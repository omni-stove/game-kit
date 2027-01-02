using System.IO;
using System.Reflection;
using NUnit.Framework;
using Rpg.Editor;
using Rpg.Runtime;

namespace Rpg.Tests
{
    public sealed class PackageTests
    {
        [Test]
        public void ThePackageListsTheDemoSample()
        {
            var package = Read("package.json");

            Assert.That(package, Does.Contain("\"path\": \"Samples~/Demo\""));
            Assert.That(package, Does.Contain("\"displayName\": \"Demo\""));
        }

        [Test]
        public void WhatTheReadmeStepsNameExists()
        {
            var readme = Read("README.md");

            Assert.That(readme, Does.Contain(SceneBuilder.MenuPath.Replace("/", " > ")));
            foreach (var file in new[] { DataFiles.SoundsFile, DataFiles.FeedbackFile, DataFiles.TouchControlsFile, "maps" })
            {
                var relative = "Resources/" + DataFiles.Folder + "/" + file + ".json";
                Assert.That(readme, Does.Contain(relative));
                Read(relative);
            }

            Assert.That(readme, Does.Contain("`" + Bootstrap.DefaultBattleMusicArea + "`"));
            Assert.That(readme, Does.Contain("`" + Bootstrap.DefaultSettingsKeyPrefix + "`"));

            // README は Inspector に出る名前で書くので、その元の欄の名前と組にして確かめる。
            foreach (var (label, field) in new[]
            {
                ("Sound Catalog", "_soundCatalog"),
                ("Music Catalog", "_musicCatalog"),
                ("Sounds Data", "_soundsData"),
                ("Feedback Data", "_feedbackData"),
                ("Touch Controls", "_touchControls"),
                ("Battle Music Area", "_battleMusicArea"),
                ("Settings Key Prefix", "_settingsKeyPrefix"),
            })
            {
                Assert.That(readme, Does.Contain("`" + label + "`"), label);
                Assert.That(typeof(Bootstrap).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic), Is.Not.Null, field);
            }

            Assert.That(readme, Does.Contain("`" + SoundKeys.Footstep + "`"));
            Assert.That(readme, Does.Contain("`" + SoundKeys.LevelUp + "`"));
        }

        private static string Read(string relative)
        {
            var path = Path.Combine(KitRoot(), relative);
            Assert.That(File.Exists(path), Is.True, path);
            return File.ReadAllText(path);
        }

        private static string KitRoot()
        {
            for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory != null; directory = directory.Parent)
            {
                var root = Path.Combine(directory.FullName, "Assets", "kits", "rpg");
                if (File.Exists(Path.Combine(root, "package.json")))
                {
                    return root;
                }
            }

            Assert.Ignore("Assets/kits/rpg exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
