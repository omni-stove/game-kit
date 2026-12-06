using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Shmup.Core.Tests
{
    // README の手順が名指すファイル・項目・操作が実在するかだけを見る。
    public sealed class ReadmeTests
    {
        [Test]
        public void TheNamedFilesExist()
        {
            var root = KitRoot();
            var readme = File.ReadAllText(Path.Combine(root, "README.md"));

            var named = Regex.Matches(readme, @"`(Resources/Shmup/[^`]+)`");
            Assert.That(named, Is.Not.Empty);
            foreach (Match match in named)
            {
                Assert.That(File.Exists(Path.Combine(root, match.Groups[1].Value)), Is.True, match.Groups[1].Value);
            }
        }

        [Test]
        public void TheNamedItemsAreRead()
        {
            var readme = File.ReadAllText(Path.Combine(KitRoot(), "README.md"));

            Assert.That(readme, Does.Contain("`" + PatternJson.IdItem + "`"));
            Assert.That(readme, Does.Contain("`" + EnemyJson.PatternIdItem + "`"));
            Assert.That(readme, Does.Contain("`" + EnemyJson.PhasesItem + "`"));
            Assert.That(readme, Does.Contain("`" + StageJson.SpawnsItem + "`"));
            Assert.That(readme, Does.Contain("`" + StageJson.BossItem + "`"));
            Assert.That(readme, Does.Contain("`" + StageJson.EnemyIdItem + "`"));
            foreach (var action in InputActions.All)
            {
                Assert.That(readme, Does.Contain("`" + action + "`"), action);
            }
        }

        // Unity はプロジェクトのルートで、dotnet は bin の下で走らせるので、両方から上へ探す。
        private static string KitRoot()
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var root = Path.Combine(directory.FullName, "Assets", "kits", "shmup");
                    if (File.Exists(Path.Combine(root, "README.md")))
                    {
                        return root;
                    }
                }
            }

            Assert.Ignore("Assets/kits/shmup exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
