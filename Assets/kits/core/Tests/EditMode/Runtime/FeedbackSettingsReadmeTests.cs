using System;
using System.IO;
using System.Reflection;
using GameKit.Core;
using NUnit.Framework;
using UnityEditor;

namespace GameKit.Runtime.Tests
{
    // README の手触り・ポーズ・ローグライトの手順が名指しするコンポーネント・欄・Resources のパス・保存先の名前が実在するかだけを見る。
    public sealed class FeedbackSettingsReadmeTests
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;

        private static readonly string[] _resourcePaths =
        {
            FeedbackJson.ResourcePath, HitStopJson.ResourcePath, SettingsMenuJson.ResourcePath, RunJson.ResourcePath,
        };

        private static readonly string[] _settingsNames = { SettingsMenuKeys.VolumeName, SettingsMenuKeys.ControlsName, SettingsMenuKeys.BindingsName };

        [Test]
        public void TheStepsNameComponentsThatExist()
        {
            var readme = ReadRepoFile("Assets", "kits", "core", "README.md");

            Assert.That(readme, Does.Contain("`" + ObjectNames.NicifyVariableName(nameof(FeedbackPlayer)) + "`"));
            Assert.That(readme, Does.Contain("`" + ObjectNames.NicifyVariableName(nameof(SettingsMenuHost)) + "`"));
            Assert.That(readme, Does.Contain("`" + ObjectNames.NicifyVariableName(nameof(ScreenEffects)) + "`"));
        }

        [Test]
        public void TheStepsNameFieldsThatExist()
        {
            var readme = ReadRepoFile("Assets", "kits", "core", "README.md");

            AssertField(readme, typeof(FeedbackPlayer), "_tuning");
            AssertField(readme, typeof(FeedbackPlayer), "_hitStopTuning");
            AssertField(readme, typeof(FeedbackPlayer), "_screenEffects");
            AssertField(readme, typeof(SettingsMenuHost), "_tuning");
            AssertField(readme, typeof(SettingsMenuHost), "_keyPrefix");
            Assert.That(typeof(FeedbackPlayer).GetField("_screenEffects", Fields).FieldType, Is.EqualTo(typeof(ScreenEffects)));
        }

        [Test]
        public void TheStepsNameTheResourcePathsAndTheSavedNames()
        {
            var readme = ReadRepoFile("Assets", "kits", "core", "README.md");
            var keyPrefix = ObjectNames.NicifyVariableName("_keyPrefix");

            foreach (var path in _resourcePaths)
            {
                Assert.That(readme, Does.Contain("`Resources/" + path + ".json`"), path);
            }

            foreach (var name in _settingsNames)
            {
                Assert.That(readme, Does.Contain("`<" + keyPrefix + ">" + SettingsMenuKeys.Separator + name + "`"), name);
            }
        }

        private static void AssertField(string readme, Type type, string field)
        {
            Assert.That(type.GetField(field, Fields), Is.Not.Null, type.Name + "." + field);
            Assert.That(readme, Does.Contain("`" + ObjectNames.NicifyVariableName(field) + "`"), field);
        }

        private static string ReadRepoFile(params string[] parts)
        {
            var relative = Path.Combine(parts);
            for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory != null; directory = directory.Parent)
            {
                var path = Path.Combine(directory.FullName, relative);
                if (File.Exists(path))
                {
                    return File.ReadAllText(path);
                }
            }

            Assert.Ignore($"{string.Join("/", parts)} exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
