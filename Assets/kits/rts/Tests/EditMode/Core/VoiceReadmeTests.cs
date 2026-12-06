using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    // README の声の命令の手順が名指すファイル・型・メソッドが実在するかだけを見る。
    public sealed class VoiceReadmeTests
    {
        [Test]
        public void TheNamedFilesExist()
        {
            var root = KitRoot();
            var readme = File.ReadAllText(Path.Combine(root, "README.md"));

            var named = Regex.Matches(readme, @"`(Resources/Rts/[^`]+)`");
            Assert.That(named, Is.Not.Empty);
            foreach (Match match in named)
            {
                Assert.That(File.Exists(Path.Combine(root, match.Groups[1].Value)), Is.True, match.Groups[1].Value);
            }
        }

        [TestCase(nameof(VoiceCommander.Hear))]
        [TestCase(nameof(VoiceCommander.NoteSquad))]
        [TestCase(nameof(VoiceCommander.NoteTarget))]
        [TestCase(nameof(VoiceCommander.NoteBuilding))]
        [TestCase(nameof(VoiceCommander.Update))]
        public void TheNamedCommanderMethodsExist(string method)
        {
            var readme = File.ReadAllText(Path.Combine(KitRoot(), "README.md"));

            Assert.That(readme, Does.Contain("`" + nameof(VoiceCommander) + "`"));
            Assert.That(readme, Does.Contain("`" + method + "`"));
        }

        // Unity はプロジェクトのルートで、dotnet は bin の下で走らせるので、両方から上へ探す。
        private static string KitRoot()
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var root = Path.Combine(directory.FullName, "Assets", "kits", "rts");
                    if (File.Exists(Path.Combine(root, "README.md")))
                    {
                        return root;
                    }
                }
            }

            Assert.Ignore("Assets/kits/rts exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
