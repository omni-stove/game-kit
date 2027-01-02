using System.IO;
using System.Reflection;
using NUnit.Framework;
using Rts.Editor;
using Rts.Runtime;
using UnityEditor;

namespace Rts.Tests
{
    // README の音・ポーズの手順が名指しする Bootstrap の欄・キットのファイル・キー・メニューが実在するかだけを見る。
    public sealed class ReadmeTests
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;

        private static readonly string[] _fields = { "_soundCatalog", "_musicCatalog", "_sounds", "_feedback", "_touchControls" };

        private static readonly string[] _files = { ResourcePaths.SoundsFile, ResourcePaths.FeedbackFile, ResourcePaths.TouchControlsFile };

        [Test]
        public void TheStepsNameBootstrapFieldsThatExist()
        {
            var readme = ReadRepoFile("Assets", "kits", "rts", "README.md");

            foreach (var field in _fields)
            {
                Assert.That(typeof(Bootstrap).GetField(field, Fields), Is.Not.Null, field);
                Assert.That(readme, Does.Contain("Bootstrap の " + ObjectNames.NicifyVariableName(field) + " に入れ"), field);
            }
        }

        [Test]
        public void TheStepsNameKitFilesAndKeysThatExist()
        {
            var readme = ReadRepoFile("Assets", "kits", "rts", "README.md");
            var kit = ResourcePaths.KitData();

            foreach (var file in _files)
            {
                Assert.That(kit[file], Is.Not.Null, file);
                Assert.That(readme, Does.Contain("`" + ResourcePaths.SourceName(file) + "`"), file);
            }

            foreach (var key in SoundKeys.All)
            {
                Assert.That(readme, Does.Contain("`" + key + "`"), key);
            }

            Assert.That(readme, Does.Contain("`" + SceneBuilder.MenuPath.Replace("/", " > ") + "`"));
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
