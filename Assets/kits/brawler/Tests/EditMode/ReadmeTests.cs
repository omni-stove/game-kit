using System.IO;
using System.Reflection;
using Brawler.Core;
using Brawler.Runtime;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Brawler.Tests
{
    public sealed class ReadmeTests
    {
        private static readonly string[] _slotsTheReadmeNames = { "_soundCatalog", "_sounds", "_musicCatalog", "_feedback", "_touchControls" };
        private static readonly string[] _musicSlotsTheReadmeNames = { "_match", "_victory", "_defeat" };
        private static readonly string[] _oldSlotsTheReadmeNames = { "Hit", "Player Hurt", "Section Cleared" };

        [Test]
        public void TheReadmeNamesTheSoundKeysAndTheFilesThatExist()
        {
            var readme = File.ReadAllText(PathOf("README.md"));

            foreach (var key in SoundKeys.All)
            {
                Assert.That(readme, Does.Contain("`" + key + "`"), key);
            }

            foreach (var path in new[] { ResourcePaths.SoundsPath, ResourcePaths.FeedbackPath, ResourcePaths.TouchControlsPath, ResourcePaths.InputActionsPath })
            {
                Assert.That(readme, Does.Contain("`Resources/" + path + ".json`"), path);
                Assert.That(Resources.Load<TextAsset>(path), Is.Not.Null, path);
            }

            Assert.That(readme, Does.Contain("`" + SoundJson.SoundsItem + "`"));
            Assert.That(readme, Does.Contain("`" + SoundJson.ClipsItem + "`"));
            Assert.That(readme, Does.Contain("`" + FeedbackJson.FeedbacksItem + "`"));
            Assert.That(readme, Does.Contain("`" + FeedbackJson.RumbleItem + "`"));
            Assert.That(readme, Does.Contain("`" + FeedbackJson.LowItem + "`"));
            Assert.That(readme, Does.Contain("`" + FeedbackJson.HighItem + "`"));
            Assert.That(readme, Does.Contain("`" + FeedbackJson.SecondsItem + "`"));
            Assert.That(readme, Does.Contain("`" + FeedbackJson.SoundItem + "`"));
            Assert.That(readme, Does.Contain("`" + FeedbackJson.KeyItem + "`"));
            Assert.That(readme, Does.Contain("`" + TouchControlsJson.SticksItem + "`"));
            Assert.That(readme, Does.Contain("`" + TouchControlsJson.ButtonsItem + "`"));
            Assert.That(readme, Does.Contain("`" + TouchControlsJson.ActionItem + "`"));
            Assert.That(readme, Does.Contain("`" + InputActions.MapName + "/" + InputActions.Attack + "`"));
        }

        [Test]
        public void TheReadmeNamesTheMenusAndSlotsThatExist()
        {
            var readme = File.ReadAllText(PathOf("README.md"));

            Assert.That(readme, Does.Contain("`Assets > Create > " + MenuOf(typeof(SoundCatalog)).Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("`Assets > Create > " + MenuOf(typeof(MusicCatalog)).Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("`" + ObjectNames.NicifyVariableName("_clips") + "`"));
            Assert.That(typeof(SoundCatalog).GetField("_clips", BindingFlags.Instance | BindingFlags.NonPublic), Is.Not.Null);
            Assert.That(readme, Does.Contain("`" + nameof(Bootstrap) + "`"));
            foreach (var field in _slotsTheReadmeNames)
            {
                Assert.That(typeof(Bootstrap).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic), Is.Not.Null, field);
                Assert.That(readme, Does.Contain("`" + nameof(Bootstrap) + "` の `" + ObjectNames.NicifyVariableName(field) + "`"), field);
            }

            foreach (var field in _musicSlotsTheReadmeNames)
            {
                Assert.That(typeof(MusicCatalog).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic), Is.Not.Null, field);
                Assert.That(readme, Does.Contain("`" + ObjectNames.NicifyVariableName(field) + "`"), field);
            }

            foreach (var slot in _oldSlotsTheReadmeNames)
            {
                Assert.That(readme, Does.Contain("`" + slot + "`"), slot);
            }
        }

        [Test]
        public void TheReadmeNamesTheSettingsKeysTheKitSavesUnder()
        {
            var readme = File.ReadAllText(PathOf("README.md"));
            var keys = new SettingsMenuKeys(Bootstrap.SettingsKeyPrefix);

            Assert.That(readme, Does.Contain("`" + keys.Volume + "`"));
            Assert.That(readme, Does.Contain("`" + keys.Controls + "`"));
            Assert.That(readme, Does.Contain("`" + keys.Bindings + "`"));
        }

        private static string MenuOf(System.Type type)
        {
            var menu = type.GetCustomAttribute<CreateAssetMenuAttribute>();
            Assert.That(menu, Is.Not.Null, type.Name);
            return menu.menuName;
        }

        // Unity はプロジェクトのルートで走らせるが、パッケージとして入れたプロジェクトには Assets/kits/brawler が無いので、見つからなければ飛ばす。
        private static string PathOf(string file)
        {
            for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory != null; directory = directory.Parent)
            {
                var path = Path.Combine(directory.FullName, "Assets", "kits", "brawler", file);
                if (File.Exists(path))
                {
                    return path;
                }
            }

            Assert.Ignore("Assets/kits/brawler exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
