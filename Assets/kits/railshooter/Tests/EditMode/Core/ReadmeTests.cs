using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    // README の手順が名指すファイル・項目が実在するかだけを見る。
    public sealed class ReadmeTests
    {
        [Test]
        public void TheNamedFilesExist()
        {
            var root = KitRoot();
            var readme = File.ReadAllText(Path.Combine(root, "README.md"));

            var named = Regex.Matches(readme, @"`(Resources/RailShooter/[^`]+)`");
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

            Assert.That(readme, Does.Contain("`" + PathJson.IdItem + "`"));
            Assert.That(readme, Does.Contain("`" + PathJson.PointsItem + "`"));
            Assert.That(readme, Does.Contain("`" + PathJson.SpeedsItem + "`"));
            Assert.That(readme, Does.Contain("`" + EnemyJson.EnemiesItem + "`"));
            Assert.That(readme, Does.Contain("`" + EnemyJson.MotionItem + "`"));
            Assert.That(readme, Does.Contain("`" + EnemyJson.HealthItem + "`"));
            Assert.That(readme, Does.Contain("`" + EnemyJson.GunItem + "`"));
            Assert.That(readme, Does.Contain("`" + EnemyJson.BossesItem + "`"));
            Assert.That(readme, Does.Contain("`" + EnemyJson.PartsItem + "`"));
            Assert.That(readme, Does.Contain("`" + StageJson.SpawnsItem + "`"));
            Assert.That(readme, Does.Contain("`" + StageJson.AtItem + "`"));
            Assert.That(readme, Does.Contain("`" + StageJson.EnemyIdItem + "`"));
            Assert.That(readme, Does.Contain("`" + StageJson.RingsItem + "`"));
            Assert.That(readme, Does.Contain("`" + StageJson.BossIdItem + "`"));
            foreach (var motion in Enum.GetNames(typeof(EnemyMotion)))
            {
                Assert.That(readme, Does.Contain("`" + motion + "`"));
            }
        }

        // Unity はプロジェクトのルートで、dotnet は bin の下で走らせるので、両方から上へ探す。
        private static string KitRoot()
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var root = Path.Combine(directory.FullName, "Assets", "kits", "railshooter");
                    if (File.Exists(Path.Combine(root, "README.md")))
                    {
                        return root;
                    }
                }
            }

            Assert.Ignore("Assets/kits/railshooter exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
