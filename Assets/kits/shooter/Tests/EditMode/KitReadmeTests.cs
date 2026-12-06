using System.IO;
using Shooter.Editor;
using Shooter.Runtime;
using NUnit.Framework;

namespace Shooter.Tests.EditMode
{
    public sealed class KitReadmeTests
    {
        private static string ReadReadme()
        {
            return File.ReadAllText(AssetRoots.PhysicalPath(AssetRoots.BundledPath("README.md")));
        }

        [Test]
        public void TheReadmeNamesTheGameContentMenuThatExists()
        {
            var readme = ReadReadme();

            Assert.That(GameContentAssets.MenuPath, Is.EqualTo("Shooter/Create Game Content"));
            Assert.That(readme, Does.Contain("**" + GameContentAssets.MenuPath.Replace("/", " > ") + "**"));
            Assert.That(readme, Does.Contain("`" + nameof(GameContent) + "`"));
        }

        [Test]
        public void TheReadmeInstallsTheVersionsOfThePackages()
        {
            var readme = ReadReadme();
            var shooter = File.ReadAllText(AssetRoots.PhysicalPath(AssetRoots.BundledPath("package.json")));

            Assert.That(shooter, Does.Contain("\"version\": \"0.2.0\""));
            Assert.That(shooter, Does.Contain("\"com.omnistove.game-kit\": \"0.2.0\""));
            Assert.That(readme, Does.Contain("path=/Assets/kits/shooter#v0.2.0"));
            Assert.That(readme, Does.Not.Contain("#v0.1.0"));
        }
    }
}
