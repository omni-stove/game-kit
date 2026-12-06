using System.IO;
using NUnit.Framework;
using RailShooter.Runtime;
using UnityEngine;

namespace RailShooter.Tests
{
    // README の手順が名指す Runtime の型と欄が実在するかだけを見る。
    public sealed class RuntimeReadmeTests
    {
        [Test]
        public void TheNamedComponentExists()
        {
            var readme = File.ReadAllText(ReadmePath());

            Assert.That(readme, Does.Contain("`" + nameof(Bootstrap) + "`"));
            Assert.That(readme, Does.Contain("`" + typeof(Bootstrap).Namespace + "`"));
            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(Bootstrap)), Is.True, "it can be put on a GameObject");
            Assert.That(readme, Does.Contain("`" + RailShooter.Core.EnemyJson.VisualIdItem + "`"));
            Assert.That(readme, Does.Contain("`" + RailShooter.Core.StageJson.IdItem + "`"));
        }

        private static string ReadmePath()
        {
            for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory != null; directory = directory.Parent)
            {
                var path = Path.Combine(directory.FullName, "Assets", "kits", "railshooter", "README.md");
                if (File.Exists(path))
                {
                    return path;
                }
            }

            Assert.Ignore("Assets/kits/railshooter exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
